using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[DefaultExecutionOrder(300)]
public class DiscussionController : MonoBehaviour
{
    public enum Phase { Dialogue, Evidence, Statements, Strategy, Finished }
    [Header("토론 데이터")]
    [SerializeField] DiscussionScenario scenario;
    [Header("씬 UI 연결")]
    [SerializeField] DialogueSystem dialogue;
    [SerializeField] DialogueChoiceView choiceView;
    [SerializeField] DiscussionEvidenceView evidenceView;
    [SerializeField] RectTransform choiceHost;
    [SerializeField] TextMeshProUGUI choiceTitle;
    [SerializeField] TMP_FontAsset font;
    [SerializeField] UnityEngine.UI.Button hintButton;
    readonly List<int> available = new List<int>();
    Phase phase;
    int selectedEvidence;
    bool hintUnlocked;
    [SerializeField] GameObject historyHint;
    public Phase CurrentPhase => phase;

    System.Collections.IEnumerator Start()
    {
        LayoutSelectionUI();
        if (evidenceView != null) evidenceView.Hide();
        if (choiceHost != null) choiceHost.gameObject.SetActive(false);
        if (hintButton != null) hintButton.gameObject.SetActive(false);
        // 암전이 걷힌 뒤에만 첫 대사와 토론 입력을 시작합니다.
        while (MapTransitionManager.IsTravelInProgress) yield return null;
        if (scenario == null || !scenario.IsValid(out _) || dialogue == null || choiceView == null ||
            evidenceView == null || choiceHost == null || choiceTitle == null || font == null || hintButton == null)
        {
            Debug.LogError("DiscussionController의 토론 데이터와 UI 연결을 확인하세요.", this);
            enabled = false;
            yield break;
        }
        DialogueHistoryView.ClearConversation();
        hintButton.onClick.AddListener(RequestHint);
        evidenceView.Hide();
        choiceHost.gameObject.SetActive(false);
        hintButton.gameObject.SetActive(false);
        Say(scenario.fishermanName, scenario.openingLines, ShowEvidence);
    }

    void Update()
    {
        if (MapTransitionManager.IsTravelInProgress) return;
        if (phase != Phase.Finished && !dialogue.IsOpen && GameplayInput.HistoryPressed)
        {
            dialogue.ToggleHistory();
            return;
        }
        if (DialogueHistoryView.IsBlocking) return;
        if (GameplayInput.CancelPressed && GoBack()) return;
        if (phase == Phase.Evidence) evidenceView.PollInput();
        else if (phase == Phase.Statements || phase == Phase.Strategy) choiceView.PollInput(true, true);
    }

    void SetPhase(Phase value)
    {
        phase = value;
        if (historyHint != null) historyHint.SetActive(value != Phase.Finished);
        if (value == Phase.Finished) DialogueHistoryView.ClearConversation();
        hintButton.gameObject.SetActive(hintUnlocked && value != Phase.Finished);
        hintButton.interactable = hintUnlocked && value == Phase.Strategy;
        // EventSystem이 이전 힌트 버튼을 선택한 채 Enter/Space를 다시 실행하지 않도록 한다.
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
    }

    void Say(string speaker, string[] lines, Action next)
    {
        evidenceView.Hide();
        choiceView.Hide();
        choiceHost.gameObject.SetActive(false);
        SetPhase(Phase.Dialogue);
        if (!dialogue.ShowConversation(speaker, lines, next, speaker == scenario.playerName, keepHistory: true))
            Debug.LogError("토론 대화창을 열 수 없습니다. UI 연결과 기존 대화를 확인하세요.", this);
    }

    void Say(string speaker, string line, Action next) => Say(speaker, new[] { line }, next);

