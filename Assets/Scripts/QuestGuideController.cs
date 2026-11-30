using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>현재 퀘스트 목표를 화면 안의 위치 또는 화면 가장자리에 안내합니다.</summary>
[DefaultExecutionOrder(500)]
public sealed class QuestGuideController : MonoBehaviour
{
    [Header("안내 대상 (남자, 여자, 여자아이 순서)")]
    [SerializeField] Transform[] villagers = new Transform[3];
    [SerializeField] Transform chief;
    [SerializeField] Transform storageDoor;
    [SerializeField] Transform disputeChief;
    [SerializeField] Transform disputeFisherman;
    [SerializeField] SeaLionEncounter seaLionEncounter;
    [Header("32×32 배지와 기존 화살표")]
    [SerializeField] Sprite cleanupBadge;
    [SerializeField] Sprite conversationBadge;
    [SerializeField] Sprite bookBadge;
    [SerializeField] Sprite arrowSprite;
    [SerializeField, Min(16)] float badgeDisplaySize = 64f;
    [SerializeField, Min(0)] float arrowGap = 4f;
    [Tooltip("원본 화살표가 아래 방향이면 90도")]
    [SerializeField] float arrowRotationOffset = 90f;
    [Header("목표에 가까워질 때 숨기기")]
    [SerializeField, Min(0)] float hiddenDistance = 1.25f;
    [SerializeField, Min(.1f)] float fullVisibilityDistance = 4f;
    [SerializeField] float worldHeightOffset = 1.1f;

    sealed class Marker
    {
        public RectTransform root, arrow;
        public Image badge;
        public CanvasGroup group;
    }
    readonly List<Marker> markers = new();
    Move player;
    DialogueSystem dialogue;
    Camera worldCamera;
    RectTransform canvasRect;
    GameObject canvasObject;
    TrashPickup[] cleanupTargets;

    public float RemainingGuideTime { get; private set; }

    float guideDuration;
    float timeAlpha;

    public void ShowGuideFor(float seconds)
    {
        guideDuration = Mathf.Max(0f, seconds);
        RemainingGuideTime = guideDuration;
        timeAlpha = 0f;
    }

