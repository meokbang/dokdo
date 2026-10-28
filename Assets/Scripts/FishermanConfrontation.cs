using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>삼국사기 회수 후 어부를 등장시키고 말싸움에서 토론 씬으로 연결합니다.</summary>
public sealed class FishermanConfrontation : MonoBehaviour
{
    public const string DiscussionScenePath = "Assets/Scenes/DiscussionScene.unity";
    public bool IsAvailable => StorageBookState.CarriedBook == 0 &&
        QuestRegistry.GetState(StorageBookState.QuestId) == QuestState.Completed;
    private GameObject fisherman;
    private DialogueDatabase database;
    private DialogueSystem dialogue;
    private Move reader;
    private bool loading;

    private void Awake()
    {
        database = Resources.Load<DialogueDatabase>("FishermanDialogueDatabase");
    }

    private void Update()
    {
        if (loading) return;
        if (IsAvailable && fisherman == null) SpawnFisherman();
        if (fisherman != null && fisherman.activeSelf != IsAvailable)
            fisherman.SetActive(IsAvailable);
    }

    private void SpawnFisherman()
    {
        var prefab = Resources.Load<GameObject>("BadFisherman");
        if (prefab == null)
        {
            Debug.LogError("Resources/BadFisherman 프리팹이 없습니다.", this);
            enabled = false;
            return;
        }
        fisherman = Instantiate(prefab, transform);
        fisherman.name = "BadFisherman";
        fisherman.transform.localPosition = new Vector3(1.1f, 0f, 0f);
        fisherman.GetComponent<BadFishermanInteraction>().Owner = this;
    }

    public bool TryTalk(Move player)
    {
        if (!IsAvailable || loading || player == null || database == null) return false;
        var next = DialogueSystem.FindFor(gameObject);
        if (next == null || next.IsOpen) return false;
        if (dialogue != next)
        {
            if (dialogue != null) dialogue.DialogueCompleted -= OnDialogueCompleted;
            dialogue = next;
            dialogue.DialogueCompleted += OnDialogueCompleted;
        }
        reader = player;
        // 상호작용 대상은 항상 촌장으로 통일해 어느 NPC에서 시작해도 같은 종료 처리를 합니다.
        return dialogue.TryStart(gameObject, player, database, "fisher_argument_start");
    }

    private void OnDialogueCompleted(GameObject target)
    {
        if (target != gameObject || loading || dialogue.LastCompletedDialogueId != "fisher_argument_to_discussion") return;
        if (!Application.CanStreamedLevelBeLoaded(DiscussionScenePath))
        {
            Debug.LogError("DiscussionScene을 Build Profiles의 씬 목록에 등록하세요.", this);
            return;
        }
        loading = true;
        StartCoroutine(EnterDiscussion());
    }

    private IEnumerator EnterDiscussion()
    {
        reader?.SetInputBlocked(true);
        // 마지막 확인 입력이 토론의 첫 대사를 곧바로 넘기지 않도록 키를 뗄 때까지 기다립니다.
        while (GameplayInput.ConfirmHeld) yield return null;
        yield return null;
        var operation = SceneManager.LoadSceneAsync(DiscussionScenePath, LoadSceneMode.Single);
        if (operation == null)
        {
            reader?.SetInputBlocked(false);
            loading = false;
        }
    }

    private void OnDestroy()
    {
        if (dialogue != null) dialogue.DialogueCompleted -= OnDialogueCompleted;
    }
}
