using System;
using UnityEngine;

// 증거품과 별도로 보관하는 도구 상태입니다.
public static class PlayerTools
{
    public static bool HasCarpentryGloves { get; private set; }
    public static event Action Changed;
    // 현재 등록된 모든 도구를 지급합니다. 도구가 추가되면 이곳에 획득 처리를 더합니다.
    public static void AcquireAll() => AcquireCarpentryGloves();
    public static void AcquireCarpentryGloves() => Restore(true);
    public static void Restore(bool hasGloves)
    {
        HasCarpentryGloves = hasGloves;
        Changed?.Invoke();
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { HasCarpentryGloves = false; Changed = null; }
}
