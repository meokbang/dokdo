using UnityEngine;
using TMPro;

public sealed class EndingCredits : MonoBehaviour
{
    public const string ScenePath = "Assets/Scenes/EndingCreditsScene.unity";
    const string TitleScenePath = "Assets/Scenes/StartScene.unity";
    [SerializeField] TMP_Text thankYouText;
    bool returning;

    void Start()
    {
        int collected = RelicInventoryController.GetOwnedIndices().Length;
        int total = RelicInventoryController.TotalCount;
        thankYouText.text += $"\n\n<color=#FFDD91>모은 수집품  {collected} / {total}개</color>";
    }

    void Update()
    {
        if (GameplayInput.ConfirmPressed || GameplayInput.MenuPressed)
            ReturnToTitle();
    }

    public void ReturnToTitle()
    {
        if (returning || MapTransitionManager.IsTravelInProgress) return;

        var session = GameSessionManager.Instance;
        if (session != null)
        {
            session.ReturnToTitle();
            return;
        }

        returning = SceneLoadingScreen.Load(TitleScenePath) != null;
    }
}
