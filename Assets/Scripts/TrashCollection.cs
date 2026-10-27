using System;
using System.Collections.Generic;
using UnityEngine;

public static class TrashCollection
{
    public const int Maximum = 10;
    public static int Count { get; private set; }
    static readonly HashSet<string> collected = new();
    public static event Action Changed;
    public static bool Contains(string id) => !string.IsNullOrEmpty(id) && collected.Contains(id);
    public static string[] CollectedIds { get { var result = new string[collected.Count]; collected.CopyTo(result); return result; } }
    public static bool Collect(string id)
    {
        if (string.IsNullOrEmpty(id) || !collected.Add(id)) return false;
        Count = Mathf.Min(Maximum, Count + 1);
        Changed?.Invoke();
        return true;
    }
    public static void Restore(int count, string[] ids)
    {
        Count = Mathf.Clamp(count, 0, Maximum);
        collected.Clear();
        if (ids != null) foreach (var id in ids) if (!string.IsNullOrEmpty(id)) collected.Add(id);
        Changed?.Invoke();
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { Count = 0; collected.Clear(); Changed = null; }
}