    void Start()
    {
        player = FindFirstObjectByType<Move>();
        dialogue = DialogueSystem.FindFor(gameObject);
        worldCamera = Camera.main;
        cleanupTargets = FindObjectsByType<TrashPickup>(FindObjectsSortMode.None);
        if (dialogue != null) dialogue.DialogueCompleted += OnDialogueCompleted;
        canvasObject = new GameObject("QuestLocationGuides", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvasObject, gameObject.scene);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1366, 768);
        scaler.matchWidthOrHeight = .5f;
        canvasRect = (RectTransform)canvasObject.transform;
        for (int i = 0; i < 3; i++) markers.Add(CreateMarker(i));
    }

    Marker CreateMarker(int index)
    {
        var go = new GameObject("QuestBadge" + index, typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        var marker = new Marker { root = (RectTransform)go.transform, group = go.GetComponent<CanvasGroup>(), badge = go.GetComponent<Image>() };
        marker.root.SetParent(canvasRect, false);
        marker.root.sizeDelta = Vector2.one * badgeDisplaySize;
        marker.badge.raycastTarget = false;
        marker.badge.preserveAspect = true;
        marker.group.blocksRaycasts = false;
        marker.group.interactable = false;
        var arrow = new GameObject("DirectionArrow", typeof(RectTransform), typeof(Image));
        marker.arrow = (RectTransform)arrow.transform;
        marker.arrow.SetParent(marker.root, false);
        marker.arrow.sizeDelta = new Vector2(26, 20);
        var image = arrow.GetComponent<Image>();
        image.sprite = arrowSprite;
        image.raycastTarget = false;
        image.preserveAspect = true;
        go.SetActive(false);
        return marker;
    }

    void OnDialogueCompleted(GameObject target)
    {
        if (ChiefDialogue.Progress != ChiefDialogue.Stage.Accepted) return;
        for (int i = 0; i < villagers.Length; i++)
            if (villagers[i] != null && villagers[i].gameObject == target)
                QuestGuideState.MarkVillagerTalked(i);
    }

    void Update()
    {
        if (player == null || dialogue == null) return;
        // 종이 읽기, 다른 대화, 메뉴, 씬 전환이 끝난 뒤 안내합니다.
        if (TrashCollection.Count < TrashCollection.Maximum || QuestGuideState.CleanupNoticeCompleted ||
            ChiefDialogue.Progress < ChiefDialogue.Stage.GlovesGiven ||
            player.InputBlocked || PaperNote.IsBlocking || DialogueSystem.AnyDialogueOpen ||
            MapTransitionManager.IsTravelInProgress) return;
        dialogue.ShowConversation("", new[] { "쓰레기를 전부 치웠다", "이제 촌장님께 돌아가자" },
            QuestGuideState.CompleteCleanupNotice, speakerPlayer: player);
    }

    void LateUpdate()
    {
        foreach (var marker in markers) marker.root.gameObject.SetActive(false);
        if (player == null || canvasRect == null || RemainingGuideTime <= 0f ||
            player.InputBlocked || DialogueSystem.AnyDialogueOpen || ChiefDialogue.IsTransitioning ||
            MapTransitionManager.IsTravelInProgress) return;
        RemainingGuideTime = Mathf.Max(0f, RemainingGuideTime - Time.deltaTime);
    float fadeIn = Mathf.Min(0.25f, guideDuration * 0.5f);
    float fadeOut = Mathf.Min(0.4f, guideDuration * 0.5f);
    float elapsed = guideDuration - RemainingGuideTime;

    float appear = Mathf.SmoothStep(
        0f, 1f, elapsed / Mathf.Max(0.001f, fadeIn));

    float disappear = Mathf.SmoothStep(
        0f, 1f, RemainingGuideTime / Mathf.Max(0.001f, fadeOut));

    timeAlpha = Mathf.Min(appear, disappear);
        if (worldCamera == null) worldCamera = Camera.main;
        if (worldCamera == null) return;

        Transform seaLion = seaLionEncounter != null ? seaLionEncounter.GuideTarget : null;
        if (seaLion != null)
        {
            ShowMarker(0, seaLion.position, conversationBadge);
            return;
        }

        bool bookQuest = QuestRegistry.GetState(StorageBookState.QuestId) != QuestState.NotStarted;
        if (bookQuest && !VillageDiscussionEncounter.HasEnteredDiscussion && VillageDiscussionEncounter.VictoryStage == 0)
        {
            if (StorageBookState.CarriedBook >= 0)
            {
                if (disputeChief != null && disputeFisherman != null && disputeChief.gameObject.activeInHierarchy)
                    ShowMarker(0, (disputeChief.position + disputeFisherman.position) * .5f, bookBadge);
            }
            else if (storageDoor != null) ShowMarker(0, storageDoor.position, bookBadge);
            return;
        }
        if (ChiefDialogue.Progress == ChiefDialogue.Stage.Accepted)
        {
            int count = 0;
            for (int i = 0; i < villagers.Length && i < 3; i++)
                if ((QuestGuideState.TalkedVillagersMask & (1 << i)) == 0 && villagers[i] != null)
                    ShowMarker(count++, villagers[i].position, conversationBadge);
            if (QuestGuideState.TalkedVillagersMask == 7 && chief != null)
                ShowMarker(0, chief.position, cleanupBadge);
        }
        else if (ChiefDialogue.Progress == ChiefDialogue.Stage.Departed && chief != null)
            ShowMarker(0, chief.position, cleanupBadge);
        else if (ChiefDialogue.Progress == ChiefDialogue.Stage.GlovesGiven)
        {
            TrashPickup nearest = null;
            float distance = float.PositiveInfinity;
            foreach (var target in cleanupTargets)
            {
                if (target == null || !target.gameObject.activeInHierarchy || target.gameObject.scene != gameObject.scene) continue;
                float candidate = (target.transform.position - player.transform.position).sqrMagnitude;
                if (candidate < distance) { nearest = target; distance = candidate; }
            }
            if (nearest != null) ShowMarker(0, nearest.transform.position, cleanupBadge);
            else if (chief != null) ShowMarker(0, chief.position, conversationBadge);
        }
    }

    public static Vector2 ClampToEdge(Vector2 point, Rect safeRect)
    {
        if (safeRect.Contains(point)) return point;
        Vector2 direction = point - safeRect.center;
        float x = Mathf.Abs(direction.x) > .001f ? safeRect.width * .5f / Mathf.Abs(direction.x) : float.PositiveInfinity;
        float y = Mathf.Abs(direction.y) > .001f ? safeRect.height * .5f / Mathf.Abs(direction.y) : float.PositiveInfinity;
        return safeRect.center + direction * Mathf.Min(x, y);
    }

    void ShowMarker(int index, Vector3 worldPosition, Sprite sprite)
    {
        if (index >= markers.Count || sprite == null) return;
        var marker = markers[index];
        Vector3 screen = worldCamera.WorldToScreenPoint(worldPosition + Vector3.up * worldHeightOffset);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local);
        Rect viewport = worldCamera.pixelRect;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, viewport.min, null, out var min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, viewport.max, null, out var max);
        float margin = badgeDisplaySize * .5f + arrowGap + 28f;
        var safe = Rect.MinMaxRect(min.x + margin, min.y + margin, max.x - margin, max.y - margin);
        bool outside = screen.z <= 0 || !safe.Contains(local);
        if (screen.z <= 0) local = safe.center - (local - safe.center);
        Vector2 position = outside ? ClampToEdge(local, safe) : local;
        // 화면 밖에서는 배지→목표, 화면 안에서는 배지→실제 목표 지점을 가리킵니다.
        Vector2 direction;
        if (outside) direction = (local - position).normalized;
        else
        {
            Vector3 targetScreen = worldCamera.WorldToScreenPoint(worldPosition);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, targetScreen, null, out var target);
            direction = (target - position).normalized;
        }
        if (direction.sqrMagnitude < .01f) direction = Vector2.down;
        marker.root.anchoredPosition = position;
        marker.badge.sprite = sprite;
        marker.arrow.anchoredPosition = direction * (badgeDisplaySize * .5f + arrowGap + 13f);
        marker.arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + arrowRotationOffset);
        float distance = Vector2.Distance(player.transform.position, worldPosition);
        float distanceAlpha = Mathf.SmoothStep(
    0f, 1f,
    Mathf.InverseLerp(
        hiddenDistance,
        Mathf.Max(hiddenDistance + 0.1f, fullVisibilityDistance),
        distance));

marker.group.alpha = distanceAlpha * timeAlpha;
        marker.root.gameObject.SetActive(marker.group.alpha > .001f);
    }

    void OnDestroy()
    {
        if (dialogue != null) dialogue.DialogueCompleted -= OnDialogueCompleted;
        if (canvasObject != null) Destroy(canvasObject);
    }
}
