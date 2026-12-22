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
    [Tooltip("설정값이 플레이어 몸보다 좁으면 몸 크기를 최소 검사 폭으로 사용합니다.")]
    [Min(0.01f)] public float interactionWidth = 0.8f;
    public LayerMask interactionLayers = ~0;
    [Range(16, 128)] public int areaSamplesPerAxis = 64;
    // 이전 버전 저장 데이터 호환용. 새 대사는 DialogueDatabase 에셋에서 설정한다.
    [HideInInspector] public NamedValue[] namedValues = {
        new NamedValue { objectName = "Box", value = "여기에 Box의 출력 값을 작성하세요." },
        new NamedValue { objectName = "Rocky", value = "여기에 Rocky의 출력 값을 작성하세요." }
    };
    [Header("대화 시스템")]
    [SerializeField] DialogueSystem dialogueSystem;
    static bool IsDialogueTarget(Transform target)
    {
        return target.CompareTag(InteractionTag) || string.Equals(target.tag, "NPC", StringComparison.OrdinalIgnoreCase);
    }

    [Header("상호작용 진단 (플레이 중 Z를 누르면 갱신)")]
    [SerializeField] string lastInteractionStatus = "대기";
    public string LastInteractionStatus => lastInteractionStatus;
    Move movement;
    Collider2D body;
    PushableRock activePush;
    /// <summary>밀기 시도가 성공하고 돌이 실제로 밀리는 동안에만 참입니다.</summary>
    public bool IsPushing => activePush != null && activePush.isActiveAndEnabled && activePush.IsPushing;
    public Vector2 PushDirection { get; private set; }
    public int PushSequenceId { get; private set; }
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
        // 대화 대상은 Z뿐 아니라 Enter와 Space로도 시작할 수 있습니다.
        if (GameplayInput.DialoguePressed) TryInteract();
    }
    void GetCheckBox(out Vector2 center, out Vector2 size, Vector2? capturedDirection = null)
    {
        if (movement == null) movement = GetComponent<Move>();
        if (body == null) body = GetComponent<Collider2D>();
        Bounds bounds = body != null ? body.bounds : new Bounds(transform.position, Vector3.zero);
        Vector2 direction = capturedDirection ?? movement.FacingDirection;
        float distance = Mathf.Max(0.01f, interactionDistance);
        // 몸이 NPC에 닿아 있는데 좁은 검사 폭 때문에 감지하지 못하는 상황을 방지한다.
        float bodyWidth = direction.x != 0f ? bounds.size.y : bounds.size.x;
        float width = Mathf.Max(0.01f, Mathf.Max(interactionWidth, bodyWidth));
        float edge = Mathf.Abs(direction.x) * bounds.extents.x + Mathf.Abs(direction.y) * bounds.extents.y;
        center = (Vector2)bounds.center + direction * (edge + distance * 0.5f);
        size = direction.x != 0f ? new Vector2(distance, width) : new Vector2(width, distance);
    }
    public GameObject FindBestTarget() => FindBestTarget(movement != null ? movement.FacingDirection : GetComponent<Move>().FacingDirection);
    GameObject FindBestTarget(Vector2 direction)
    {
        GetCheckBox(out Vector2 center, out Vector2 size, direction);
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
                if (!IsDialogueTarget(owner) && !owner.CompareTag(PushableRockTag) && owner.GetComponent<RatController>() == null) continue;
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
        if (movement.InputBlocked) { lastInteractionStatus = "입력 차단 중"; return; }
        Vector2 pushDirection = movement.CaptureInteractionDirection();
        GameObject target = FindBestTarget(pushDirection);
        if (target == null) { lastInteractionStatus = "앞쪽에 대상이 없습니다. 방향과 거리를 확인하세요."; return; }
        lastInteractionStatus = "대상: " + target.name;
        var climbingEntrance = target.GetComponent<ClimbingEntrance>();
        if (climbingEntrance != null) { climbingEntrance.TryInteract(movement); return; }
        var door = target.GetComponent<SceneTransition>();
        if (door != null) { door.TryInteract(movement); return; }
        var nest = target.GetComponent<SeagullNest>();
        if (nest != null) { nest.TryExamine(movement); return; }
        var honeysuckle = target.GetComponent<HoneysuckleInteraction>();
        if (honeysuckle != null) { honeysuckle.TryTaste(movement); return; }
        var book = target.GetComponent<StorageBookInteraction>();
        if (book != null) { book.TryRead(movement); return; }
        var paper = target.GetComponent<PaperNote>();
        if (paper != null) { paper.TryRead(movement); return; }
        var trash = target.GetComponent<TrashPickup>();
        if (trash != null)
        {
            trash.Collect();
            lastInteractionStatus = $"쓰레기 수집: {TrashCollection.Count} / {TrashCollection.Maximum}";
            // 청소 완료 안내가 끝난 뒤 QuestGuideController에서 암전과 귀환을 시작합니다.
            return;
        }
        foreach (var encounter in UnityEngine.Object.FindObjectsByType<VillageDiscussionEncounter>(FindObjectsSortMode.None))
            if (encounter.gameObject.scene == gameObject.scene && encounter.TryTalkAfterVictory(target, movement)) return;
        var chief = target.GetComponent<ChiefDialogue>();
        if (chief != null) { chief.TryTalk(movement); return; }
        var axeGiver = target.GetComponent<ClimbingAxeGiver>();
        if (axeGiver != null) { axeGiver.TryTalk(movement); return; }
        var rat = target.GetComponent<RatController>();
        if (rat != null) { rat.Interact(movement); return; }
        if (target.CompareTag(PushableRockTag))
        {
            movement.LockFacingForInteraction();
            if (!PlayerTools.HasCarpentryGloves)
            { lastInteractionStatus = "목공장갑이 필요합니다."; return; }
            var rock = target.GetComponent<PushableRock>();
            if (rock != null && rock.TryPush(pushDirection))
            {
                lastInteractionStatus = "돌 밀기 시작: " + target.name;
                activePush = rock;
                PushDirection = pushDirection;
                PushSequenceId++;
                movement.SetPushMovementBlocked(true);
            }
            else lastInteractionStatus = rock == null ? "밀 수 없는 고정 돌: " + target.name : "이동 경로가 막힘: " + target.name;
            return;
        }
        if (IsDialogueTarget(target.transform))
        {
            if (dialogueSystem == null) dialogueSystem = DialogueSystem.FindFor(gameObject);
            if (dialogueSystem != null && dialogueSystem.TryStart(target, movement)) { lastInteractionStatus = "대화 열림: " + target.name; return; }
            lastInteractionStatus = "대사 또는 UI 연결 확인: " + target.name;
            Debug.LogWarning("대사가 없습니다: " + target.name + " (오브젝트 이름과 현재 진행도를 확인하세요)", target);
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
