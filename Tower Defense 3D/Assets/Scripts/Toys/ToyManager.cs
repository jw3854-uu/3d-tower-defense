using System.Collections;
using UnityEngine;

public class ToyManager : MonoBehaviour
{
    public Grid grid;
    public LayerMask floorMask;

    Vector3 _basePrefabPosition;
    Rigidbody _rb;

    void Awake()
    {
        _basePrefabPosition = transform.localPosition;
        _rb = GetComponent<Rigidbody>();
    }

    public void Hold() => _rb.isKinematic = true;

    public void Launch(Vector3 velocity)
    {
        grid = FindAnyObjectByType<Grid>();
        _rb.isKinematic = false;
        _rb.linearVelocity = velocity;
        StartCoroutine(CheckLandingAfterDelay());
    }

    IEnumerator CheckLandingAfterDelay()
    {
        yield return new WaitForSeconds(3f);

        if (!Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 5f, floorMask))
        {
            Debug.Log($"[ToyManager] Toy destroyed: no floor detected after 3s");
            Destroy(gameObject);
            yield break;
        }

        Tile tile = hit.collider.GetComponentInParent<Tile>();
        Debug.Log($"[ToyManager] Checking tile: {tile?.name ?? "None"} (hit {hit.collider.name})");

        if (tile != null && tile.isBuildable && !tile.isOccupied)
        {
            Debug.Log($"[ToyManager] Toy landed on buildable tile: {tile.name}");
            Vector3Int cell = grid.WorldToCell(transform.position);
            Vector3 cellCenter = grid.GetCellCenterWorld(cell);
            transform.position = new Vector3(cellCenter.x, hit.point.y + _basePrefabPosition.y, cellCenter.z);
            transform.rotation = Quaternion.identity;

            tile.isOccupied = true;

            _rb.isKinematic = true;
            GetComponent<Collider>().enabled = false;

            GetComponent<Toy>()?.Activate();
        }
        else
        {
            Debug.Log($"[ToyManager] Toy destroyed: tile not valid at landing position");
            // TODO: destroy with explosion effect
            Destroy(gameObject);
        }
    }
}
