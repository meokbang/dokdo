using UnityEngine;

public class StartMenuController : MonoBehaviour
{
    [SerializeField] private GameObject titlePanel;
    [SerializeField] private GameObject gameSelectPanel;

    private void Start()
    {
        ShowTitle();
    }

    public void ShowTitle()
    {
        titlePanel.SetActive(true);
        gameSelectPanel.SetActive(false);
    }

    public void ShowGameSelect()
    {
        titlePanel.SetActive(false);
        gameSelectPanel.SetActive(true);
    }
}