using System.Collections;
using UnityEngine;

public class LaunchManager : MonoBehaviour
{
    [SerializeField] SlotMachine slotMachine;

    [Header("Aim")]
    [SerializeField] float aimStep = 5f;
    [SerializeField] float maxYawDegrees = 90f;
    [SerializeField] float maxElevationDegrees = 60f;

    [Header("Launch")]
    [SerializeField, Min(0f)] float autoLaunchDelay = 5f;
    [SerializeField] float launchSpeed = 15f;

    Quaternion _initialRotation;
    float _yaw;
    float _elevation;
    Coroutine _cycle;
    ToyManager _loadedToy;

    void Awake() => _initialRotation = transform.rotation;

    public void StartCycle()
    {
        if (_cycle != null || !LevelManager.Instance.IsPlaying) return;

        _cycle = StartCoroutine(SpinAndLaunch());
    }

    IEnumerator SpinAndLaunch()
    {
        yield return new WaitForSeconds(slotMachine.SpinDuration);

        var result = slotMachine.ResolveToy();
        if (result != null && TryLoadToy(result))
        {
            yield return new WaitForSeconds(autoLaunchDelay);
            if (_loadedToy != null)
            {
                _loadedToy.Launch(transform.forward * launchSpeed);
                _loadedToy = null;
            }
        }

        _cycle = null;
    }

    public void AdjustHorizontal(int direction)
    {
        if (_loadedToy == null || !LevelManager.Instance.IsAlive(EnemyRoute.A)) return;

        _yaw = Mathf.Clamp(_yaw + direction * aimStep, -maxYawDegrees, maxYawDegrees);
        UpdateAim();
    }

    public void AdjustVertical(int direction)
    {
        if (_loadedToy == null || !LevelManager.Instance.IsAlive(EnemyRoute.B)) return;

        _elevation = Mathf.Clamp(_elevation + direction * aimStep, -maxElevationDegrees, maxElevationDegrees);
        UpdateAim();
    }

    void UpdateAim()
    {
        transform.rotation = Quaternion.AngleAxis(_yaw, Vector3.up) * _initialRotation *
                             Quaternion.Euler(-_elevation, 0f, 0f);
        _loadedToy.transform.rotation = transform.rotation;
    }

    bool TryLoadToy(ToyScriptableObject data)
    {
        if (data == null || data.TowerPrefab.prefab == null ||
            !data.TowerPrefab.prefab.TryGetComponent<ToyManager>(out var toy) ||
            !toy.TryGetComponent<Toy>(out _))
        {
            Debug.LogError("[LaunchManager] Assign a toy prefab with both Toy and ToyManager to the slot machine.", this);
            return false;
        }

        _loadedToy = Instantiate(toy, transform.position, transform.rotation);
        _loadedToy.GetComponent<Toy>().Initialize(data);
        _loadedToy.Hold();
        return true;
    }
}
