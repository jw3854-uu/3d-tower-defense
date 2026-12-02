using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Enemy : MonoBehaviour
{
    static readonly List<Enemy> Active = new();
    public static IReadOnlyList<Enemy> ActiveEnemies => Active;

    ToyScriptableObject _data;
    EnemyRoute _route;
    [SerializeField] float enemyOffset = 0f;

    [Header("Health Bar")]
    [SerializeField] float barWidth = 1f;
    [SerializeField] float barHeight = 0.12f;
    [SerializeField] float barYOffset = 1.3f;

    public float CurrentHp { get; private set; }

    List<Vector3> _waypoints;
    int _index;
    float[] _remainingDistance;
    float _slowUntil;
    float _slowRate;
    float _breachAt;
    bool _breaching;

    public bool IsTargetable => CurrentHp > 0f && _waypoints != null && !HasReachedEnd();
    public bool IsResolved { get; private set; }
    public float DistanceToEnd => IsTargetable
        ? Vector3.Distance(transform.position, _waypoints[_index] + Vector3.up * enemyOffset) +
          _remainingDistance[_index]
        : 0f;

    void OnEnable() => Active.Add(this);
    void OnDisable() => Active.Remove(this);


    Quaternion _baseRotation;
    Image _hpFill;
    Transform _barCanvas;
    Camera _cam;

    public void Initialize(ToyScriptableObject data, EnemyRoute route, List<Vector3> waypoints)
    {
        _data = data;
        _route = route;
        _waypoints = waypoints;
        _remainingDistance = new float[waypoints.Count];
        for (int i = waypoints.Count - 2; i >= 0; i--)
            _remainingDistance[i] = _remainingDistance[i + 1] + Vector3.Distance(waypoints[i], waypoints[i + 1]);

        foreach (var collider in GetComponentsInChildren<Collider>())
            collider.enabled = false;
        _cam = Camera.main;
        _baseRotation = transform.rotation;
        CurrentHp = data.MaxHealth;
        BuildHealthBar();
        transform.position = _waypoints[0] + Vector3.up * enemyOffset;
        _index = 1;
    }

    void BuildHealthBar()
    {
        var canvasGO = new GameObject("HealthBarCanvas");
        canvasGO.transform.SetParent(transform, false);
        canvasGO.transform.localPosition = Vector3.zero;

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGO.AddComponent<CanvasScaler>();

        var canvasRt = canvasGO.GetComponent<RectTransform>();
        canvasRt.sizeDelta = new Vector2(barWidth, barHeight);
        _barCanvas = canvasGO.transform;

        // Dark background
        var bg = new GameObject("BG");
        bg.transform.SetParent(canvasGO.transform, false);
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.15f, 0.15f, 0.15f);
        StretchRect(bg.GetComponent<RectTransform>());

        // Green fill that shrinks left as HP drops
        var fill = new GameObject("Fill");
        fill.transform.SetParent(canvasGO.transform, false);
        _hpFill = fill.AddComponent<Image>();
        _hpFill.color = Color.green;
        var fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        fillRt.pivot = new Vector2(0f, 0.5f);

        RefreshBar();
    }

    static void StretchRect(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    void Update()
    {
        if (_barCanvas != null && _cam != null)
        {
            _barCanvas.localPosition = transform.InverseTransformDirection(Vector3.up) * barYOffset;
            _barCanvas.LookAt(_cam.transform);
            _barCanvas.Rotate(0f, 180f, 0f);
        }

        if (CurrentHp <= 0f || _waypoints == null || IsResolved ||
            LevelManager.Instance == null || !LevelManager.Instance.IsPlaying) return;

        if (HasReachedEnd())
        {
            if (!_breaching)
            {
                _breaching = true;
                _breachAt = Time.time + _data.BreachHitDelay;
            }

            if (Time.time >= _breachAt)
            {
                IsResolved = true;
                LevelManager.Instance.EnemyReachedEnd(_route);
                Destroy(gameObject);
            }
            return;
        }

        float speedMultiplier = Time.time < _slowUntil ? 1f - _slowRate : 1f;
        float travel = _data.Speed * speedMultiplier * Time.deltaTime;
        while (_index < _waypoints.Count)
        {
            Vector3 target = _waypoints[_index] + Vector3.up * enemyOffset;
            Vector3 direction = target - transform.position;
            float distance = direction.magnitude;
            if (distance > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction / distance) * _baseRotation;

            transform.position = Vector3.MoveTowards(transform.position, target, travel);
            if (travel < distance) break;

            travel -= distance;
            _index++;
        }
    }

    public void ApplyMovementSlow(float rate, float duration)
    {
        if (!IsTargetable || Time.time < _slowUntil || rate <= 0f || duration <= 0f) return;
        _slowRate = Mathf.Clamp01(rate);
        _slowUntil = Time.time + duration;
    }

    public void TakeDamage(float damage, bool ignoresArmor = false)
    {
        if (!IsTargetable) return;
        float effective = ignoresArmor ? damage : damage * (1f - _data.Armor);
        CurrentHp = Mathf.Max(0f, CurrentHp - Mathf.Max(0f, effective));
        RefreshBar();
        if (CurrentHp > 0f) return;

        IsResolved = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void RefreshBar()
    {
        if (_hpFill == null) return;
        float ratio = CurrentHp / _data.MaxHealth;
        var rt = _hpFill.GetComponent<RectTransform>();
        rt.anchorMax = new Vector2(ratio, 1f);
        _hpFill.color = Color.Lerp(Color.red, Color.green, ratio);
    }

    public bool HasReachedEnd() => _waypoints != null && _index >= _waypoints.Count;
}
