using UnityEngine;

public enum ClimbingTileType { Start, Fragile, Reinforced, Solid, Durable }

[RequireComponent(typeof(SpriteRenderer))]
public sealed class ClimbingTile : MonoBehaviour
{
    [SerializeField] Vector2Int cell;
    [SerializeField] ClimbingTileType initialType;
    [SerializeField] ClimbingTileType replacementType;
    [SerializeField] Color initialColor = Color.gray;
    [SerializeField] Color replacementColor = Color.gray;
    [SerializeField] SpriteRenderer replacementPreview;
    [SerializeField] int remainingDurability;

    SpriteRenderer tileRenderer;
    ClimbingTileType currentType;

    public Vector2Int Cell => cell;
    public int RemainingDurability => remainingDurability;
    public ClimbingTileType CurrentType => currentType;
    public bool IsStart => initialType == ClimbingTileType.Start;

    public void ResetTile()
    {
        if (tileRenderer == null) tileRenderer = GetComponent<SpriteRenderer>();
        currentType = initialType;
        remainingDurability = Durability(currentType);
        UpdateColor(initialColor);
        if (replacementPreview != null) replacementPreview.enabled = true;
    }

    public bool TakeImpact()
    {
        if (remainingDurability < 0) return false;
        remainingDurability--;
        if (remainingDurability > 0)
        {
            UpdateColor(tileRenderer.color);
            return false;
        }

        currentType = replacementType;
        remainingDurability = Durability(currentType);
        UpdateColor(replacementColor);
        if (replacementPreview != null) replacementPreview.enabled = false;
        return true;
    }

    void UpdateColor(Color infiniteColor)
    {
        tileRenderer.color = remainingDurability switch
        {
            3 => new Color(1f, .927f, 0f),
            2 => new Color(1f, .541f, 0f),
            1 => Color.red,
            _ => infiniteColor
        };
    }

    static int Durability(ClimbingTileType type)
    {
        switch (type)
        {
            case ClimbingTileType.Fragile: return 1;
            case ClimbingTileType.Reinforced: return 2;
            case ClimbingTileType.Durable: return 3;
            default: return -1;
        }
    }
}
