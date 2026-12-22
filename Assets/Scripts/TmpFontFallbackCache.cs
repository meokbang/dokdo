using TMPro;
using UnityEngine;

/// <summary>아틀라스를 비운 뒤에도 남을 수 있는 다른 폰트의 폴백 글리프 참조를 갱신합니다.</summary>
public static class TmpFontFallbackCache
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Rebuild()
    {
        // 도메인 재로드를 생략하는 Play 모드에서도 이전 실행의 글리프를 재사용하지 않습니다.
        // 아틀라스나 글자 데이터를 지우지 않고 각 폰트의 현재 데이터로 조회표만 다시 만듭니다.
        foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            if (font != null && font.material != null)
                font.ReadFontAssetDefinition();
    }
}
