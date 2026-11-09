using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class EndingCredits : MonoBehaviour
{
    public const string ScenePath = "Assets/Scenes/EndingCreditsScene.unity";
    const string TitleScenePath = "Assets/Scenes/StartScene.unity";
    bool returning;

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

        returning = SceneManager.LoadSceneAsync(TitleScenePath) != null;
    }
}
