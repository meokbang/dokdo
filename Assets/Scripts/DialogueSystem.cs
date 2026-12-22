using System.Linq;
using TMPro;
using UnityEngine;

// 열린 프레임의 Z 입력을 대사 넘기기로 다시 처리하지 않도록 상호작용보다 늦게 갱신.
[DefaultExecutionOrder(200)]
public class DialogueSystem : MonoBehaviour
{
    /// <summary>대화가 정상적으로 끝난 대상입니다. 쓰레기처럼 대화 후 사라지는 오브젝트가 구독합니다.</summary>
    public event System.Action<GameObject> DialogueCompleted;
    public event System.Action<GameObject, int> ChoiceSelected;
    [Header("대사와 공유 진행도")]
    [SerializeField] DialogueDatabase database;
    [SerializeField] int progress;
    [Header("대화창 연결")]
    [SerializeField] GameObject panel;
    [SerializeField] TextMeshProUGUI speakerText;
    [SerializeField] GameObject speakerPlate;
    [SerializeField] TextMeshProUGUI bodyText;
    [Min(0f)] [SerializeField] float additionalTextLeftPadding = 12f;
    [SerializeField] RectTransform nextArrow;
    public Sprite ContinueArrowSprite => nextArrow != null
        ? nextArrow.GetComponent<UnityEngine.UI.Image>()?.sprite : null;
    [SerializeField] DialogueChoiceView choiceView;
    // 선택지가 표시된 동안에는 대사 넘김 대신 이 배열을 통해 선택지 입력을 처리합니다.
    DialogueDatabase.Choice[] activeChoices;
    string interactionObjectName;
    GameObject interactionTarget;
    DialogueDatabase activeDatabase;
    public string LastCompletedDialogueId { get; private set; }
    [Header("선택한 대사를 말하는 이름")]
    [SerializeField] string playerSpeakerName = "플레이어";
    // 선택한 문장을 먼저 보여 준 뒤, 다음 확인 입력에서 실제 분기/진행도 변경을 적용합니다.
    DialogueDatabase.Choice pendingChoice;
    DialogueDatabase.Entry pendingNext;
    [SerializeField] bool allowZ = true;
    [SerializeField] bool allowClick = true;

    [Header("글자 표시 속도")]
    [Min(1f)] [SerializeField] float charactersPerSecond = 30f;
    [Min(1f)] [SerializeField] float fastForwardMultiplier = 10f;
    // TMP 페이지 안에서 타자 효과로 표시할 글자 범위와, 프레임마다 남는 소수 글자 수입니다.
    int visibleCharacters;
    int pageEnd;
    float characterRemainder;
    public bool IsTyping => IsOpen && visibleCharacters < pageEnd;

    public int Progress { get => progress; set => progress = value; }
    /// <summary>현재 대화의 초당 글자 수입니다. 설정 메뉴에서 1 이상으로만 변경합니다.</summary>
    public float CharactersPerSecond
    {
        get => charactersPerSecond;
        set => charactersPerSecond = Mathf.Max(1f, value);
    }
    /// <summary>켜져 있으면 X 키를 누르지 않아도 빠른 대사 표시 배율을 사용합니다.</summary>
    public bool AutoFastForward { get; set; }
    public bool IsOpen { get; private set; }
    /// <summary>지금 말을 건 대상입니다. 주민이 말 건 사람을 바라볼 때(NpcFacing) 읽습니다.</summary>
    public GameObject InteractionTarget => IsOpen ? interactionTarget : null;
    /// <summary>지금 이름판에 표시된 말하는 사람입니다. 내레이션이거나 대화가 없으면 빈 문자열입니다.</summary>
    public string CurrentSpeaker => IsOpen && speakerText != null ? speakerText.text : "";
    public DialogueDatabase Database { get => database; set => database = value; }
    System.Action completionCallback;
    DialogueDatabase.Entry current;
    Move player;
    int lineIndex;
    bool showingGlovesTutorial;
    bool showingEvidenceTutorial;
    public static bool EvidenceTutorialShown { get; private set; }
    public static void RestoreEvidenceTutorial(bool shown) => EvidenceTutorialShown = shown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetEvidenceTutorial() => EvidenceTutorialShown = false;
    int openedFrame;
    int lastAdvancedFrame = -1;
    Vector2 arrowBasePosition;
    DialogueHistoryView historyView;
    DialogueHistoryView.Entry historyEntry;
    bool fontSizesCaptured;
    Vector3 bodyFontSizes, speakerFontSizes;

