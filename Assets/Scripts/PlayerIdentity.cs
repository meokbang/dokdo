using UnityEngine;

// 대사에서는 {playerName}을 쓰면 입력한 이름으로 표시됩니다.
public static class PlayerIdentity
{
    public static string Name { get; private set; } = "플레이어";
    public static void SetName(string value) => Name = string.IsNullOrWhiteSpace(value) ? "플레이어" : value.Trim();
    public static string ResolveSpeaker(string value) =>
        value == "플레이어" || value == "주인공" || value == "{playerName}" ? Name : ResolveText(value);
    public static string ResolveText(string value) => (value ?? "").Replace("{playerName}", Name).Replace("플레이어", Name).Replace("주인공", Name);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => SetName(null);
}
