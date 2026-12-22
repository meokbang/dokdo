using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class TrashPickup : MonoBehaviour
{
    [SerializeField] string pickupId;
    public string Id => pickupId;
    public int CollectedCount => TrashCollection.Count;
    bool removed;
    void Awake()
    {
        if (string.IsNullOrEmpty(pickupId)) pickupId = gameObject.scene.path + ":" + transform.position.ToString("R");
        GetComponent<BoxCollider2D>().isTrigger = false;
    }
    void OnEnable() { TrashCollection.Changed += Refresh; Refresh(); }
    void OnDisable() { TrashCollection.Changed -= Refresh; }
    void Refresh()
    {
        if (Application.isPlaying && TrashCollection.Contains(pickupId)) Remove();
    }
    public void Collect()
    {
        if (removed) return;
        InteractionSparkle.MarkInteracted(gameObject);
        TrashCollection.Collect(pickupId);
        Remove();
    }
    void Remove()
    {
        if (removed) return;
        removed = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
#if UNITY_EDITOR
    void OnValidate()
    {
        if (Application.isPlaying || !gameObject.scene.IsValid() ||
            string.IsNullOrEmpty(gameObject.scene.path) ||
            !gameObject.scene.path.EndsWith(".unity", System.StringComparison.OrdinalIgnoreCase)) return;
        bool duplicate = false;
        foreach (var other in FindObjectsByType<TrashPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (other != null && other != this && other.pickupId == pickupId && !string.IsNullOrEmpty(pickupId)) { duplicate = true; break; }
        if (string.IsNullOrEmpty(pickupId) || duplicate) pickupId = System.Guid.NewGuid().ToString("N");
    }
#endif
}