    // 씬마다 지정한 원래 글자 크기를 기준으로 배율을 적용해 반복 적용 시 커지는 것을 막습니다.
    public void ApplyFontSize()
    {
        if (!fontSizesCaptured)
        {
            if (bodyText != null) bodyFontSizes = new Vector3(bodyText.fontSize, bodyText.fontSizeMin, bodyText.fontSizeMax);
            if (speakerText != null) speakerFontSizes = new Vector3(speakerText.fontSize, speakerText.fontSizeMin, speakerText.fontSizeMax);
            fontSizesCaptured = true;
        }
        ApplyTextScale(bodyText, bodyFontSizes);
        ApplyTextScale(speakerText, speakerFontSizes);
    }

    private static void ApplyTextScale(TMP_Text text, Vector3 original)
    {
        if (text == null) return;
        text.fontSizeMin = original.y * GameSettings.TextScale;
        text.fontSizeMax = original.z * GameSettings.TextScale;
        text.fontSize = original.x * GameSettings.TextScale;
    }
    bool eventPlayerLine;
    bool preserveHistoryBetweenLines;
    RectTransform dialogueViewport;
    Camera dialogueCamera;
    public static bool AnyDialogueOpen => FindObjectsByType<DialogueSystem>(FindObjectsSortMode.None).Any(d => d.IsOpen);

    void RecordVisibleText()
    {
        if (historyEntry == null || bodyText == null) return;
        int count = Mathf.Min(visibleCharacters, bodyText.textInfo.characterCount);
        int end = count > 0 ? bodyText.textInfo.characterInfo[count - 1].index + bodyText.textInfo.characterInfo[count - 1].stringLength : 0;
        DialogueHistoryView.Reveal(historyEntry, bodyText.text.Substring(0, Mathf.Min(end, bodyText.text.Length)));
    }

    /// <summary>상호작용 대상과 같은 씬에 있는 대화 시스템을 찾아 다중 씬에서도 잘못 연결되지 않게 합니다.</summary>
    public static DialogueSystem FindFor(GameObject target)
    {
        foreach (var dialogue in FindObjectsByType<DialogueSystem>(FindObjectsSortMode.None))
            if (dialogue.gameObject.scene == target.scene) return dialogue;
        return null;
    }

    /// <summary>대화창을 시작 시 숨기고, 화살표 애니메이션의 원래 위치를 기억합니다.</summary>
    void Awake()
    {
        UpdateDialogueViewport();
        // 한글과 영문은 글자 폭이 달라 이름판의 실제 너비에 맞춰 한 줄로 축소한다.
        if (speakerText != null)
        {
            speakerText.fontSizeMax = speakerText.fontSize;
            speakerText.fontSizeMin = Mathf.Min(6f, speakerText.fontSizeMax);
            speakerText.textWrappingMode = TextWrappingModes.NoWrap;
            speakerText.enableAutoSizing = true;
        }
        ApplyFontSize();
        MenuNavigationController.ApplyDialogueSettings(this);
        // 모든 씬의 대사를 테두리 안쪽으로 옮기고 오른쪽 끝 위치는 유지합니다.
        if (bodyText != null)
        {
            var margin = bodyText.margin;
            margin.x += additionalTextLeftPadding;
            bodyText.margin = margin;
        }
        historyView = GetComponent<DialogueHistoryView>();
        if (historyView == null) historyView = gameObject.AddComponent<DialogueHistoryView>();
        if (speakerPlate == null && speakerText != null && speakerText.transform.parent != null &&
            speakerText.transform.parent.name == "SpeakerPlate")
            speakerPlate = speakerText.transform.parent.gameObject;
        if (nextArrow != null) arrowBasePosition = nextArrow.anchoredPosition;
        if (panel != null) panel.SetActive(false);
    }

