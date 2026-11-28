using System.Collections.Generic;
using UnityEngine;

public enum EnemyRoute { A, B }

public class EnemyPath : MonoBehaviour
{
    [SerializeField] Grid grid;

    static readonly Vector3Int[] Neighbors = {
        Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down
    };

    public List<Vector3> Build(EnemyRoute route)
    {
        if (grid == null) grid = FindFirstObjectByType<Grid>();
        if (grid == null)
        {
            Debug.LogError("[EnemyPath] No Grid assigned.", this);
            return new();
        }

        var tiles = new Dictionary<Vector3Int, Tile>();
        Tile start = null;
        Tile end = null;
        foreach (var tile in grid.GetComponentsInChildren<Tile>())
        {
            if (!tile.isEnemyPath || tile.enemyRoute != route) continue;
            var cell = grid.WorldToCell(tile.transform.position);
            if (!tiles.TryAdd(cell, tile) || (tile.isPathStart && start != null) ||
                (tile.isPathEnd && end != null))
            {
                Debug.LogError($"[EnemyPath] Route {route} has duplicate cells or endpoint markers.", tile);
                return new();
            }

            if (tile.isPathStart) start = tile;
            if (tile.isPathEnd) end = tile;
        }

        if (start == null || end == null || start == end)
        {
            Debug.LogWarning($"[EnemyPath] Route {route} needs one start and one separate end tile.", this);
            return new();
        }

        var first = grid.WorldToCell(start.transform.position);
        var last = grid.WorldToCell(end.transform.position);
        var previous = new Dictionary<Vector3Int, Vector3Int> { [first] = first };
        var frontier = new Queue<Vector3Int>();
        frontier.Enqueue(first);

        while (frontier.Count > 0)
        {
            var cell = frontier.Dequeue();
            if (cell == last)
            {
                var path = new List<Vector3>();
                for (; cell != first; cell = previous[cell])
                    path.Add(tiles[cell].transform.position + Vector3.up * 0.5f);
                path.Add(start.transform.position + Vector3.up * 0.5f);
                path.Reverse();
                return path;
            }

            foreach (var direction in Neighbors)
            {
                var next = cell + direction;
                if (tiles.ContainsKey(next) && previous.TryAdd(next, cell))
                    frontier.Enqueue(next);
            }
        }

        Debug.LogError($"[EnemyPath] Route {route} cannot reach its end tile.", this);
        return new();
    }
}
