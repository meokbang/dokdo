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
        public Vector2 projectedTarget;
        public bool outside;
    }
    readonly List<Marker> markers = new();
    Move player;
    DialogueSystem dialogue;
    Camera worldCamera;
    RectTransform canvasRect;
    GameObject canvasObject;
    TrashPickup[] cleanupTargets;
    readonly List<Transform> trackedTargets = new();
    string cachedQuestId;
    float nextTargetRefresh;
    Rect markerSafeRect;

    public float RemainingGuideTime { get; private set; }

    float guideDuration;
    float timeAlpha;

    /// <summary>위치 찾기 버튼과 퀵슬롯이 공유하는 5초 안내입니다.</summary>
    public void ShowLocationGuide()
    {
        // 직접 고른 퀘스트가 없으면 청소 단계의 쓰레기를 모두 안내합니다.
        if (string.IsNullOrEmpty(QuestGuideState.TrackedQuestId) &&
            ChiefDialogue.Progress >= ChiefDialogue.Stage.GlovesGiven &&
            QuestRegistry.GetState(ChiefDialogue.QuestId) == QuestState.Active)
            QuestGuideState.TrackQuest(ChiefDialogue.QuestId);
        ShowGuideFor(5f);
    }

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
            CompleteCleanupNotice, speakerPlayer: player);
    }

    void CompleteCleanupNotice()
    {
        // 마지막 대사까지 확인하고 대화창이 닫힌 다음에만 암전과 입구 귀환을 진행합니다.
        QuestGuideState.CompleteCleanupNotice();
        if (player != null) RatPuzzleManager.FindFor(player.gameObject)?.ReturnPlayerAfterCleanup();
    }

    void LateUpdate()
    {
        foreach (var marker in markers) marker.root.gameObject.SetActive(false);
        string trackedId = QuestGuideState.TrackedQuestId;
        if (!string.IsNullOrEmpty(trackedId) && QuestRegistry.GetState(trackedId) != QuestState.Active)
        {
            QuestGuideState.StopTracking();
            trackedId = null;
        }
        bool tracking = !string.IsNullOrEmpty(trackedId);
        if (player == null || canvasRect == null || RemainingGuideTime <= 0f ||
            player.InputBlocked || DialogueSystem.AnyDialogueOpen || ChiefDialogue.IsTransitioning ||
            MapTransitionManager.IsTravelInProgress) return;
        RemainingGuideTime = Mathf.Max(0f, RemainingGuideTime - Time.deltaTime);
        float fadeIn = Mathf.Min(0.25f, guideDuration * 0.5f);
        // 전체 표시 시간 안에서 마지막 1.5초 동안 부드럽게 사라집니다.
        float fadeOut = Mathf.Min(1.5f, guideDuration * 0.5f);
        float elapsed = guideDuration - RemainingGuideTime;
        float appear = Mathf.SmoothStep(0f, 1f, elapsed / Mathf.Max(0.001f, fadeIn));
        float disappear = Mathf.SmoothStep(0f, 1f, RemainingGuideTime / Mathf.Max(0.001f, fadeOut));
        timeAlpha = Mathf.Min(appear, disappear);
        if (worldCamera == null) worldCamera = Camera.main;
        if (worldCamera == null) return;
        if (tracking)
        {
            // 추적할 퀘스트 선택은 유지하고, 표시만 종료해 다음 퀵슬롯 사용 때 다시 안내합니다.
            ShowTrackedQuest(trackedId);
            return;
        }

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

    /// <summary>퀘스트에 지정한 대상 종류로 남은 목표 목록을 갱신합니다.</summary>
    void ShowTrackedQuest(string questId)
    {
        var quest = QuestRegistry.GetDefinition(questId);
        if (quest == null) return;
        if (cachedQuestId != questId || Time.unscaledTime >= nextTargetRefresh)
        {
            cachedQuestId = questId;
            nextTargetRefresh = Time.unscaledTime + .25f;
            trackedTargets.Clear();
            switch (quest.TrackingTarget)
            {
                case QuestTrackingTarget.FieldTrash:
                    // 가장 가까운 한 개가 아니라 현재 씬에 남은 쓰레기를 전부 안내합니다.
                    foreach (var trash in FindObjectsByType<TrashPickup>(FindObjectsSortMode.None))
                        if (trash.gameObject.scene == gameObject.scene && trash.gameObject.activeInHierarchy)
                            trackedTargets.Add(trash.transform);
                    break;
                case QuestTrackingTarget.RockyTrash:
                    foreach (var controller in FindObjectsByType<TrashCleanupQuestController>(FindObjectsSortMode.None))
                        if (controller.gameObject.scene == gameObject.scene)
                            foreach (var trash in controller.ActiveTrash)
                                if (trash != null && trash.activeInHierarchy) trackedTargets.Add(trash.transform);
                    if (trackedTargets.Count == 0)
                        foreach (var npc in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                            if (npc.gameObject.scene == gameObject.scene && npc.name == "Rocky")
                                trackedTargets.Add(npc);
                    break;
                case QuestTrackingTarget.Storage:
                    if (storageDoor != null) trackedTargets.Add(storageDoor);
                    break;
                case QuestTrackingTarget.SeaLion:
                    if (seaLionEncounter != null && seaLionEncounter.GuideTarget != null)
                        trackedTargets.Add(seaLionEncounter.GuideTarget);
                    break;
            }
        }
        Sprite badge = quest.TrackingTarget == QuestTrackingTarget.Storage ? bookBadge :
            quest.TrackingTarget == QuestTrackingTarget.SeaLion ? conversationBadge : cleanupBadge;
        int index = 0;
        foreach (var target in trackedTargets)
            if (target != null && target.gameObject.activeInHierarchy)
                ShowMarker(index++, target.position, badge != null ? badge : arrowSprite);
        SpreadTrackedMarkers();
    }

    /// <summary>동일한 화면 가장자리의 표시는 순서대로 정렬해 서로 겹치지 않게 합니다.</summary>
    void SpreadTrackedMarkers()
    {
        for (int side = 0; side < 4; side++)
        {
            var edge = new List<Marker>();
            foreach (var marker in markers)
            {
                if (!marker.outside || !marker.root.gameObject.activeSelf) continue;
                Vector2 p = marker.root.anchoredPosition;
                int markerSide = Mathf.Abs(p.x - markerSafeRect.xMin) < .1f ? 0 :
                    Mathf.Abs(p.x - markerSafeRect.xMax) < .1f ? 1 :
                    Mathf.Abs(p.y - markerSafeRect.yMin) < .1f ? 2 : 3;
                if (markerSide == side) edge.Add(marker);
            }
            if (edge.Count < 2) continue;
            bool vertical = side < 2;
            edge.Sort((a, b) => (vertical ? a.root.anchoredPosition.y : a.root.anchoredPosition.x)
                .CompareTo(vertical ? b.root.anchoredPosition.y : b.root.anchoredPosition.x));
            float min = vertical ? markerSafeRect.yMin : markerSafeRect.xMin;
            float max = vertical ? markerSafeRect.yMax : markerSafeRect.xMax;
            float gap = Mathf.Min(badgeDisplaySize + 4f, (max - min) / (edge.Count - 1));
            float center = 0f;
            foreach (var marker in edge) center += vertical ? marker.root.anchoredPosition.y : marker.root.anchoredPosition.x;
            float start = Mathf.Clamp(center / edge.Count - gap * (edge.Count - 1) * .5f,
                min, Mathf.Max(min, max - gap * (edge.Count - 1)));
            for (int i = 0; i < edge.Count; i++)
            {
                var marker = edge[i];
                Vector2 position = marker.root.anchoredPosition;
                if (vertical) position.y = start + gap * i;
                else position.x = start + gap * i;
                marker.root.anchoredPosition = position;
                Vector2 direction = (marker.projectedTarget - position).normalized;
                marker.arrow.anchoredPosition = direction * (badgeDisplaySize * .5f + arrowGap + 13f);
                marker.arrow.localRotation = Quaternion.Euler(0, 0,
                    Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + arrowRotationOffset);
            }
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
        if (sprite == null) return;
        // 목표 수만큼 표시를 늘려 재사용하므로 쓰레기가 3개를 넘어도 동시에 안내합니다.
        while (index >= markers.Count) markers.Add(CreateMarker(markers.Count));
        var marker = markers[index];
        Vector3 screen = worldCamera.WorldToScreenPoint(worldPosition + Vector3.up * worldHeightOffset);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local);
        Rect viewport = worldCamera.pixelRect;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, viewport.min, null, out var min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, viewport.max, null, out var max);
        float margin = badgeDisplaySize * .5f + arrowGap + 28f;
        var safe = Rect.MinMaxRect(min.x + margin, min.y + margin, max.x - margin, max.y - margin);
        markerSafeRect = safe;
        bool outside = screen.z <= 0 || !safe.Contains(local);
        marker.outside = outside;
        if (screen.z <= 0) local = safe.center - (local - safe.center);
        marker.projectedTarget = local;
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

        // 직접 추적한 대상은 가까이 있어도 숨기지 않고 남은 목표를 모두 표시합니다.
        marker.group.alpha = (string.IsNullOrEmpty(QuestGuideState.TrackedQuestId) ? distanceAlpha : 1f) * timeAlpha;
        marker.root.gameObject.SetActive(marker.group.alpha > .001f);
    }

    void OnDestroy()
    {
        if (dialogue != null) dialogue.DialogueCompleted -= OnDialogueCompleted;
        if (canvasObject != null) Destroy(canvasObject);
    }
}
