using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[DefaultExecutionOrder(300)]
public class DiscussionController : MonoBehaviour
{
    public enum Phase { Dialogue, Evidence, Statements, Strategy, Finished }
    [Header("시작 증거품 지급")]
    [Tooltip("켜면 시작 시 증거품 4개를 지급합니다. 끄면 기존 인벤토리 보유 정보만 사용합니다.")]
    [SerializeField] bool grantStartingEvidence = true;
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
    public Phase CurrentPhase => phase;
    public bool GrantStartingEvidence { get => grantStartingEvidence; set => grantStartingEvidence = value; }

    void Start()
    {
        if (scenario == null || !scenario.IsValid(out _) || dialogue == null || choiceView == null ||
            evidenceView == null || choiceHost == null || choiceTitle == null || font == null || hintButton == null)
        {
            Debug.LogError("DiscussionController의 토론 데이터와 UI 연결을 확인하세요.", this);
            enabled = false;
            return;
        }
        hintButton.onClick.AddListener(RequestHint);
        evidenceView.Hide();
        choiceHost.gameObject.SetActive(false);
        hintButton.gameObject.SetActive(false);
        if (grantStartingEvidence)
            foreach (var item in scenario.evidence) RelicInventoryController.SetOwned(item.relicIndex, true);
        Say(scenario.fishermanName, scenario.openingLines, ShowEvidence);
    }

    void Update()
    {
        if (GameplayInput.CancelPressed && GoBack()) return;
        if (phase == Phase.Evidence) evidenceView.PollInput();
        else if (phase == Phase.Statements || phase == Phase.Strategy) choiceView.PollInput(true, true);
    }

    void SetPhase(Phase value)
    {
        phase = value;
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
        if (!dialogue.ShowConversation(speaker, lines, next))
            Debug.LogError("토론 대화창을 열 수 없습니다. UI 연결과 기존 대화를 확인하세요.", this);
    }

    void Say(string speaker, string line, Action next) => Say(speaker, new[] { line }, next);

    public void ShowEvidence()
    {
        available.Clear();
        var names = new List<string>();
        for (int i = 0; i < scenario.evidence.Length; i++)
        {
            var item = scenario.evidence[i];
            if (!RelicInventoryController.IsOwned(item.relicIndex)) continue;
            available.Add(i);
            names.Add((i + 1) + ". " + item.displayName);
        }
        SetPhase(Phase.Evidence);
        evidenceView.Show(names.ToArray(), ChooseEvidence);
        int previous = available.IndexOf(selectedEvidence);
        if (previous >= 0) evidenceView.MoveSelection(previous);
    }

    public void ChooseEvidence(int visibleIndex)
    {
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
        if (phase != Phase.Statements || index < 0 || index >= scenario.evidence[selectedEvidence].statements.Length) return;
        var statement = scenario.evidence[selectedEvidence].statements[index];
        // 독립적인 확률: 메탄 특수 문구 30%, 어부 통증 반응은 각각 50%.
        bool oneHit = statement.rollOneHit && UnityEngine.Random.value < scenario.oneHitChance;
        string pain = scenario.painReplies[UnityEngine.Random.value < 0.5f ? 0 : 1];
        var playerLines = oneHit ? new[] { statement.text, scenario.oneHitLine } : new[] { statement.text };
        Say(scenario.playerName, playerLines, () => Respond(statement.response, pain));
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
        if (phase != Phase.Strategy || !hintUnlocked) return;
        Say(scenario.chiefName, scenario.hintLines, ShowStrategy);
    }

    public void ChooseStrategy(int index)
    {
        if (phase != Phase.Strategy || index < 0 || index >= scenario.strategyOptions.Length) return;
        Say(scenario.playerName, scenario.strategyOptions[index], () => {
            if (index != scenario.correctStrategyIndex)
                Say(scenario.fishermanName, scenario.wrongStrategyReply,
                    () => Say("", scenario.retryNarration, ShowStrategy));
            else
                Say("", scenario.victoryLines, () => SetPhase(Phase.Finished));
        });
    }

    void OnDestroy()
    {
        if (hintButton != null) hintButton.onClick.RemoveListener(RequestHint);
    }
}
