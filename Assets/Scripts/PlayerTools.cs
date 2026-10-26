using System;
using UnityEngine;

// 증거품과 별도로 보관하는 도구 상태입니다.
public static class PlayerTools
{
    public static bool HasCarpentryGloves { get; private set; }
    public static event Action Changed;
    public static void AcquireCarpentryGloves() => Restore(true);
    public static void Restore(bool hasGloves)
    {
        HasCarpentryGloves = hasGloves;
        Changed?.Invoke();
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { HasCarpentryGloves = false; Changed = null; }
}
