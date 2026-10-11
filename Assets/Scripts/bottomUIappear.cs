using UnityEngine;

public class bottomUIappear : MonoBehaviour
{
    public bool appeared = false;
    private RectTransform rectTransform;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        rectTransform.anchoredPosition += new Vector2(0f, -1000f);
    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            uimove();
        }
    }

    public void uimove() {
        if (appeared == false) {
            appeared = true;
            rectTransform.anchoredPosition += new Vector2(0f, 1000f); 
        }
        else {
            appeared = false;
            rectTransform.anchoredPosition += new Vector2(0f, -1000f); 
        }
    }
}
