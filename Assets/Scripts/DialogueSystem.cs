using System.Linq;
using TMPro;
using UnityEngine;

// 열린 프레임의 Z 입력을 대사 넘기기로 다시 처리하지 않도록 상호작용보다 늦게 갱신.
[DefaultExecutionOrder(200)]
public class DialogueSystem : MonoBehaviour
{
    [Header("대사와 공유 진행도")]
    [SerializeField] DialogueDatabase database;
    [SerializeField] int progress;
    [Header("대화창 연결")]
    [SerializeField] GameObject panel;
    [SerializeField] TextMeshProUGUI speakerText;
    [SerializeField] GameObject speakerPlate;
    [SerializeField] TextMeshProUGUI bodyText;
    [SerializeField] RectTransform nextArrow;
    [SerializeField] DialogueChoiceView choiceView;
    DialogueDatabase.Choice[] activeChoices;
    string interactionObjectName;
    [Header("선택한 대사를 말하는 이름")]
    [SerializeField] string playerSpeakerName = "플레이어";
    DialogueDatabase.Choice pendingChoice;
    DialogueDatabase.Entry pendingNext;
    [SerializeField] bool allowZ = true;
    [SerializeField] bool allowClick = true;

    [Header("글자 표시 속도")]
    [Min(1f)] [SerializeField] float charactersPerSecond = 30f;
    [Min(1f)] [SerializeField] float fastForwardMultiplier = 10f;
    int visibleCharacters;
    int pageEnd;
    float characterRemainder;
    public bool IsTyping => IsOpen && visibleCharacters < pageEnd;

    public int Progress { get => progress; set => progress = value; }
    public bool IsOpen { get; private set; }
    public DialogueDatabase Database { get => database; set => database = value; }
    System.Action completionCallback;
    DialogueDatabase.Entry current;
    Move player;
    int lineIndex;
    int openedFrame;
    int lastAdvancedFrame = -1;
    Vector2 arrowBasePosition;
    DialogueHistoryView historyView;
    DialogueHistoryView.Entry historyEntry;
    bool eventPlayerLine;
    bool preserveHistoryBetweenLines;
    public static bool AnyDialogueOpen => FindObjectsByType<DialogueSystem>(FindObjectsSortMode.None).Any(d => d.IsOpen);

    void RecordVisibleText()
    {
        if (historyEntry == null || bodyText == null) return;
        int count = Mathf.Min(visibleCharacters, bodyText.textInfo.characterCount);
        int end = count > 0 ? bodyText.textInfo.characterInfo[count - 1].index + bodyText.textInfo.characterInfo[count - 1].stringLength : 0;
        DialogueHistoryView.Reveal(historyEntry, bodyText.text.Substring(0, Mathf.Min(end, bodyText.text.Length)));
    }

    public static DialogueSystem FindFor(GameObject target)
    {
        foreach (var dialogue in FindObjectsByType<DialogueSystem>(FindObjectsSortMode.None))
            if (dialogue.gameObject.scene == target.scene) return dialogue;
        return null;
    }

    void Awake()
    {
        historyView = GetComponent<DialogueHistoryView>();
        if (historyView == null) historyView = gameObject.AddComponent<DialogueHistoryView>();
        if (speakerPlate == null && speakerText != null && speakerText.transform.parent != null &&
            speakerText.transform.parent.name == "SpeakerPlate")
            speakerPlate = speakerText.transform.parent.gameObject;
        if (nextArrow != null) arrowBasePosition = nextArrow.anchoredPosition;
        if (panel != null) panel.SetActive(false);
    }

    public bool TryStart(GameObject target, Move speakerPlayer)
    {
        if (IsOpen || target == null || speakerPlayer == null || database == null) return false;
        var entry = database.Find(target.name, progress);
        if (entry == null || entry.lines == null || entry.lines.Length == 0) return false;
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
        return true;
    }

    // 씬 이벤트/토론도 기존 페이지 나누기와 글자 표시를 그대로 사용한다.
    public bool ShowConversation(string speaker, string[] lines, System.Action onCompleted, bool isPlayerLine = false, bool keepHistory = false)
    {
        if (IsOpen || lines == null || lines.Length == 0 || panel == null || speakerText == null || bodyText == null) return false;
        if (!keepHistory) DialogueHistoryView.ClearConversation();
        preserveHistoryBetweenLines = keepHistory;
        eventPlayerLine = isPlayerLine;
        interactionObjectName = speaker ?? "";
        current = new DialogueDatabase.Entry { speakerName = speaker ?? "", lines = lines };
        player = null;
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
        speakerText.text = name ?? "";
        bool named = !string.IsNullOrWhiteSpace(name);
        if (speakerPlate != null) speakerPlate.SetActive(named);
        else speakerText.gameObject.SetActive(named);
    }

    void ShowLine()
    {
        activeChoices = null;
        if (choiceView != null) choiceView.Hide();
        SetSpeaker(string.IsNullOrEmpty(current.speakerName) ? interactionObjectName : current.speakerName);
        bodyText.text = current.lines[lineIndex] ?? "";
        historyEntry = DialogueHistoryView.Begin(speakerText.text, eventPlayerLine);
        bodyText.pageToDisplay = 1;
        BeginPage();
    }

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

    void AdvanceTyping(float deltaTime)
    {
        if (!IsTyping) return;
        float multiplier = GameplayInput.FastDialogueHeld ? Mathf.Max(1f, fastForwardMultiplier) : 1f;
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

    void Update()
    {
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

    void NextLine()
    {
        lineIndex++;
        if (lineIndex >= current.lines.Length) Close(true);
        else ShowLine();
    }

    bool TryShowChoices()
    {
        if (!IsOpen || IsTyping || pendingChoice != null || choiceView == null) return false;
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

    void ApplyEntryProgress()
    {
        if (current != null && current.changeProgressOnFinish) progress = current.progressAfterFinish;
    }

    void ApplyCompletionReward()
    {
        // 대사를 끝까지 본 경우에만 DialogueDatabase에 설정된 유물을 보유 처리합니다.
        // -1은 보상 없음이며, 유물 번호는 RelicInventoryController의 목록 순서를 사용합니다.
        if (current != null && current.rewardRelicIndex >= 0)
            RelicInventoryController.SetOwned(current.rewardRelicIndex, true);
    }

    public void SelectChoice(int index)
    {
        if (NotebookController.IsBlocking || DialogueHistoryView.IsBlocking || !IsOpen || pendingChoice != null || activeChoices == null || index < 0 || index >= activeChoices.Length) return;
        var choice = activeChoices[index];
        if (choice == null) return;
        DialogueDatabase.Entry next = null;
        if (!string.IsNullOrWhiteSpace(choice.nextDialogueId))
        {
            next = database.FindById(choice.nextDialogueId);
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
        openedFrame = Time.frameCount;
        SetSpeaker(playerSpeakerName);
        bodyText.text = choice.text ?? "";
        historyEntry = DialogueHistoryView.Begin(playerSpeakerName, true);
        bodyText.pageToDisplay = 1;
        BeginPage();
    }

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
        if (completed && IsOpen)
        {
            ApplyEntryProgress();
            ApplyCompletionReward();
        }
        activeChoices = null;
        pendingChoice = null;
        pendingNext = null;
        if (choiceView != null) choiceView.Hide();
        if (player != null) player.SetDialogueInputBlocked(false);
        player = null;
        current = null;
        IsOpen = false;
        if (panel != null) panel.SetActive(false);
        if (nextArrow != null) nextArrow.anchoredPosition = arrowBasePosition;
        callback?.Invoke();
    }

    void OnDisable() { Close(false); }
}