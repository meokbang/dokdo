using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ChiefDialogue : MonoBehaviour
{
    public enum Stage { FirstMeeting, Declined, Accepted, Departed, GlovesGiven, CleanupCompleted }
    public const string QuestId = "chief_cleanup";
    public static Stage Progress { get; private set; }
    public static bool IsTransitioning { get; private set; }
    public static bool VillageArrivalNarrationShown { get; private set; }
    Move arrivalPlayer;
    [SerializeField] DialogueDatabase dialogueDatabase;
    [SerializeField] Vector2 departurePosition = new Vector2(-1, 3);
    [Min(.01f)] [SerializeField] float fadeDuration = .6f;
    Vector3 initialPosition;
    DialogueSystem dialogue;
    UnityEngine.UI.Image overlay;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { Progress = Stage.FirstMeeting; IsTransitioning = false; VillageArrivalNarrationShown = false; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneLoaded += SceneLoaded;
        Install(SceneManager.GetActiveScene());
    }
    static void SceneLoaded(Scene scene, LoadSceneMode mode) => Install(scene);
    static void Install(Scene scene)
    {
        if (scene.path != "Assets/Scenes/MainGameScene.unity") return;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var sprite in root.GetComponentsInChildren<SpriteRenderer>(true))
                if (sprite.name == "촌장_왼쪽_0" && sprite.GetComponent<ChiefDialogue>() == null)
                    sprite.gameObject.AddComponent<ChiefDialogue>();
    }
    void Awake()
    {
        initialPosition = transform.position;
        if (dialogueDatabase == null) dialogueDatabase = Resources.Load<DialogueDatabase>("ChiefDialogueDatabase");
        ApplyPosition();
    }
    public static void RestoreVillageArrivalNarration(bool shown) => VillageArrivalNarrationShown = shown;

    void Update()
    {
        if (Progress != Stage.CleanupCompleted || IsTransitioning || VillageArrivalNarrationShown) return;
        if (arrivalPlayer == null)
            foreach (var candidate in Object.FindObjectsByType<Move>(FindObjectsSortMode.None))
                if (candidate.gameObject.scene == gameObject.scene) { arrivalPlayer = candidate; break; }
        if (arrivalPlayer == null || arrivalPlayer.transform.position.y <= 24f || arrivalPlayer.InputBlocked) return;
        var next = DialogueSystem.FindFor(gameObject);
        if (next == null || next.IsOpen) return;
        next.ShowConversation("", new[] { "마을쪽이 시끄럽다" }, () => VillageArrivalNarrationShown = true);
    }
    public bool TryTalk(Move player)
    {
        if (IsTransitioning || Progress == Stage.CleanupCompleted || player == null || dialogueDatabase == null) return false;
        var next = DialogueSystem.FindFor(gameObject);
        if (next == null || next.IsOpen) return false;
        if (dialogue != next)
        {
            if (dialogue != null) dialogue.DialogueCompleted -= Finished;
            dialogue = next;
            dialogue.DialogueCompleted += Finished;
        }
        string id = Progress == Stage.FirstMeeting ? "chief_first" :
            Progress == Stage.Declined ? "chief_reconsider" :
            Progress == Stage.Accepted ? "chief_ready" :
            Progress == Stage.Departed ? "chief_give_gloves" :
            QuestRegistry.GetState(QuestId) == QuestState.Active && QuestRegistry.GetRemainingCleanupCount(QuestId) == 0
                ? "chief_cleanup_found_paper" : "chief_encourage";
        return dialogue.TryStart(gameObject, player, dialogueDatabase, id);
    }
    void Finished(GameObject target)
    {
        if (target != gameObject) return;
        switch (dialogue.LastCompletedDialogueId)
        {
            case "chief_reject": Progress = Stage.Declined; break;
            case "chief_accept": Progress = Stage.Accepted; break;
            case "chief_depart": StartCoroutine(Depart()); break;
            case "chief_after_gloves": Progress = Stage.GlovesGiven; break;
            case "chief_cleanup_complete":
                if (QuestRegistry.GetState(QuestId) == QuestState.Completed)
                    StartCoroutine(Depart(Stage.CleanupCompleted));
                break;
        }
    }
    public static void RestoreProgress(int stage)
    {
        Progress = (Stage)Mathf.Clamp(stage, 0, (int)Stage.CleanupCompleted);
        QuestRegistry.ResetQuest(QuestId);
        if (Progress >= Stage.Accepted) QuestRegistry.StartQuest(QuestId);
        if (Progress == Stage.CleanupCompleted) QuestRegistry.CompleteQuest(QuestId);
        foreach (var chief in Object.FindObjectsByType<ChiefDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None)) chief.ApplyPosition();
    }
    void ApplyPosition()
    {
        var position = initialPosition;
        if (Progress >= Stage.Departed && Progress != Stage.CleanupCompleted) { position.x = departurePosition.x; position.y = departurePosition.y; }
        transform.position = position;
        Physics2D.SyncTransforms();
    }
    IEnumerator Depart(Stage destination = Stage.Departed)
    {
        IsTransitioning = true;
        var go = new GameObject("ChiefDepartureFade", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        go.GetComponent<Canvas>().sortingOrder = 32000;
        var screen = new GameObject("Black", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        screen.transform.SetParent(go.transform, false);
        overlay = screen.GetComponent<UnityEngine.UI.Image>();
        overlay.rectTransform.anchorMin = Vector2.zero; overlay.rectTransform.anchorMax = Vector2.one; overlay.rectTransform.sizeDelta = Vector2.zero;
        PlayTimeManager.Instance?.SetPaused("ChiefDeparture", true);
        try
        {
            yield return Fade(0, 1);
            Progress = destination;
            ApplyPosition();
            yield return null;
            yield return Fade(1, 0);
        }
        finally
        {
            IsTransitioning = false;
            PlayTimeManager.Instance?.SetPaused("ChiefDeparture", false);
            if (go != null) Destroy(go);
        }
    }
    IEnumerator Fade(float from, float to)
    {
        for (float elapsed = 0; elapsed < fadeDuration; elapsed += Time.unscaledDeltaTime)
        { overlay.color = new Color(0,0,0,Mathf.Lerp(from,to,elapsed/fadeDuration)); yield return null; }
        overlay.color = new Color(0,0,0,to);
    }
    void OnDestroy() { if (dialogue != null) dialogue.DialogueCompleted -= Finished; }
}
