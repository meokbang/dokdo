using UnityEngine;

[DefaultExecutionOrder(-500)]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] Transform player;
    [SerializeField] Move experimentalPlayer;
    [SerializeField, Min(0f)] float followSpeed = 5f;
    [Header("V를 누르고 있을 때 바라보는 방향 미리 보기")]
    [SerializeField, Min(0f)] float lookAheadDistance = 10f;
    Move movement;

    void Awake()
    {
        if (player == null || experimentalPlayer == null || !experimentalPlayer.enabled || !experimentalPlayer.gameObject.activeInHierarchy ||
            experimentalPlayer.transform == player) return;

        Transform original = player;
        var replacement = experimentalPlayer;
        original.gameObject.SetActive(false);
        // Save and menu code look up the active character by its scene name.
        replacement.gameObject.name = original.gameObject.name;

        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            foreach (var puzzle in root.GetComponentsInChildren<RatPuzzleManager>(true))
                if (puzzle.player != null && puzzle.player.transform == original) puzzle.player = replacement;
            foreach (var encounter in root.GetComponentsInChildren<SeaLionEncounter>(true))
                encounter.ReplacePlayer(original, replacement);
            foreach (var ambience in root.GetComponentsInChildren<IslandAmbience>(true))
                ambience.ReplacePlayer(original, replacement.transform);
        }
        SetTarget(replacement.transform);
    }

    public void SetTarget(Transform target, bool snap = true)
    {
        player = target;
        movement = null;
        if (snap && player != null)
            transform.position = new Vector3(player.position.x, player.position.y, transform.position.z);
    }

    Vector3 GetTargetPosition()
    {
        Vector3 target = new Vector3(player.position.x, player.position.y, transform.position.z);
        if (movement == null || movement.transform != player)
            movement = player.GetComponent<Move>();
        if (GameSessionManager.Instance?.IsLoading != true &&
            GameplayInput.CameraPeekHeld && !PaperNote.IsBlocking && !NotebookController.IsBlocking && !DialogueSystem.AnyDialogueOpen && !DialogueHistoryView.IsBlocking && movement != null)
            target += (Vector3)(movement.FacingDirection * lookAheadDistance);
        return target;
    }

    void LateUpdate()
    {
        if (player == null) return;
        float lerpAmount = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, GetTargetPosition(), lerpAmount);
    }
}