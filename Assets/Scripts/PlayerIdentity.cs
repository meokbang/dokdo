using UnityEngine;

// 대사에서는 {playerName}을 쓰면 입력한 이름으로 표시됩니다.
public static class PlayerIdentity
{
    public static string Name { get; private set; } = "플레이어";
    public static void SetName(string value) => Name = string.IsNullOrWhiteSpace(value) ? "플레이어" : value.Trim();
    public static string ResolveSpeaker(string value) =>
        value == "플레이어" || value == "주인공" || value == "{playerName}" ? Name : ResolveText(value);
    public static string ResolveText(string value)
    {
        string text = value ?? "";
        char last = Name[Name.Length - 1];
        bool hasFinalConsonant = last >= '\uAC00' && last <= '\uD7A3' && (last - '\uAC00') % 28 != 0;
        string subject = Name + (hasFinalConsonant ? "이" : "가");
        // 이름을 치환하기 전에 이/가 조사를 함께 처리합니다.
        text = text.Replace("{playerName}이", "{playerSubject}").Replace("{playerName}가", "{playerSubject}")
            .Replace("플레이어이", "{playerSubject}").Replace("플레이어가", "{playerSubject}")
            .Replace("주인공이", "{playerSubject}").Replace("주인공가", "{playerSubject}");
        return text.Replace("{playerName}", Name).Replace("플레이어", Name).Replace("주인공", Name)
            .Replace("{playerSubject}", subject);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => SetName(null);
}
