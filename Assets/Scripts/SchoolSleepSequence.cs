using System.Collections;
using TMPro;
using UnityEngine;

// 학교 시작 연출에서만 사용하는 학생 퇴장과 수면 표시입니다.
public sealed class SchoolSleepSequence : MonoBehaviour
{
    [SerializeField] SpriteRenderer protagonist;
    [SerializeField] SpriteRenderer[] studentSeats;
    [SerializeField] GameObject teacher;
    [SerializeField] Sprite emptySeat;
    [SerializeField] Sprite sleepingStudent;
    [SerializeField, Range(0f, .8f)] float nightDarkness = .35f;
    [SerializeField, Min(0f)] float sleepViewSeconds = 5f;
    [SerializeField, Min(.1f)] float symbolLifetime = 1.8f;
    [SerializeField] Vector2 symbolTravel = new Vector2(.25f, .7f);
    [SerializeField] TMP_FontAsset symbolFont;

    public float NightDarkness => nightDarkness;
    public bool IsPrepared { get; private set; }

    public bool PrepareSleepingClassroom()
    {
        if (protagonist == null || sleepingStudent == null || emptySeat == null)
        {
            Debug.LogError("학교 수면 연출의 주인공과 스프라이트 연결을 확인하세요.", this);
            return false;
        }
        if (IsPrepared) return true;
        foreach (var seat in studentSeats)
            if (seat != null && seat != protagonist) ReplaceAtFeet(seat, emptySeat);
        if (teacher != null) teacher.SetActive(false);
        ReplaceAtFeet(protagonist, sleepingStudent);
        IsPrepared = true;
        return true;
    }

    static void ReplaceAtFeet(SpriteRenderer renderer, Sprite replacement)
    {
        float bottom = renderer.bounds.min.y;
        renderer.sprite = replacement;
        // 책상 다리의 바닥 위치를 맞춰 교체하면서 책상이 떠 보이지 않게 합니다.
        renderer.transform.position += Vector3.up * (bottom - renderer.bounds.min.y);
    }

    public IEnumerator ShowSleeping(IEnumerator fadeOut = null)
    {
        if (!IsPrepared) yield break;
        var symbols = new TextMeshPro[3];
        var origin = new Vector3(protagonist.bounds.center.x + .12f,
            protagonist.bounds.max.y + .03f, protagonist.transform.position.z);
        try
        {
            for (int i = 0; i < symbols.Length; i++)
            {
                var go = new GameObject("SleepZ_" + (i + 1));
                go.transform.SetParent(transform, false);
                var text = go.AddComponent<TextMeshPro>();
                if (symbolFont != null) text.font = symbolFont;
                text.text = "Z";
                text.fontSize = 3.5f;
                text.alignment = TextAlignmentOptions.Center;
                text.rectTransform.sizeDelta = new Vector2(.4f, .4f);
                text.color = Color.clear;
                var renderer = text.GetComponent<MeshRenderer>();
                renderer.sortingLayerID = protagonist.sortingLayerID;
                renderer.sortingOrder = protagonist.sortingOrder + 10;
                symbols[i] = text;
            }
            bool skipWaiting = false;
            int startedFrame = Time.frameCount;
            for (float elapsed = 0f; ; elapsed += Time.unscaledDeltaTime)
            {
                // 설정에서 바꾼 상호작용 키로 수면 대기를 넘기되 암전은 정상 진행합니다.
                // 직전 대화를 넘긴 같은 프레임의 입력은 사용하지 않습니다.
                if (Time.frameCount > startedFrame && GameplayInput.InteractPressed)
                    skipWaiting = true;
                // 잠든 모습을 보여준 뒤에도 마지막 암전이 끝날 때까지 Z를 갱신합니다.
                bool holding = !skipWaiting && elapsed < sleepViewSeconds;
                if (!holding && (fadeOut == null || !fadeOut.MoveNext())) break;
                for (int i = 0; i < symbols.Length; i++)
                {
                    float age = elapsed - i * symbolLifetime / symbols.Length;
                    float progress = age < 0 ? 0 : (age % symbolLifetime) / symbolLifetime;
                    var symbol = symbols[i];
                    symbol.transform.position = origin + (Vector3)symbolTravel * progress;
                    symbol.transform.localScale = Vector3.one * Mathf.Lerp(.65f, 1f, progress);
                    symbol.color = new Color(1f, 1f, 1f, age < 0 ? 0 : 1f - progress);
                }
                yield return holding ? null : fadeOut.Current;
            }
        }
        finally
        {
            (fadeOut as System.IDisposable)?.Dispose();
            foreach (var symbol in symbols)
                if (symbol != null) Destroy(symbol.gameObject);
        }
    }
}