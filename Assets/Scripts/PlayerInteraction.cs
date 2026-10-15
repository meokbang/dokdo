using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Move))]
[DefaultExecutionOrder(100)]
public class PlayerInteraction : MonoBehaviour
{
    public const string InteractionTag = "Interactable";
    public const string PushableRockTag = "PushableRock";
    [Serializable] public class NamedValue
    {
        public string objectName;
        [TextArea] public string value;
    }
    [Min(0.01f)] public float interactionDistance = 1f;
    [Min(0.01f)] public float interactionWidth = 0.8f;
    public LayerMask interactionLayers = ~0;
    [Range(16, 128)] public int areaSamplesPerAxis = 64;
    // 여기에서 오브젝트 이름과 출력 값을 작성하세요.
    // 씬에 저장한 후에는 Inspector의 Named Values에서 수정하세요.
    public NamedValue[] namedValues = {
        new NamedValue { objectName = "Box", value = "여기에 Box의 출력 값을 작성하세요." },
        new NamedValue { objectName = "Rocky", value = "여기에 Rocky의 출력 값을 작성하세요." }
    };
    Move movement;
    Collider2D body;
    PushableRock activePush;
    // 다른 UI의 입력 차단 상태를 덮어쓰지 않고, 밀기 전용 잠금만 관리한다.
    public void ResetPushInteraction()
    {
        activePush = null;
        if (movement == null) movement = GetComponent<Move>();
        movement.SetPushMovementBlocked(false);
    }

    void LateUpdate()
    {
        if (activePush == null || !activePush.IsPushing)
        {
            if (movement != null) movement.SetPushMovementBlocked(false);
            activePush = null;
        }
    }
    void OnDisable()
    {
        if (movement != null) movement.SetPushMovementBlocked(false);
        activePush = null;
    }
    void Awake() { movement = GetComponent<Move>(); body = GetComponent<Collider2D>(); }
    void Update()
    {
        if (!movement.InputBlocked && Input.GetKeyDown(KeyCode.Z)) TryInteract();
    }
    void GetCheckBox(out Vector2 center, out Vector2 size)
    {
        if (movement == null) movement = GetComponent<Move>();
        if (body == null) body = GetComponent<Collider2D>();
        Bounds bounds = body != null ? body.bounds : new Bounds(transform.position, Vector3.zero);
        Vector2 direction = movement.FacingDirection;
        float distance = Mathf.Max(0.01f, interactionDistance);
        float width = Mathf.Max(0.01f, interactionWidth);
        float edge = Mathf.Abs(direction.x) * bounds.extents.x + Mathf.Abs(direction.y) * bounds.extents.y;
        center = (Vector2)bounds.center + direction * (edge + distance * 0.5f);
        size = direction.x != 0f ? new Vector2(distance, width) : new Vector2(width, distance);
    }
    public GameObject FindBestTarget()
    {
        GetCheckBox(out Vector2 center, out Vector2 size);
        var filter = new ContactFilter2D();
        filter.SetLayerMask(interactionLayers);
        filter.useTriggers = true;
        var hits = new List<Collider2D>();
        Physics2D.OverlapBox(center, size, 0f, filter, hits);
        var groups = new Dictionary<GameObject, List<Collider2D>>();
        foreach (var hit in hits)
        {
            // Untagged와 Block 콜라이더는 상호작용 대상 수 및 면적 계산에서 제외한다.
            if (hit.CompareTag("Untagged") || hit.CompareTag("Block")) continue;
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            for (Transform owner = hit.transform; owner != null; owner = owner.parent)
            {
                // Block 부모에 속한 콜라이더도 상호작용 대상으로 사용하지 않는다.
                if (owner.CompareTag("Block")) break;
                if (!owner.CompareTag(InteractionTag) && !owner.CompareTag(PushableRockTag) && owner.GetComponent<RatController>() == null) continue;
                if (owner == transform || transform.IsChildOf(owner)) break;
                if (!groups.TryGetValue(owner.gameObject, out var colliders))
                    groups.Add(owner.gameObject, colliders = new List<Collider2D>());
                colliders.Add(hit);
                break;
            }
        }
        // Untagged와 Block은 위에서 제외했으므로 대상 수와 면적 계산에 들어가지 않는다.
        if (groups.Count == 0) return null;
        if (groups.Count == 1)
        {
            foreach (var target in groups.Keys) return target;
        }

        GameObject best = null;
        int bestCoverage = -1;
        float bestDistance = float.PositiveInfinity;
        int resolution = Mathf.Clamp(areaSamplesPerAxis, 16, 128);
        Vector2 min = center - size * 0.5f;
        foreach (var group in groups)
        {
            // 실제 콜라이더 모양을 균등 샘플링. 겹치는 콜라이더는 중복 계산하지 않는다.
            int coverage = 0;
            float distance = float.PositiveInfinity;
            foreach (var collider in group.Value)
                distance = Mathf.Min(distance, ((Vector2)collider.ClosestPoint(transform.position) - (Vector2)transform.position).sqrMagnitude);
            for (int y = 0; y < resolution; y++)
                for (int x = 0; x < resolution; x++)
                {
                    Vector2 point = min + new Vector2((x + 0.5f) * size.x / resolution, (y + 0.5f) * size.y / resolution);
                    foreach (var collider in group.Value)
                        if (collider.OverlapPoint(point)) { coverage++; break; }
                }
            if (coverage > bestCoverage ||
                (coverage == bestCoverage && (distance < bestDistance ||
                (distance == bestDistance && (best == null || group.Key.GetInstanceID() < best.GetInstanceID())))))
            {
                best = group.Key;
                bestCoverage = coverage;
                bestDistance = distance;
            }
        }
        return best;
    }
    public void TryInteract()
    {
        if (movement == null) movement = GetComponent<Move>();
        if (movement.InputBlocked) return;
        GameObject target = FindBestTarget();
        if (target == null) return;
        var rat = target.GetComponent<RatController>();
        if (rat != null) { rat.Interact(movement); return; }
        if (target.CompareTag(PushableRockTag))
        {
            var rock = target.GetComponent<PushableRock>();
            if (rock != null && rock.TryPush(movement.FacingDirection))
            {
                activePush = rock;
                movement.SetPushMovementBlocked(true);
            }
            return;
        }
        if (namedValues == null) return;
        foreach (var entry in namedValues)
            if (entry != null && string.Equals(entry.objectName, target.name, StringComparison.Ordinal))
            { Debug.Log(entry.value, target); return; }
    }
    void OnDrawGizmosSelected()
    {
        if (GetComponent<Move>() == null) return;
        GetCheckBox(out Vector2 center, out Vector2 size);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(center, size);
    }
}
