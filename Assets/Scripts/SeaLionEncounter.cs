using System.Collections;
using UnityEngine;

public sealed class SeaLionEncounter : MonoBehaviour
{
    public const string QuestId = "find_sea_lion";

    [SerializeField] Move player;
    [SerializeField] SpriteRenderer seaLion;
    [SerializeField] Sprite movingFrame;
    [SerializeField] SpriteRenderer alert;
    [SerializeField, Min(.1f)] float approachDistance = 2.2f;
    [SerializeField] Vector2 shoreOffset = new Vector2(-3.9f, -.55f);
    [SerializeField] Vector2 diveOffset = new Vector2(-5.55f, -.8f);
    [SerializeField] Vector2 swimOffset = new Vector2(-6.25f, -1.05f);

    Vector3 restingPosition;
    Vector3 restingScale;
    Vector3 alertScale;
    Vector3 alertPosition;
    Sprite restingFrame;
    Color restingColor;
    public static bool IsEscaping { get; private set; }

    public Transform GuideTarget => seaLion != null && !IsEscaping &&
        QuestRegistry.GetState(QuestId) == QuestState.Active ? seaLion.transform : null;

    void Awake()
    {
        if (seaLion == null || alert == null || player == null)
        {
            enabled = false;
            return;
        }

        restingPosition = seaLion.transform.position;
        restingScale = seaLion.transform.localScale;
        restingFrame = seaLion.sprite;
        restingColor = seaLion.color;
        alertScale = alert.transform.localScale;
        alertPosition = alert.transform.localPosition;
        alert.gameObject.SetActive(false);
        seaLion.gameObject.SetActive(false);
    }

    void Update()
    {
        if (IsEscaping) return;

        bool active = QuestRegistry.GetState(QuestId) == QuestState.Active;
        if (seaLion.gameObject.activeSelf != active)
            seaLion.gameObject.SetActive(active);

        if (!active || player.InputBlocked || DialogueSystem.AnyDialogueOpen ||
            VillageDiscussionEncounter.IsAftermathRunning || MapTransitionManager.IsTravelInProgress ||
            GameSessionManager.Instance?.IsLoading == true)
            return;

        if (((Vector2)(player.transform.position - restingPosition)).sqrMagnitude <= approachDistance * approachDistance)
            StartCoroutine(Escape());
    }

    IEnumerator Escape()
    {
        IsEscaping = true;
        player.SetInputBlocked(true);
        alert.gameObject.SetActive(true);
        try
        {
            const float alertDuration = .42f;
            for (float elapsed = 0; elapsed < alertDuration; elapsed += Time.deltaTime)
            {
                float t = elapsed / alertDuration;
                float pop = Mathf.Lerp(.5f, 1f, Mathf.Clamp01(t * 6f)) + .2f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 2f));
                alert.transform.localScale = alertScale * pop;
                alert.transform.localPosition = alertPosition + Vector3.up * (.22f * Mathf.Sin(Mathf.PI * t));
                yield return null;
            }
            alert.gameObject.SetActive(false);

            var ending = GetComponent<SealEndingCutscene>();
            if (ending == null) ending = gameObject.AddComponent<SealEndingCutscene>();
            if (ending.CanPlay)
                yield return ending.Play(player, seaLion,
                    restingPosition + (Vector3)shoreOffset, restingPosition + (Vector3)diveOffset);
            else
                yield return PlayOriginalEscape();
            QuestRegistry.CompleteQuest(QuestId);
        }
        finally
        {
            ReleasePlayer();
        }

        if (player == null || !MapTransitionManager.Instance.TransitionToScene(player, EndingCredits.ScenePath,
            () => GetComponent<SealEndingCutscene>()?.ClearTransitionOverlay()))
            GetComponent<SealEndingCutscene>()?.ClearTransitionOverlay();
    }

    IEnumerator PlayOriginalEscape()
    {
        var shore = restingPosition + (Vector3)shoreOffset;
        var dive = restingPosition + (Vector3)diveOffset;
        var swim = restingPosition + (Vector3)swimOffset;
        seaLion.flipX = shore.x > restingPosition.x;

        const float runDuration = .78f;
        for (float elapsed = 0; elapsed < runDuration; elapsed += Time.deltaTime)
        {
            float t = elapsed / runDuration;
            float stride = Mathf.Sin(t * 3f * Mathf.PI);
            seaLion.transform.position = Vector3.Lerp(restingPosition, shore, t * t * (2f - t)) +
                Vector3.up * (Mathf.Abs(stride) * .16f);
            seaLion.sprite = movingFrame != null && stride > 0f ? movingFrame : restingFrame;
            yield return null;
        }

        seaLion.sprite = movingFrame != null ? movingFrame : restingFrame;
        const float diveDuration = .28f;
        for (float elapsed = 0; elapsed < diveDuration; elapsed += Time.deltaTime)
        {
            float t = elapsed / diveDuration;
            seaLion.transform.position = Vector3.Lerp(shore, dive, t) +
                Vector3.up * (.42f * Mathf.Sin(Mathf.PI * t));
            yield return null;
        }

        yield return Submerge(dive, swim);
        seaLion.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(.3f);
    }

    IEnumerator Submerge(Vector3 entry, Vector3 exit)
    {
        const int dropletCount = 7;
        var droplets = new SpriteRenderer[dropletCount];
        var pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 16f);
        try
        {
            for (int i = 0; i < droplets.Length; i++)
            {
                var droplet = new GameObject("강치 물보라");
                droplet.transform.SetParent(transform);
                droplets[i] = droplet.AddComponent<SpriteRenderer>();
                droplets[i].sprite = pixel;
                droplets[i].sortingLayerID = seaLion.sortingLayerID;
                droplets[i].sortingOrder = seaLion.sortingOrder + 1;
            }

            const float duration = .48f;
            for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
            {
                float t = elapsed / duration;
                seaLion.transform.position = Vector3.Lerp(entry, exit, t);
                seaLion.transform.localScale = restingScale * Mathf.Lerp(1f, .65f, t);
                Color color = restingColor;
                color.a *= 1f - Mathf.SmoothStep(0f, 1f, t);
                seaLion.color = color;

                for (int i = 0; i < droplets.Length; i++)
                {
                    float spread = (i - 3) / 3f;
                    float rise = .28f + .24f * (1f - Mathf.Abs(spread));
                    droplets[i].transform.position = entry + new Vector3(spread * (.12f + .58f * t), .18f + rise * Mathf.Sin(Mathf.PI * t), 0f);
                    droplets[i].transform.localScale = Vector3.one * ((i % 2 == 0 ? 1.6f : 1f) * (1f - .55f * t));
                    droplets[i].color = new Color(.78f, .94f, 1f, 1f - t);
                }
                yield return null;
            }
        }
        finally
        {
            foreach (var droplet in droplets)
                if (droplet != null) Destroy(droplet.gameObject);
            Destroy(pixel);
        }
    }

    void ReleasePlayer()
    {
        if (!IsEscaping) return;

        IsEscaping = false;
        if (alert != null) alert.gameObject.SetActive(false);
        if (seaLion != null)
        {
            seaLion.gameObject.SetActive(false);
            seaLion.transform.position = restingPosition;
            seaLion.transform.localScale = restingScale;
            seaLion.sprite = restingFrame;
            seaLion.color = restingColor;
        }
        if (player != null) player.SetInputBlocked(false);
    }

    void OnDisable() => ReleasePlayer();
}
