using System.Collections.Generic;
using UnityEngine;

// 플레이 시작 전 배치한 위치를 저장하고, 쥐가 플레이어를 발견하면 복원한다.
[DefaultExecutionOrder(-200)]
public class RatPuzzleManager : MonoBehaviour
{
    public Move player;
    [Header("발견 시 플레이어 이동 위치")]
    public Transform playerRespawnPoint;
    public Vector2 playerRespawnPosition = new Vector2(-1f, 0f);
    [Header("쥐 도망 한 칸 크기")]
    [Min(0.01f)] public float cellSize = 1f;
    [Min(0f)] public float detectionCooldown = 0.5f;

    class RockState { public PushableRock rock; public Vector3 position; public Quaternion rotation; }
    class RatState { public RatController rat; public Vector3 position; public RatController.Facing facing; public bool active; }
    readonly List<RockState> rocks = new List<RockState>();
    readonly List<RatState> rats = new List<RatState>();
    readonly List<SpriteRenderer> ground = new List<SpriteRenderer>();
    float nextDetectionTime;
    bool initialized;

    public static RatPuzzleManager FindFor(GameObject target)
    {
        foreach (var manager in FindObjectsByType<RatPuzzleManager>(FindObjectsSortMode.None))
            if (manager.gameObject.scene == target.scene) return manager;
        return null;
    }

    void Start() { CaptureInitialState(); }
    public void CaptureInitialState()
    {
        rocks.Clear(); rats.Clear(); ground.Clear();
        if (player == null)
            foreach (var item in FindObjectsByType<Move>(FindObjectsSortMode.None))
                if (item.gameObject.scene == gameObject.scene) { player = item; break; }
        foreach (var rock in FindObjectsByType<PushableRock>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (rock.gameObject.scene == gameObject.scene)
                rocks.Add(new RockState { rock = rock, position = rock.transform.position, rotation = rock.transform.rotation });
        foreach (var rat in FindObjectsByType<RatController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (rat.gameObject.scene == gameObject.scene)
            {
                rat.manager = this;
                rats.Add(new RatState { rat = rat, position = rat.transform.position, facing = rat.facing, active = rat.gameObject.activeSelf });
            }
        foreach (var sprite in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (sprite.gameObject.scene == gameObject.scene && sprite.sprite != null &&
                sprite.sprite.name.StartsWith("TX Tileset Grass_"))
                ground.Add(sprite);
        initialized = true;
    }

    public bool IsEscapeCellFree(RatController rat, Vector2 position)
    {
        if (!initialized) CaptureInitialState();
        bool onGrass = false;
        foreach (var tile in ground)
        {
            if (tile == null || !tile.gameObject.activeInHierarchy) continue;
            Bounds bounds = tile.bounds;
            if (bounds.Contains(new Vector3(position.x, position.y, bounds.center.z))) { onGrass = true; break; }
        }
        if (!onGrass) return false;
        foreach (var state in rats)
            if (state.rat != null && state.rat != rat && state.rat.IsAlive && state.rat.IsBusy &&
                (state.rat.ReservedPosition - position).sqrMagnitude < cellSize * cellSize * 0.5f) return false;
        // 셀 경계 접촉을 장애물로 오인하지 않도록 검사 크기를 조금 줄인다.
        foreach (var hit in Physics2D.OverlapBoxAll(position, Vector2.one * cellSize * 0.8f, 0f))
        {
            if (hit.transform == rat.transform || hit.transform.IsChildOf(rat.transform)) continue;
            if (hit.GetComponentInParent<BoundaryGrass>() != null) return false;
            if (hit.GetComponentInParent<PushableRock>() != null) return false;
            var otherRat = hit.GetComponentInParent<RatController>();
            if (otherRat != null && otherRat.IsAlive) return false;
            for (var owner = hit.transform; owner != null; owner = owner.parent)
                if (owner.CompareTag("Block")) return false;
        }
        return true;
    }

    void LateUpdate()
    {
        if (!initialized || player == null || Time.unscaledTime < nextDetectionTime) return;
        foreach (var state in rats)
            if (state.rat != null && state.rat.IsAlive && state.rat.gameObject.activeInHierarchy &&
                state.rat.CanSeePlayer(player))
            { ResetPuzzle(); break; }
    }

    public void ResetPuzzle()
    {
        if (!initialized) CaptureInitialState();
        foreach (var state in rocks)
            if (state.rock != null) state.rock.ResetToPosition(state.position, state.rotation);
        foreach (var state in rats)
            if (state.rat != null) state.rat.Restore(state.position, state.facing, state.active);
        if (player != null)
        {
            Vector2 destination = playerRespawnPoint != null ? (Vector2)playerRespawnPoint.position : playerRespawnPosition;
            var interaction = player.GetComponent<PlayerInteraction>();
            if (interaction != null) interaction.ResetPushInteraction();
            player.ResetAfterTeleport(destination);
        }
        Physics2D.SyncTransforms();
        nextDetectionTime = Time.unscaledTime + detectionCooldown;
    }
}
