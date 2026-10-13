using UnityEngine;

public class TerrainZone : MonoBehaviour
{
    public TerrainType terrainType = TerrainType.Flat;

    // Inspector에서 설정:
    // (0, 1)이면 위쪽 이동이 오르막
    // (1, 0)이면 오른쪽 이동이 오르막
    public Vector2 uphillDirection = Vector2.up;
}