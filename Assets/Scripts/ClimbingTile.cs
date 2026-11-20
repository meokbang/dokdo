using UnityEngine;

public enum ClimbingTileType { Start, Fragile, Reinforced, Solid }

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
        tileRenderer.color = initialColor;
        if (replacementPreview != null) replacementPreview.enabled = true;
    }

    public bool TakeImpact()
    {
        if (remainingDurability < 0) return false;
        remainingDurability--;
        if (remainingDurability > 0) return false;

        currentType = replacementType;
        remainingDurability = Durability(currentType);
        tileRenderer.color = replacementColor;
        if (replacementPreview != null) replacementPreview.enabled = false;
        return true;
    }

    static int Durability(ClimbingTileType type)
    {
        switch (type)
        {
            case ClimbingTileType.Fragile: return 1;
            case ClimbingTileType.Reinforced: return 2;
            default: return -1;
        }
    }
}
