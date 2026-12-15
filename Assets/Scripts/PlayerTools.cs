using System;
using UnityEngine;

// 증거품과 별도로 보관하는 도구 상태입니다.
public static class PlayerTools
{
    public static bool HasCarpentryGloves { get; private set; }
    public static bool HasClimbingAxe { get; private set; }
    public static event Action Changed;
    // 현재 등록된 모든 도구를 지급합니다. 도구가 추가되면 이곳에 획득 처리를 더합니다.
    public static void AcquireAll() => Restore(true, true);
    // 다른 도구의 보유 상태를 유지하면서 해당 도구만 지급합니다.
    public static void AcquireCarpentryGloves() => Restore(true, HasClimbingAxe);
    public static void AcquireClimbingAxe() => Restore(HasCarpentryGloves, true);
    public static void Restore(bool hasGloves, bool hasClimbingAxe = false)
    {
        HasCarpentryGloves = hasGloves;
        HasClimbingAxe = hasClimbingAxe;
        Changed?.Invoke();
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { HasCarpentryGloves = false; HasClimbingAxe = false; Changed = null; }
}
