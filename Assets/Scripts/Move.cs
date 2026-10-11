using UnityEngine;
using UnityEngine.UI;

public class Move : MonoBehaviour
{
    [SerializeField] Image Inventory;
    private bottomUIappear bottomUI;
    Rigidbody2D rb;
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        bottomUI = Inventory.GetComponent<bottomUIappear>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void FixedUpdate()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");
        if (bottomUI.appeared == false)
        {
            rb.linearVelocity = new Vector2(x, y).normalized * 5f; 
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
        
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if(collision.CompareTag("Coin"))
        Debug.Log("collected");
    }
}
