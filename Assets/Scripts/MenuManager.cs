using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MenuManager : MonoBehaviour
{
    public int itemindex = 1;
    [SerializeField] Text itemNumber;
    [SerializeField] Text itemName;
    [SerializeField] Text itemDesc;
    private bottomUIappear bottomUI;
    [System.Serializable]
    public struct ItemData
    {
        public string title;
        public string description;
        public bool isOwned;

        public ItemData(string text1, string text2, bool toggle)
        {
            title = text1;
            description = text2;
            isOwned = toggle;
        }
    }
    public List<ItemData> myDataList = new List<ItemData>();
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
        bottomUI = GetComponent<bottomUIappear>();
        myDataList.Add(new ItemData("아이템1", "아이템1설명", false));
        myDataList.Add(new ItemData("아이템2", "아이템2설명", false));
        UpdateText();
    }

    // Update is called once per frame
    void Update()
    {
       if(Input.GetKeyDown(KeyCode.LeftArrow))
        {
            if(bottomUI.appeared == true)
            {
                itemindex -= 1;
                if (itemindex < 1) itemindex = 30;
                UpdateText();
            }
        }
        if(Input.GetKeyDown(KeyCode.RightArrow))
        {
            if(bottomUI.appeared == true)
            {
                itemindex += 1;
                if (itemindex > 30) itemindex = 1;
                UpdateText();
            }
        }
    }
    void UpdateText()
    {
        itemNumber.text = itemindex.ToString();
        int listIndex = itemindex - 1;
        if (listIndex >= 0 && listIndex < myDataList.Count)
        {
            itemName.text = myDataList[listIndex].title;
            itemDesc.text = myDataList[listIndex].description;
        }
        else
        {
            // 에러메세지
            itemName.text = "음";
            itemDesc.text = "설명이 없다";
        }
    }
}
