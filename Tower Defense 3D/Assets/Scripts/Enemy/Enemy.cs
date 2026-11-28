using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Enemy : MonoBehaviour
{
    [Header("Stats")]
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

    Quaternion _baseRotation;
    Image _hpFill;
    Transform _barCanvas;
    Camera _cam;

    public void Initialize(ToyScriptableObject data, EnemyRoute route, List<Vector3> waypoints)
    {
        _data = data;
        _route = route;
        _waypoints = waypoints;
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
        canvasGO.transform.SetParent(transform);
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

        if (CurrentHp <= 0f || _waypoints == null || !LevelManager.Instance.IsPlaying) return;
        if (_index >= _waypoints.Count)
        {
            LevelManager.Instance?.EnemyReachedEnd(_route);
            Destroy(gameObject);
            return;
        }

        Vector3 target = _waypoints[_index] + Vector3.up * enemyOffset;
        transform.position = Vector3.MoveTowards(transform.position, target, _data.Speed * Time.deltaTime);

        Vector3 dir = target - transform.position;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir.normalized) * _baseRotation;

        if (Vector3.Distance(transform.position, target) < 0.05f)
            _index++;
    }

    public void TakeDamage(float damage, bool ignoresArmor = false)
    {
        if (CurrentHp <= 0f) return;
        float effective = ignoresArmor ? damage : damage * (1f - _data.Armor);
        CurrentHp = Mathf.Max(0f, CurrentHp - Mathf.Max(0f, effective));
        RefreshBar();
        if (CurrentHp <= 0f) Destroy(gameObject);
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