    public void ShowEvidence()
    {
        available.Clear();
        var names = new List<string>();
        var icons = new List<Sprite>();
        for (int i = 0; i < scenario.evidence.Length; i++)
        {
            var item = scenario.evidence[i];
            if (!RelicInventoryController.IsOwned(item.relicIndex)) continue;
            available.Add(i);
            names.Add(item.displayName);
            // 미보유 증거품을 제외한 뒤 이름과 이미지가 같은 순서를 유지하게 합니다.
            icons.Add(item.icon);
        }
        SetPhase(Phase.Evidence);
        evidenceView.Show(names.ToArray(), ChooseEvidence, icons.ToArray());
        int previous = available.IndexOf(selectedEvidence);
        if (previous >= 0) evidenceView.SelectImmediate(previous);
    }

    public void ChooseEvidence(int visibleIndex)
    {
        if (DialogueHistoryView.IsBlocking) return;
        if (phase != Phase.Evidence || visibleIndex < 0 || visibleIndex >= available.Count) return;
        selectedEvidence = available[visibleIndex];
        evidenceView.Hide();
        ShowStatements();
    }

    void ShowStatements()
    {
        var item = scenario.evidence[selectedEvidence];
        ShowChoices(item.displayName + " · 할 말 선택", Array.ConvertAll(item.statements, s => s.text), ChooseStatement, Phase.Statements);
    }

    // X는 선택 화면에서만 취소한다. 대화 중 X의 기존 글자 가속은 유지한다.
    public bool GoBack()
    {
        if (DialogueHistoryView.IsBlocking) return false;
        if (phase != Phase.Statements && phase != Phase.Strategy) return false;
        choiceView.Hide();
        choiceHost.gameObject.SetActive(false);
        if (phase == Phase.Statements) ShowEvidence();
        else ShowStatements();
        return true;
    }

    void ShowChoices(string title, string[] options, Action<int> choose, Phase nextPhase)
    {
        SetPhase(nextPhase);
        choiceHost.gameObject.SetActive(true);
        choiceTitle.text = title;
        var choices = Array.ConvertAll(options, s => new DialogueDatabase.Choice { text = s });
        choiceView.Show(choiceHost, font, choices, choose, true, new Vector2(116f, 68f), .8f);
    }

    void LayoutSelectionUI()
    {
        // 검정 글자가 맵 위에 묻히지 않도록 토론 안내판만 불투명하게 합니다.
        foreach (var image in GetComponentsInChildren<UnityEngine.UI.Image>(true))
            if (image.name.EndsWith(" Background") || image.gameObject == historyHint)
                image.color = new Color(.96f, .91f, .8f, 1f);
        if (historyHint != null)
        {
            var hintRect = historyHint.GetComponent<RectTransform>();
            hintRect.anchorMin = new Vector2(.22f, 1f);
            hintRect.anchorMax = new Vector2(.78f, 1f);
            hintRect.pivot = new Vector2(.5f, 1f);
            hintRect.anchoredPosition = new Vector2(0, -12f);
            hintRect.sizeDelta = new Vector2(0, 32f);
            var hintText = historyHint.GetComponentInChildren<TMP_Text>(true);
            if (hintText != null)
            {
                hintText.rectTransform.anchorMin = Vector2.zero;
                hintText.rectTransform.anchorMax = Vector2.one;
                hintText.rectTransform.offsetMin = new Vector2(12, 6);
                hintText.rectTransform.offsetMax = new Vector2(-12, -6);
                hintText.enableAutoSizing = true;
                hintText.fontSizeMin = 12;
                hintText.fontSizeMax = 20;
                hintText.alignment = TextAlignmentOptions.Center;
                hintText.color = Color.black;
            }
        }
        // 위에서부터 기록 안내, 질문, 선택지, 조작 안내의 공간을 구분한다.
        if (evidenceView != null)
            PlaceHeader(evidenceView.transform.Find("SelectedEvidence Background") as RectTransform);
        if (choiceTitle != null)
            PlaceHeader(choiceTitle.transform.parent as RectTransform);
        var help = choiceHost != null ? choiceHost.Find("ChoiceHelp Background") as RectTransform : null;
        if (help != null)
        {
            help.anchorMin = new Vector2(.08f, 0f);
            help.anchorMax = new Vector2(.92f, 0f);
            help.pivot = new Vector2(.5f, 0f);
            help.anchoredPosition = new Vector2(0f, 20f);
            help.sizeDelta = new Vector2(0f, 42f);
        }
    }

