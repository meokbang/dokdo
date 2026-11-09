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
    TextMeshProUGUI historyHint;
    public Phase CurrentPhase => phase;

    System.Collections.IEnumerator Start()
    {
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
        CreateHistoryHint();
        hintButton.onClick.AddListener(RequestHint);
        evidenceView.Hide();
        choiceHost.gameObject.SetActive(false);
        hintButton.gameObject.SetActive(false);
        Say(scenario.fishermanName, scenario.openingLines, ShowEvidence);
    }

    void CreateHistoryHint()
    {
        var canvas = choiceHost.GetComponentInParent<Canvas>();
        historyHint = new GameObject("HistoryHint", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        historyHint.transform.SetParent(canvas.transform, false);
        var rt = historyHint.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.one;
        rt.pivot = Vector2.one;
        rt.sizeDelta = new Vector2(420f, 42f);
        rt.anchoredPosition = new Vector2(-24f, -18f);
        historyHint.font = font;
        historyHint.fontSize = 20f;
        historyHint.color = Color.white;
        historyHint.alignment = TextAlignmentOptions.MidlineRight;
        historyHint.raycastTarget = false;
        historyHint.text = "V키를 누르면 대화 기록을 볼 수 있습니다";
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
        if (historyHint != null) historyHint.gameObject.SetActive(value != Phase.Finished);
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
            names.Add((i + 1) + ". " + item.displayName);
            // 미보유 증거품을 제외한 뒤 이름과 이미지가 같은 순서를 유지하게 합니다.
            icons.Add(item.icon);
        }
        SetPhase(Phase.Evidence);
        evidenceView.Show(names.ToArray(), ChooseEvidence, icons.ToArray());
        int previous = available.IndexOf(selectedEvidence);
        if (previous >= 0) evidenceView.MoveSelection(previous);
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
        choiceView.Show(choiceHost, font, choices, choose, true);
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
                Say("", scenario.oneHitLine, () => Respond(statement.response, pain));
            else
                Respond(statement.response, pain);
        });
    }

    void Respond(DiscussionScenario.Response response, string pain)
    {
        if (response == DiscussionScenario.Response.StrategyQuestion)
        {
            Say(scenario.fishermanName, scenario.strategyQuestion,
                () => Say(scenario.chiefName, scenario.chiefIntroduction, () => { hintUnlocked = true; ShowStrategy(); }));
            return;
        }
        string reply = response == DiscussionScenario.Response.Pain ? pain :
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
