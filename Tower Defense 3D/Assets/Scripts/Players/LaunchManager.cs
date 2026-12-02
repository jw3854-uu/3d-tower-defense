using System.Collections;
using UnityEngine;

public class LaunchManager : MonoBehaviour
{
    [SerializeField] SlotMachine slotMachine;

    [Header("Aim")]
    [SerializeField, Min(0f)] float aimStep = 5f;
    [SerializeField, Min(0f)] float maxYawDegrees = 80f;
    [SerializeField, Min(0f)] float maxElevationDegrees = 30f;
    [SerializeField] float defaultHorizontalAngle;
    [SerializeField] float defaultVerticalAngle;

    [Header("Launch")]
    [SerializeField, Min(0f)] float dollDropTime = 0.6f;
    [SerializeField, Min(0f)] float autoLaunchDelay = 5f;
    [SerializeField, Min(0f)] float inactivityHintTime = 3f;
    [SerializeField, Min(0f)] float launchSpeed = 15f;

    enum Phase { Idle, Spinning, Loading, Aiming }

    Quaternion _initialRotation;
    float _yaw;
    float _elevation;
    float _lastInputAt;
    float _launchAt;
    string _selectedName;
    Phase _phase;
    ToyManager _loadedToy;

    public string StatusText
    {
        get
        {
            bool showHint = LevelManager.Instance.CanAcceptInput &&
                Time.time >= _lastInputAt + inactivityHintTime;

            switch (_phase)
            {
                case Phase.Spinning: return "Spinning";
                case Phase.Loading: return _selectedName;
                case Phase.Aiming:
                    int remaining = Mathf.CeilToInt(Mathf.Max(0f, _launchAt - Time.time));
                    string status = $"{_selectedName}  |  Launch in {remaining}";
                    return showHint ? status + "\nA: Left / Right    B: Up / Down" : status;
                default: return showHint ? "Say Start" : "";
            }
        }
    }

    void Awake()
    {
        _initialRotation = transform.rotation;
        _yaw = Mathf.Clamp(defaultHorizontalAngle, -maxYawDegrees, maxYawDegrees);
        _elevation = Mathf.Clamp(defaultVerticalAngle, -maxElevationDegrees, maxElevationDegrees);
        _lastInputAt = Time.time;
        UpdateAim();
    }

    public void StartCycle()
    {
        if (_phase != Phase.Idle || !LevelManager.Instance.CanAcceptInput) return;

        _phase = Phase.Spinning;
        StartCoroutine(SpinAndLaunch());
    }

    IEnumerator SpinAndLaunch()
    {
        yield return new WaitForSeconds(slotMachine.SpinDuration);

        var result = slotMachine.ResolveToy();
        if (result != null)
        {
            _selectedName = result.TypeName;
            _phase = Phase.Loading;
            if (dollDropTime > 0f)
                yield return new WaitForSeconds(dollDropTime);
            if (!TryLoadToy(result))
            {
                _phase = Phase.Idle;
                _lastInputAt = Time.time;
                yield break;
            }

            _phase = Phase.Aiming;
            _lastInputAt = Time.time;
            _launchAt = Time.time + autoLaunchDelay;
            while (Time.time < _launchAt)
                yield return null;

            if (LevelManager.Instance.CanAcceptInput)
                _loadedToy.Launch(transform.forward * launchSpeed);
            _loadedToy = null;
        }

        _phase = Phase.Idle;
        _lastInputAt = Time.time;
    }

    public void AdjustHorizontal(int direction)
    {
        if (!CanAim(EnemyRoute.A)) return;

        _yaw = Mathf.Clamp(_yaw + direction * aimStep, -maxYawDegrees, maxYawDegrees);
        _lastInputAt = Time.time;
        UpdateAim();
    }

    public void AdjustVertical(int direction)
    {
        if (!CanAim(EnemyRoute.B)) return;

        _elevation = Mathf.Clamp(_elevation + direction * aimStep, -maxElevationDegrees, maxElevationDegrees);
        _lastInputAt = Time.time;
        UpdateAim();
    }

    bool CanAim(EnemyRoute player) => _phase == Phase.Aiming && _loadedToy != null &&
        LevelManager.Instance.CanAcceptInput && LevelManager.Instance.IsAlive(player);

    void UpdateAim()
    {
        transform.rotation = Quaternion.AngleAxis(_yaw, Vector3.up) * _initialRotation *
                             Quaternion.Euler(-_elevation, 0f, 0f);
        if (_loadedToy != null) _loadedToy.transform.rotation = transform.rotation;
    }

    bool TryLoadToy(ToyScriptableObject data)
    {
        var prefab = data.TowerPrefab.prefab;
        if (prefab == null || !prefab.TryGetComponent<ToyManager>(out var toy) ||
            !toy.TryGetComponent<Toy>(out _))
        {
            Debug.LogError("[LaunchManager] Assign a prefab with Toy and ToyManager to the slot machine.", this);
            return false;
        }

        _loadedToy = Instantiate(toy, transform.position, transform.rotation);
        _loadedToy.GetComponent<Toy>().Initialize(data);
        _loadedToy.Hold();
        return true;
    }
}
