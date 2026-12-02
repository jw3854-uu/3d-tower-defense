using System.Collections;
using UnityEngine;

public class ToyManager : MonoBehaviour
{
    public Grid grid;
    public LayerMask floorMask;
    [SerializeField, Min(0)] int occupiedTileSearchRadius = 2;
    [SerializeField, Min(0f)] float landingOffset;
    [SerializeField, Min(0.1f)] float flightTimeout = 3f;

    Rigidbody _body;
    Collider _collider;
    Tile _occupiedTile;
    float _floorHeight;
    bool _inFlight;

    void Awake()
    {
        _body = GetComponent<Rigidbody>();
        _collider = GetComponent<Collider>();
        foreach (var collider in GetComponentsInChildren<Collider>())
            if (collider != _collider) collider.enabled = false;
    }

    public void Hold()
    {
        _body.isKinematic = true;
        _collider.enabled = false;
    }

    public void Launch(Vector3 velocity)
    {
        grid = FindAnyObjectByType<Grid>();
        _collider.enabled = true;
        _body.isKinematic = false;
        _body.linearVelocity = velocity;
        _inFlight = true;
        StartCoroutine(WaitForLanding());
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!_inFlight) return;

        var otherTower = collision.collider.GetComponentInParent<ToyManager>();
        bool isFloor = (floorMask.value & (1 << collision.gameObject.layer)) != 0;
        if (!isFloor && (otherTower == null || otherTower._occupiedTile == null)) return;

        Tile tile = isFloor ? collision.collider.GetComponentInParent<Tile>() : otherTower._occupiedTile;
        foreach (var contact in collision.contacts)
        {
            if (contact.normal.y < 0.5f) continue;
            FinishLanding(tile, isFloor ? contact.point.y : otherTower._floorHeight);
            return;
        }
    }

    IEnumerator WaitForLanding()
    {
        yield return new WaitForSeconds(flightTimeout);
        if (_inFlight)
        {
            _inFlight = false;
            Destroy(gameObject);
        }
    }

    void FinishLanding(Tile tile, float floorHeight)
    {
        _inFlight = false;
        if (grid == null || tile == null || !tile.isBuildable)
        {
            Destroy(gameObject);
            return;
        }

        if (tile.isOccupied) tile = FindNearbyTile(tile, ref floorHeight);
        if (tile == null)
        {
            Destroy(gameObject);
            return;
        }

        _occupiedTile = tile;
        _floorHeight = floorHeight;
        tile.isOccupied = true;

        Vector3 center = grid.GetCellCenterWorld(grid.WorldToCell(tile.transform.position));
        _body.isKinematic = true;
        transform.SetPositionAndRotation(new Vector3(center.x, floorHeight + landingOffset, center.z),
            Quaternion.identity);
        GetComponent<Toy>()?.Activate();
    }

    Tile FindNearbyTile(Tile origin, ref float floorHeight)
    {
        Tile best = null;
        int bestDistance = int.MaxValue;
        Vector3Int originCell = grid.WorldToCell(origin.transform.position);

        foreach (var candidate in grid.GetComponentsInChildren<Tile>())
        {
            if (!candidate.isBuildable || candidate.isOccupied) continue;

            Vector3Int delta = grid.WorldToCell(candidate.transform.position) - originCell;
            if (delta.z != 0 || Mathf.Abs(delta.x) > occupiedTileSearchRadius ||
                Mathf.Abs(delta.y) > occupiedTileSearchRadius) continue;

            int distance = delta.x * delta.x + delta.y * delta.y;
            if (distance >= bestDistance) continue;

            best = candidate;
            bestDistance = distance;
        }

        if (best != null) floorHeight += best.transform.position.y - origin.transform.position.y;
        return best;
    }

    void OnDestroy()
    {
        if (_occupiedTile != null) _occupiedTile.isOccupied = false;
    }
}
