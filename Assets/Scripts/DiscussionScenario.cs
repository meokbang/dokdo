using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Dokdo/Discussion Scenario", fileName = "DiscussionScenario")]
public class DiscussionScenario : ScriptableObject
{
    public enum Response { Pain, Dismiss, FlagDenied, WrongRecord, TurtleShip, StrategyQuestion }
    [Serializable] public class Statement
    {
        [TextArea(2, 5)] public string text;
        public Response response;
        public bool rollOneHit;
        [Tooltip("이 선택지만의 어부 답변입니다. 비워 두면 Response의 기본 답변을 사용합니다.")]
        [TextArea(2, 4)] public string replyOverride;
        public Statement(string text, Response response, bool rollOneHit = false, string replyOverride = null)
        { this.text = text; this.response = response; this.rollOneHit = rollOneHit; this.replyOverride = replyOverride; }
    }
    [Serializable] public class Evidence
    {
        [Tooltip("기존 유물 인벤토리의 0부터 시작하는 번호입니다.")] public int relicIndex;
        public string displayName;
        [Tooltip("토론의 증거품 선택 카드에 표시할 이미지입니다.")]
        public Sprite icon;
        public Statement[] statements;
        public Evidence(int id, string name, params Statement[] statements)
        { relicIndex = id; displayName = name; this.statements = statements; }
    }