    // 획득 후 숨기는 증거품은 오브젝트 활성 상태 대신 보유 기록을 기준으로 유지합니다.
    readonly System.Collections.Generic.Dictionary<GameObject, int> evidenceTargets =
        new System.Collections.Generic.Dictionary<GameObject, int>();

    void Start()
    {
        if (database == null || database.entries == null) return;
        // 획득 설정은 첫 대사가 아닌 마지막 분기 대사에 있을 수 있습니다.
        var pickups = database.entries.Where(entry => entry != null &&
            entry.hideInteractionTargetOnFinish && entry.rewardRelicIndex >= 0).ToArray();
        foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var target in root.GetComponentsInChildren<Transform>(true))
                foreach (var entry in pickups)
                    if (target.name == entry.objectName)
                    {
                        evidenceTargets[target.gameObject] = entry.rewardRelicIndex;
                        break;
                    }
        HideOwnedEvidence();
    }

    void LateUpdate()
    {
        UpdateDialogueViewport();
        HideOwnedEvidence();
    }

    void UpdateDialogueViewport()
    {
        if (panel == null) return;
        var canvas = panel.GetComponentInParent<Canvas>();
        if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay) return;
        if (dialogueCamera == null)
            dialogueCamera = FindObjectsByType<Camera>(FindObjectsSortMode.None)
                .FirstOrDefault(camera => camera.isActiveAndEnabled && camera.gameObject.scene == gameObject.scene && camera.CompareTag("MainCamera"));
        if (dialogueViewport == null)
        {
            // Play 중 스크립트 재컴파일 후에도 기존 컨테이너를 재사용한다.
            dialogueViewport = canvas.transform.Find("DialogueViewport") as RectTransform;
            if (dialogueViewport == null)
            {
                dialogueViewport = new GameObject("DialogueViewport", typeof(RectTransform),
                    typeof(UnityEngine.UI.RectMask2D)).GetComponent<RectTransform>();
                dialogueViewport.SetParent(canvas.transform, false);
            }
            // 대화창의 기존 앵커/여백은 게임 표시 영역 안에서 그대로 사용한다.
            panel.transform.SetParent(dialogueViewport, false);
        }
        Rect viewport = dialogueCamera != null ? dialogueCamera.rect : new Rect(0f, 0f, 1f, 1f);
        dialogueViewport.anchorMin = viewport.min;
        dialogueViewport.anchorMax = viewport.max;
        dialogueViewport.offsetMin = dialogueViewport.offsetMax = Vector2.zero;
    }

    void HideOwnedEvidence()
    {
        foreach (var target in evidenceTargets)
            if (target.Key != null && target.Key.activeSelf && RelicInventoryController.IsOwned(target.Value))
                target.Key.SetActive(false);
    }

    public bool TryStart(GameObject target, Move speakerPlayer, DialogueDatabase overrideDatabase = null, string entryId = null)
    {
        if (IsOpen || target == null || speakerPlayer == null) return false;

        // 모든 실제 대사는 DialogueDatabase 에셋에서 선택합니다.
        // 퀘스트 상태 조건도 DialogueDatabase.Entry의 Required Quest Id에서 함께 판정합니다.
        activeDatabase = overrideDatabase != null ? overrideDatabase : database;
        DialogueDatabase.Entry entry = activeDatabase == null ? null :
            string.IsNullOrWhiteSpace(entryId) ? activeDatabase.Find(target.name, progress) : activeDatabase.FindById(entryId);
        if (entry == null || entry.lines == null || entry.lines.Length == 0) return false;
        // 첫 대사에는 보상이 없을 수 있으므로 대상 이름의 획득 대사도 확인합니다.
        var pickup = activeDatabase.entries?.FirstOrDefault(candidate => candidate != null &&
            candidate.objectName == target.name && candidate.hideInteractionTargetOnFinish &&
            candidate.rewardRelicIndex >= 0);
        if (pickup != null) evidenceTargets[target] = pickup.rewardRelicIndex;
        if (evidenceTargets.TryGetValue(target, out int evidenceIndex) &&
            RelicInventoryController.IsOwned(evidenceIndex))
        {
            target.SetActive(false);
            return false;
        }
        if (panel == null || speakerText == null || bodyText == null)
        {
            Debug.LogError("DialogueSystem의 대화창 UI 연결이 비어 있습니다.", this);
            return false;
        }
        DialogueHistoryView.ClearConversation();
        preserveHistoryBetweenLines = false;
        completionCallback = null;
        eventPlayerLine = false;
        interactionObjectName = target.name;
        interactionTarget = target;
        current = entry;
        player = speakerPlayer;
        lineIndex = 0;
        openedFrame = Time.frameCount;
        lastAdvancedFrame = -1;
        IsOpen = true;
        player.SetDialogueInputBlocked(true);
        panel.SetActive(true);
        SetSpeaker(string.IsNullOrEmpty(entry.speakerName) ? target.name : entry.speakerName);
        ShowLine();
        InteractionSparkle.MarkInteracted(target);
        return true;
    }

    // 씬 이벤트/토론도 기존 페이지 나누기와 글자 표시를 그대로 사용한다.
    public bool ShowConversation(string speaker, string[] lines, System.Action onCompleted, bool isPlayerLine = false, bool keepHistory = false, Move speakerPlayer = null)
    {
        if (IsOpen || lines == null || lines.Length == 0 || panel == null || speakerText == null || bodyText == null) return false;
        if (!keepHistory) DialogueHistoryView.ClearConversation();
        preserveHistoryBetweenLines = keepHistory;
        eventPlayerLine = isPlayerLine;
        interactionObjectName = speaker ?? "";
        current = new DialogueDatabase.Entry { speakerName = speaker ?? "", lines = lines };
        player = speakerPlayer;
        if (player != null) player.SetDialogueInputBlocked(true);
        lineIndex = 0;
        openedFrame = Time.frameCount;
        lastAdvancedFrame = -1;
        completionCallback = onCompleted;
        IsOpen = true;
        panel.SetActive(true);
        ShowLine();
        return true;
    }

    void SetSpeaker(string name)
    {
        speakerText.text = PlayerIdentity.ResolveSpeaker(name);
        bool named = !string.IsNullOrWhiteSpace(name);
        if (speakerPlate != null) speakerPlate.SetActive(named);
        else speakerText.gameObject.SetActive(named);
    }

    /// <summary>현재 줄을 TMP에 넣고 선택지 상태를 초기화한 뒤, 첫 페이지의 타자 효과를 시작합니다.</summary>
    void ShowLine()
    {
        activeChoices = null;
        if (choiceView != null) choiceView.Hide();
        SetSpeaker(current.narration ? "" : string.IsNullOrEmpty(current.speakerName) ? interactionObjectName : current.speakerName);
        bodyText.text = PlayerIdentity.ResolveText(current.lines[lineIndex]);
        historyEntry = DialogueHistoryView.Begin(speakerText.text, eventPlayerLine);
        bodyText.pageToDisplay = 1;
        BeginPage();
    }

    /// <summary>TMP 자동 줄/페이지 나누기가 끝난 뒤 현재 페이지에 해당하는 문자 구간을 계산합니다.</summary>
    void BeginPage()
    {
        bodyText.maxVisibleCharacters = int.MaxValue;
        bodyText.ForceMeshUpdate();
        int pageIndex = Mathf.Clamp(bodyText.pageToDisplay - 1, 0, Mathf.Max(0, bodyText.textInfo.pageCount - 1));
        if (bodyText.textInfo.characterCount == 0)
            visibleCharacters = pageEnd = 0;
        else
        {
            var page = bodyText.textInfo.pageInfo[pageIndex];
            visibleCharacters = page.firstCharacterIndex;
            pageEnd = page.lastCharacterIndex + 1;
        }
        characterRemainder = 0f;
        bodyText.maxVisibleCharacters = visibleCharacters;
        RecordVisibleText();
        if (nextArrow != null) nextArrow.gameObject.SetActive(!IsTyping);
    }

    /// <summary>시간 경과에 맞춰 한 프레임에 표시할 글자 수를 누적해 타자 효과를 구현합니다.</summary>
    void AdvanceTyping(float deltaTime)
    {
        if (!IsTyping) return;
        bool fastForward = GameplayInput.FastDialogueHeld || AutoFastForward;
        float multiplier = fastForward ? Mathf.Max(1f, fastForwardMultiplier) : 1f;
        characterRemainder += Mathf.Max(0f, deltaTime) * Mathf.Max(1f, charactersPerSecond) * multiplier;
        int count = Mathf.FloorToInt(characterRemainder);
        if (count <= 0) return;
        characterRemainder -= count;
        visibleCharacters = Mathf.Min(pageEnd, visibleCharacters + count);
        bodyText.maxVisibleCharacters = visibleCharacters;
        RecordVisibleText();
        if (nextArrow != null) nextArrow.gameObject.SetActive(!IsTyping);
    }

    public void ToggleHistory()
    {
        if (!NotebookController.IsBlocking && historyView != null && bodyText != null) historyView.Toggle(bodyText.font);
    }

    /// <summary>대화 진행, 클릭 판정, 선택지 입력, 다음 화살표의 상하 애니메이션을 갱신합니다.</summary>
    void Update()
    {
        if (MenuNavigationController.IsExitConfirmationBlocking) return;
        if (NotebookController.IsBlocking || !IsOpen || Time.frameCount <= openedFrame) return;
        if (GameplayInput.HistoryPressed) { ToggleHistory(); return; }
        if (DialogueHistoryView.IsBlocking) return;
        AdvanceTyping(Time.unscaledDeltaTime);
        if (TryShowChoices())
        {
            choiceView.PollInput(allowZ, allowClick);
            return;
        }
        bool clicked = allowClick && GameplayInput.ClickPressed &&
            RectTransformUtility.RectangleContainsScreenPoint(panel.transform as RectTransform, GameplayInput.PointerPosition, null);
        if ((allowZ && GameplayInput.DialoguePressed) || clicked) Advance();
        if (IsOpen && nextArrow != null)
            nextArrow.anchoredPosition = arrowBasePosition + Vector2.up * (Mathf.Sin(Time.unscaledTime * 4f) * 2f);
    }

    public void Advance()
    {
        if (NotebookController.IsBlocking || !IsOpen || DialogueHistoryView.IsBlocking || lastAdvancedFrame == Time.frameCount) return;
        lastAdvancedFrame = Time.frameCount;
        if (IsTyping)
        {
            visibleCharacters = pageEnd;
            bodyText.maxVisibleCharacters = pageEnd;
            RecordVisibleText();
            if (nextArrow != null) nextArrow.gameObject.SetActive(true);
            return;
        }
        if (TryShowChoices()) return;
        bodyText.ForceMeshUpdate();
        if (bodyText.pageToDisplay < bodyText.textInfo.pageCount)
        {
            bodyText.pageToDisplay++;
            BeginPage();
            return;
        }
        if (pendingChoice != null) { ContinueAfterChoice(); return; }
        NextLine();
    }

    /// <summary>현재 엔트리의 다음 줄로 이동하고, 마지막 줄이면 완료 보상과 함께 대화를 닫습니다.</summary>
    void NextLine()
    {
        // 획득 나레이션을 읽고 다음으로 넘겼을 때만 보상과 안내를 적용합니다.
        if (!showingGlovesTutorial && string.IsNullOrWhiteSpace(speakerText.text) &&
            (current.lines[lineIndex] ?? "").Trim() == "목공장갑을 획득했다!")
        {
            PlayerTools.AcquireCarpentryGloves();
            showingGlovesTutorial = true;
            var keys = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 3; i++)
                if (GameplayInput.GetBinding(GameplayInput.ConfigurableAction.Confirm, i).HasValue)
                    keys.Add(GameplayInput.GetBindingLabel(GameplayInput.ConfigurableAction.Confirm, i));
            string keyLabel = keys.Count > 0 ? string.Join(" / ", keys) : "상호작용 키(설정에서 지정)";
            SetSpeaker("");
            bodyText.text = "이제 " + keyLabel + "를 눌러서 돌을 밀 수 있다!";
            historyEntry = DialogueHistoryView.Begin("", false);
            BeginPage();
            return;
        }
        showingGlovesTutorial = false;
        // 첫 일반 증거품의 획득 대사가 끝난 뒤, 같은 대화창에서 안내합니다.
        if (!showingEvidenceTutorial && !EvidenceTutorialShown &&
            lineIndex == current.lines.Length - 1 && current.rewardRelicIndex >= 0 &&
            current.rewardRelicIndex != StorageBookState.SamguksagiRelicIndex &&
            !RelicInventoryController.IsOwned(current.rewardRelicIndex))
        {
            ApplyCompletionReward();
            EvidenceTutorialShown = true;
            showingEvidenceTutorial = true;
            SetSpeaker("");
            bodyText.text = "ESC를 눌러서 증거품을 확인할 수 있습니다";
            bodyText.pageToDisplay = 1;
            historyEntry = DialogueHistoryView.Begin("", false);
            BeginPage();
            return;
        }
        showingEvidenceTutorial = false;
        lineIndex++;
        if (lineIndex >= current.lines.Length && !string.IsNullOrWhiteSpace(current.nextDialogueIdOnFinish))
        {
            var source = activeDatabase != null ? activeDatabase : database;
            var next = source != null ? source.FindById(current.nextDialogueIdOnFinish) : null;
            if (next != null && next.lines != null && next.lines.Length > 0)
            {
                ApplyEntryProgress(); ApplyCompletionReward(); ApplyEntryQuestChanges();
                current = next; lineIndex = 0; openedFrame = Time.frameCount; ShowLine(); return;
            }
        }
        if (lineIndex >= current.lines.Length) Close(true);
        else ShowLine();
    }

    /// <summary>현재 줄 뒤에 설정된 선택지가 있으면 한 번만 표시하고 일반 대사 넘김을 멈춥니다.</summary>
    bool TryShowChoices()
    {
        if (!IsOpen || IsTyping || showingEvidenceTutorial || pendingChoice != null || choiceView == null) return false;
        if (activeChoices != null) return true;
        if (bodyText.pageToDisplay < bodyText.textInfo.pageCount || current.choicePoints == null) return false;
        foreach (var point in current.choicePoints)
        {
            if (point == null || point.afterLine != lineIndex + 1 || point.choices == null || point.choices.Length == 0) continue;
            activeChoices = point.choices;
            choiceView.Show(panel.transform as RectTransform, bodyText.font, activeChoices, SelectChoice);
            if (nextArrow != null) nextArrow.gameObject.SetActive(false);
            return true;
        }
        return false;
    }

    /// <summary>대화 엔트리 자체에 지정된 완료 진행도를 적용합니다.</summary>
    void ApplyEntryProgress()
    {
        if (current != null) NotebookProgress.CompletedDialogue(current.dialogueId);
        if (current != null && current.changeProgressOnFinish) progress = current.progressAfterFinish;
    }

    void ApplyCompletionReward()
    {
        if (current != null && current.rewardClimbingAxe)
            PlayerTools.AcquireClimbingAxe();
        // 대사를 끝까지 본 경우에만 DialogueDatabase에 설정된 유물을 보유 처리합니다.
        // -1은 보상 없음이며, 유물 번호는 RelicInventoryController의 목록 순서를 사용합니다.
        if (current != null && current.rewardRelicIndex >= 0)
        {
            if (current.hideInteractionTargetOnFinish && interactionTarget != null)
                evidenceTargets[interactionTarget] = current.rewardRelicIndex;
            RelicInventoryController.SetOwned(current.rewardRelicIndex, true);
        }
    }

    /// <summary>대화 항목에 설정한 퀘스트 ID에 따라 수락 또는 완료 처리를 요청합니다.</summary>
    void ApplyEntryQuestChanges()
    {
        if (current == null) return;

        // 두 필드는 비워둘 수 있으므로, 값이 있을 때만 QuestRegistry를 호출합니다.
        if (!string.IsNullOrWhiteSpace(current.startQuestId))
            QuestRegistry.StartQuest(current.startQuestId);
        if (!string.IsNullOrWhiteSpace(current.completeQuestId))
            QuestRegistry.CompleteQuest(current.completeQuestId);
        if (!string.IsNullOrWhiteSpace(current.cleanupQuestId))
            QuestRegistry.RecordCleanup(current.cleanupQuestId);
    }

    public void SelectChoice(int index)
    {
        if (NotebookController.IsBlocking || DialogueHistoryView.IsBlocking || !IsOpen || pendingChoice != null || activeChoices == null || index < 0 || index >= activeChoices.Length) return;
        var choice = activeChoices[index];
        if (choice == null) return;
        DialogueDatabase.Entry next = null;
        if (!string.IsNullOrWhiteSpace(choice.nextDialogueId))
        {
            next = (activeDatabase != null ? activeDatabase : database).FindById(choice.nextDialogueId);
            if (next == null || next.lines == null || next.lines.Length == 0)
            {
                Debug.LogWarning("선택지의 다음 대화 ID 또는 대사를 확인하세요: " + choice.nextDialogueId, database);
                return;
            }
        }
        lastAdvancedFrame = Time.frameCount;
        choiceView.Hide();
        activeChoices = null;
        // 선택 결과를 먼저 플레이어의 대사로 보여준 뒤 다음 입력에서 분기한다.
        pendingChoice = choice;
        pendingNext = next;
        ChoiceSelected?.Invoke(interactionTarget, index);
        openedFrame = Time.frameCount;
        SetSpeaker(playerSpeakerName);
        bodyText.text = PlayerIdentity.ResolveText(choice.text);
        historyEntry = DialogueHistoryView.Begin(playerSpeakerName, true);
        bodyText.pageToDisplay = 1;
        BeginPage();
    }

    /// <summary>선택 문장을 보여 준 뒤 다음 엔트리로 분기하거나 같은 대화의 다음 줄을 계속합니다.</summary>
    void ContinueAfterChoice()
    {
        var choice = pendingChoice;
        var next = pendingNext;
        pendingChoice = null;
        pendingNext = null;
        if (next != null) ApplyEntryProgress();
        if (next == null)
        {
            NextLine();
            if (choice.changeProgress) progress = choice.progressAfterChoice;
            return;
        }
        if (choice.changeProgress) progress = choice.progressAfterChoice;
        current = next;
        lineIndex = 0;
        openedFrame = Time.frameCount;
        SetSpeaker(string.IsNullOrEmpty(next.speakerName) ? interactionObjectName : next.speakerName);
        ShowLine();
    }

    public void Close(bool completed = false)
    {
        if (IsOpen && (!preserveHistoryBetweenLines || !completed)) DialogueHistoryView.ClearConversation();
        if (historyView != null) historyView.Hide();
        historyEntry = null;
        var callback = completed && IsOpen ? completionCallback : null;
        completionCallback = null;
        GameObject completedTarget = completed && IsOpen ? interactionTarget : null;
        bool hideTarget = completed && IsOpen && current != null && current.hideInteractionTargetOnFinish;
        LastCompletedDialogueId = completed && IsOpen && current != null ? current.dialogueId : null;
        if (completed && IsOpen)
        {
            ApplyEntryProgress();
            ApplyCompletionReward();
            // 보상과 별도로, DialogueDatabase에 지정된 퀘스트 ID의 수락/완료를 적용합니다.
            ApplyEntryQuestChanges();
        }
        showingGlovesTutorial = false;
        showingEvidenceTutorial = false;
        activeChoices = null;
        pendingChoice = null;
        pendingNext = null;
        if (choiceView != null) choiceView.Hide();
        if (player != null) player.SetDialogueInputBlocked(false);
        player = null;
        current = null;
        interactionTarget = null;
        IsOpen = false;
        if (panel != null) panel.SetActive(false);
        if (nextArrow != null) nextArrow.anchoredPosition = arrowBasePosition;
        callback?.Invoke();
        // UI를 닫은 뒤 알리므로, 구독자가 대상 오브젝트를 안전하게 제거할 수 있습니다.
        if (completedTarget != null) DialogueCompleted?.Invoke(completedTarget);
        if (hideTarget && completedTarget != null) completedTarget.SetActive(false);
    }

    void OnDisable() { Close(false); }
}