    static void PlaceHeader(RectTransform header)
    {
        if (header == null) return;
        header.anchorMin = new Vector2(.06f, 1f);
        header.anchorMax = new Vector2(.94f, 1f);
        header.pivot = new Vector2(.5f, 1f);
        header.anchoredPosition = new Vector2(0f, -56f);
        header.sizeDelta = new Vector2(0f, 48f);
    }

    public void ChooseStatement(int index)
    {
        if (DialogueHistoryView.IsBlocking) return;
        if (phase != Phase.Statements || index < 0 || index >= scenario.evidence[selectedEvidence].statements.Length) return;
        var statement = scenario.evidence[selectedEvidence].statements[index];
        // 독립적인 확률: 메탄 특수 문구 30%, 어부 통증 반응은 각각 50%.
        bool oneHit = statement.rollOneHit && UnityEngine.Random.value < scenario.oneHitChance;
        string pain = scenario.painReplies[UnityEngine.Random.value < 0.5f ? 0 : 1];
        Say(scenario.playerName, statement.text, () => {
            if (oneHit)
                Say("", scenario.oneHitLine, () => Respond(statement.response, pain, statement.replyOverride));
            else
                Respond(statement.response, pain, statement.replyOverride);
        });
    }

    void Respond(DiscussionScenario.Response response, string pain, string replyOverride)
    {
        if (response == DiscussionScenario.Response.StrategyQuestion)
        {
            Say(scenario.fishermanName, scenario.strategyQuestion,
                () => Say(scenario.chiefName, scenario.chiefIntroduction, () => { hintUnlocked = true; ShowStrategy(); }));
            return;
        }
        string reply = !string.IsNullOrWhiteSpace(replyOverride) ? replyOverride :
            response == DiscussionScenario.Response.Pain ? pain :
            response == DiscussionScenario.Response.FlagDenied ? scenario.flagReply :
            response == DiscussionScenario.Response.WrongRecord ? scenario.wrongRecordReply :
            response == DiscussionScenario.Response.TurtleShip ? scenario.turtleReply : scenario.dismissReply;
        Say(scenario.fishermanName, reply, () =>
            Say("", scenario.retryNarration, () =>
                Say(scenario.fishermanName, scenario.repeatLine, ShowEvidence)));
    }

    void ShowStrategy() => ShowChoices("이사부가 사용한 전략은?", scenario.strategyOptions, ChooseStrategy, Phase.Strategy);

    public void RequestHint()
    {
        if (DialogueHistoryView.IsBlocking) return;
        if (phase != Phase.Strategy || !hintUnlocked) return;
        Say(scenario.chiefName, scenario.hintLines, ShowStrategy);
    }

    public void ChooseStrategy(int index)
    {
        if (DialogueHistoryView.IsBlocking) return;
        if (phase != Phase.Strategy || index < 0 || index >= scenario.strategyOptions.Length) return;
        Say(scenario.playerName, scenario.strategyOptions[index], () => {
            if (index != scenario.correctStrategyIndex)
                Say(scenario.fishermanName, scenario.wrongStrategyReply,
                    () => Say("", scenario.retryNarration, ShowStrategy));
            else
                Say(scenario.fishermanName, scenario.correctStrategyFisherReply,
                    () => Say(scenario.playerName, scenario.correctStrategyPlayerReply,
                        () => Say("", scenario.victoryLines,
                            () => { SetPhase(Phase.Finished); VillageDiscussionEncounter.CompleteVictory(); })));
        });
    }

    void OnDestroy()
    {
        DialogueHistoryView.ClearConversation();
        if (hintButton != null) hintButton.onClick.RemoveListener(RequestHint);
    }
}