    [Header("화자")]
    public string fishermanName = "나쁜 어부";
    public string playerName = "플레이어";
    public string chiefName = "촌장";
    [Header("시작 대화 (각 원소가 별도 대사)")]
    [TextArea(2, 5)] public string[] openingLines = {
        "그 누구의 땅도 아닌데 왜 너네가 막으려 드냐!",
        "어차피 이 땅은 그 누구의 것도 아니니 우린 정당하게 어업을 하고 있다고!"
    };
    [TextArea(2, 5)] public string repeatLine = "어차피 이 땅은 그 누구의 것도 아니니 우린 정당하게 어업을 하고 있다고!";
    [Header("기본 증거품 순서 (획득 순서 정렬은 미구현)")]
    public Evidence[] evidence = {
        new Evidence(0, "돌",
            new Statement("(돌을 던진다.)", Response.Pain),
            new Statement("(돌을 보여준다.)", Response.Dismiss),
            new Statement("이 돌이 우산도가 우리 영토라는 증거입니다!", Response.Dismiss)),
        new Evidence(1, "메탄하이드레이트",
            new Statement("절대영도!", Response.Pain, true),
            new Statement("(얼어버린 내 손을 보여준다.)", Response.Dismiss),
            new Statement("이 얼음이 우산도가 우리 영토라는 증거입니다!", Response.Dismiss)),
        new Evidence(9, "태극기",
            new Statement("(노래를 부르며) 동해물과 백두산이 마르고.....", Response.Dismiss),
            new Statement("우리의 국기가 꽂혀있었으니 우산도가 우리 영토라는 증거입니다!", Response.FlagDenied),
            new Statement("이 국기가 우산도가 우리 영토라는 증거입니다!", Response.Dismiss)),
        new Evidence(16, "삼국사기",
            new Statement("이 자료에는 이사부가 지증왕 13년에 우산국을 복속시켜 해마다 토산물을 바치게 했다고 기록되어 있습니다. 우산도가 우리 영토라는 증거입니다!", Response.StrategyQuestion),
            new Statement("이 자료에는 단군왕검이 기원전 2333년에 고조선을 건국했다고 기록되어 있습니다. 그러므로 우산도는 우리 영토입니다!", Response.WrongRecord),
            new Statement("이 자료에는 이사부가 거북선을 사용해 우산국을 복속시켰다고 적혀 있습니다. 이것이 우산도가 우리 영토라는 증거입니다!", Response.TurtleShip)),
        new Evidence(5, "괭이갈매기의 알",
            new Statement("이 알이 우산도가 우리 영토라는 증거입니다!", Response.Dismiss),
            new Statement("괭이갈매기가 옛날부터 살았기 때문에 우산도가 우리 영토인 것입니다!", Response.Dismiss,
                replyOverride: "괭이갈매기가 살았다고 이 땅이 너희 땅인 게 아니지"),
            new Statement("괭이갈매기의 이름이 울음소리가 고양이 같아서 붙여진 이름이기 때문에 우산도가 우리 영토라는 증거입니다!", Response.Dismiss,
                replyOverride: "이름의 유래를 지금 왜 설명하지?")),
        new Evidence(RelicInventoryController.HoneysuckleFruitRelicIndex, "섬괴불나무의 열매",
            new Statement("이 열매가 우산도가 우리 영토라는 증거입니다!", Response.Dismiss),
            new Statement("이 열매는 우리나라에서만 열리기 때문에 우산도가 우리 영토라는 증거입니다!", Response.Dismiss,
                replyOverride: "이 열매가 열린다고 이 땅이 너희 땅이라는 증거가 되지는 않지!"),
            new Statement("이 열매를 먹어보시면 진실을 알 수 있습니다.", Response.Dismiss,
                replyOverride: "우웩 맛없어.."))
    };
    [Header("어부 반응")]
    public string[] painReplies = { "아야!", "으악!" };
    [TextArea(2, 4)] public string retryNarration = "이 선택은 상황에 맞지 않았다.";
    public string dismissReply = "어쩌라는 거지?";
    public string flagReply = "깃발이 꽂혀있다고 너네 영토인건 아니지!";
    public string wrongRecordReply = "그건 책에도 적혀 있지 않고 관련된 내용도 아닌데~";
    public string turtleReply = "거북선이요? 그게 뭐예요?";
    [Range(0f, 1f)] public float oneHitChance = 0.3f;
    public string oneHitLine = "일격필살!";
    [Header("이사부의 전략")]
    [TextArea(2, 5)] public string strategyQuestion = "어.. 아니야 거짓말 치지마! 분명 틀린부분이 있을거야! 그.. 그럼 이사부가 어떤 전략을 사용했는데?!";
    [TextArea(2, 5)] public string[] chiefIntroduction = {
        "궁금한게 있으면 언제든 옆에서 도와줄테니 한번 물어봐",
        "왼쪽 위에 있는 힌트 버튼을 누르면 도움을 받을 수 있어."
    };
    [TextArea(2, 5)] public string[] hintLines = {
        "그때 우산국 사람들은 섬에 살아서 많은 동물을 잘 몰랐어"
    };
    [TextArea(2, 5)] public string[] strategyOptions = {
        "강력한 화기를 가져와서 위력을 보여주며 협박한 전략이다!",
        "우산국으로 단독으로 들어가서 협상을 하는 전략이다!",
        "우산국 사람들이 사자를 모르는 것을 이용해서 사자상을 보여주며 항복하지 않으면 이 맹수를 풀어버린다고 협박한 전략이다!"
    };
    [Range(0, 2)] public int correctStrategyIndex = 2;
    [TextArea(2, 5)] public string wrongStrategyReply = "어! 너 틀린말 했어 이 책에는 그런 내용이 없다고";
    [TextArea(2, 5)] public string correctStrategyFisherReply = "거짓말! 증거가 있어!?";
    [TextArea(2, 5)] public string correctStrategyPlayerReply = "삼국사기에 전부 쓰여 있잖아!";
    [TextArea(2, 5)] public string[] victoryLines = {
        "나쁜 어부는 말문이 막힌 듯하다.", "토론에서 승리했다."
    };

    public bool IsValid(out string error)
    {
        error = "";
        if (openingLines == null || openingLines.Length == 0 || evidence == null || evidence.Length == 0)
        { error = "시작 대화와 증거품을 설정하세요."; return false; }
        foreach (var item in evidence)
        {
            if (item == null || item.statements == null || item.statements.Length != 3)
            { error = "증거품마다 선택지 3개가 필요합니다."; return false; }
            foreach (var statement in item.statements)
                if (statement == null || string.IsNullOrWhiteSpace(statement.text))
                { error = "빈 증거품 선택지를 확인하세요."; return false; }
        }
        if (strategyOptions == null || strategyOptions.Length != 3 || correctStrategyIndex < 0 || correctStrategyIndex >= strategyOptions.Length ||
            victoryLines == null || victoryLines.Length == 0 || painReplies == null || painReplies.Length != 2 ||
            hintLines == null || hintLines.Length == 0 || chiefIntroduction == null || chiefIntroduction.Length == 0)
        { error = "전략 선택지/정답/승리/힌트/반응 대사를 확인하세요."; return false; }
        return true;
    }
}
