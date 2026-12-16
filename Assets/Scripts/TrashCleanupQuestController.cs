using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Rocky의 청소 퀘스트에 필요한 쓰레기 NPC를 실행 중에 생성하고 제거합니다.
/// 별도 프리팹/이미지 없이 코드로 간단한 쓰레기봉투 스프라이트를 만들어 사용합니다.
/// </summary>
public sealed class TrashCleanupQuestController : MonoBehaviour
{
    private const string QuestId = "rocky_cleanup";
    private const string TrashObjectName = "Trash";

    // 플레이어 시작 위치와 겹치지 않도록 Rocky 주변의 여러 방향에 배치하는 상대 좌표입니다.
    private static readonly Vector2[] SpawnOffsets =
    {
        new(-3.0f, 0.5f), new(-1.7f, -1.1f), new(1.8f, -0.8f), new(3.0f, 0.7f)
    };

    private readonly HashSet<GameObject> spawnedTrash = new();
    // 실행 중 생성한 미수집 쓰레기만 위치 안내에 공개합니다.
    public IEnumerable<GameObject> ActiveTrash => spawnedTrash;
    private DialogueSystem dialogueSystem;
    private Transform spawnRoot;
    private Sprite trashSprite;
    private bool wasActive;
    private bool spawnedForCurrentQuest;

    private void Awake()
    {
        dialogueSystem = FindFirstObjectByType<DialogueSystem>(FindObjectsInactive.Include);
        if (dialogueSystem != null) dialogueSystem.DialogueCompleted += HandleDialogueCompleted;
    }

    private void OnDestroy()
    {
        if (dialogueSystem != null) dialogueSystem.DialogueCompleted -= HandleDialogueCompleted;
    }

    private void Update()
    {
        // 스크립트 재컴파일 직후에도 대화 시스템 연결을 다시 확보합니다.
        if (dialogueSystem == null)
        {
            dialogueSystem = FindFirstObjectByType<DialogueSystem>(FindObjectsInactive.Include);
            if (dialogueSystem != null) dialogueSystem.DialogueCompleted += HandleDialogueCompleted;
        }

        bool isActive = QuestRegistry.GetState(QuestId) == QuestState.Active;
        if (isActive && !spawnedForCurrentQuest) SpawnTrash();
        if (!isActive && wasActive) ClearTrash();
        wasActive = isActive;
    }

    /// <summary>퀘스트를 수락한 순간에만, 아직 남은 수만큼 쓰레기 NPC를 생성합니다.</summary>
    private void SpawnTrash()
    {
        QuestDefinition quest = QuestRegistry.GetDefinition(QuestId);
        if (quest == null || quest.RequiredCleanupCount <= 0) return;

        spawnedForCurrentQuest = true;
        GameObject rocky = GameObject.Find("Rocky");
        Vector3 center = rocky != null ? rocky.transform.position : Vector3.zero;
        EnsureRoot();
        int remaining = QuestRegistry.GetRemainingCleanupCount(QuestId);
        for (int i = 0; i < remaining; i++)
        {
            Vector2 offset = SpawnOffsets[i % SpawnOffsets.Length];
            GameObject trash = new GameObject(TrashObjectName);
            trash.transform.SetParent(spawnRoot);
            trash.transform.position = center + (Vector3)offset;
            trash.tag = PlayerInteraction.InteractionTag;

            SpriteRenderer renderer = trash.AddComponent<SpriteRenderer>();
            renderer.sprite = GetTrashSprite();
            renderer.sortingOrder = 20;
            renderer.color = new Color(0.88f, 0.88f, 0.88f, 1f);

            BoxCollider2D collider = trash.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.8f, 0.8f);
            spawnedTrash.Add(trash);
        }
    }

    /// <summary>쓰레기 대사가 끝났을 때만 진행도를 올리고, 해당 NPC를 제거합니다.</summary>
    private void HandleDialogueCompleted(GameObject target)
    {
        if (target == null || !spawnedTrash.Contains(target)) return;
        // 진행도 증가는 DialogueDatabase의 Cleanup Quest Id가 담당합니다.
        // 이 컨트롤러는 대화가 끝난 쓰레기만 화면에서 제거합니다.
        spawnedTrash.Remove(target);
        Destroy(target);
    }

    private void ClearTrash()
    {
        foreach (GameObject trash in spawnedTrash)
            if (trash != null) Destroy(trash);
        spawnedTrash.Clear();
        spawnedForCurrentQuest = false;
    }

    private void EnsureRoot()
    {
        if (spawnRoot != null) return;
        GameObject root = new GameObject("RockyCleanupTrash");
        spawnRoot = root.transform;
    }

    /// <summary>작은 픽셀 봉투 형태의 런타임 스프라이트를 한 번만 생성합니다.</summary>
    private Sprite GetTrashSprite()
    {
        if (trashSprite != null) return trashSprite;
        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        Color clear = Color.clear;
        Color bag = new Color(0.16f, 0.22f, 0.22f, 1f);
        Color highlight = new Color(0.45f, 0.62f, 0.56f, 1f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, clear);
        for (int y = 2; y <= 12; y++)
            for (int x = 3; x <= 12; x++)
                texture.SetPixel(x, y, bag);
        for (int x = 6; x <= 9; x++) texture.SetPixel(x, 13, highlight);
        for (int y = 4; y <= 10; y++) texture.SetPixel(5, y, highlight);
        texture.Apply();
        trashSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return trashSprite;
    }
}
