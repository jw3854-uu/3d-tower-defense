using UnityEngine;

public class Tile : MonoBehaviour
{
    // public TileType type;
    public bool isWalkableA;      // A player walking area
    public bool isWalkableB;      // B player walking area
    public bool isBuildable;      // available positions for toys
    public bool isEnemyPath;
    public EnemyRoute enemyRoute;
    public bool isPathStart;
    public bool isPathEnd;
    public bool isOccupied;
    // public float movementCost;    // for pathfinding weight (1 = normal)
    // public Color debugColor;      // cube tint in placeholder mode

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
