using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct WaveEnemyCount
{
    public ToyScriptableObject enemyType;
    [Min(0)] public int count;
}

[System.Serializable]
public struct RouteWave
{
    [Tooltip("Seconds from the start of this wave until this route's first enemy.")]
    [Min(0f)] public float startTime;
    public WaveEnemyCount[] enemyCounts;
}

[System.Serializable]
public struct WaveDefinition
{
    [Min(0.1f)] public float spawnDuration;
    [Tooltip("Seconds between enemies on the same route, after its first spawn.")]
    [Min(0.1f)] public float spawnInterval;
    [Min(0f)] public float postWaveDelay;
    public RouteWave routeA;
    public RouteWave routeB;
}

public class EnemyManager : MonoBehaviour
{
    [SerializeField] EnemyPath enemyPath;
    [SerializeField, Min(0f)] float warningLeadTime = 1.5f;
    [SerializeField] Material routeWarningMaterial;
    [SerializeField] WaveDefinition[] waves;
    readonly List<GameObject> _routeWarnings = new();

    public void BeginWaves()
    {
        var pathA = enemyPath.Build(EnemyRoute.A);
        var pathB = enemyPath.Build(EnemyRoute.B);
        if (waves != null && (pathA.Count > 0 || pathB.Count > 0))
            StartCoroutine(RunAllWaves(pathA, pathB));
    }

    public void StopWaves()
    {
        StopAllCoroutines();
        foreach (var warning in _routeWarnings) Destroy(warning);
        _routeWarnings.Clear();
    }

    IEnumerator RunAllWaves(List<Vector3> pathA, List<Vector3> pathB)
    {
        float startsAt = Time.time + Mathf.Max(0f, warningLeadTime);
        foreach (var wave in waves)
        {
            float endsAt = startsAt + Mathf.Max(0.1f, wave.spawnDuration);
            StartCoroutine(RunRoute(EnemyRoute.A, pathA, wave.routeA, wave.spawnInterval, startsAt, endsAt));
            StartCoroutine(RunRoute(EnemyRoute.B, pathB, wave.routeB, wave.spawnInterval, startsAt, endsAt));
            while (Time.time < endsAt) yield return null;

            startsAt = endsAt + Mathf.Max(0f, wave.postWaveDelay);
        }
    }

    IEnumerator RunRoute(EnemyRoute route, List<Vector3> path, RouteWave settings, float interval, float startsAt, float endsAt)
    {
        float firstSpawnAt = startsAt + Mathf.Max(0f, settings.startTime);
        if (path.Count == 0 || !LevelManager.Instance.IsAlive(route) ||
            firstSpawnAt >= endsAt || settings.enemyCounts == null) yield break;

        var types = new List<ToyScriptableObject>();
        var remaining = new List<int>();
        foreach (var entry in settings.enemyCounts)
        {
            if (entry.count <= 0) continue;
            if (entry.enemyType == null || entry.enemyType.EnemyPrefab == null ||
                !entry.enemyType.EnemyPrefab.TryGetComponent<Enemy>(out _))
            {
                Debug.LogWarning($"[EnemyManager] Route {route} has a count for an unconfigured enemy type.", this);
                continue;
            }

            int index = types.IndexOf(entry.enemyType);
            if (index >= 0) remaining[index] += entry.count;
            else
            {
                types.Add(entry.enemyType);
                remaining.Add(entry.count);
            }
        }

        int total = 0;
        foreach (int count in remaining) total += count;
        if (total == 0) yield break;

        float warningStartsAt = firstSpawnAt - Mathf.Max(0f, warningLeadTime);
        while (Time.time < warningStartsAt && LevelManager.Instance.IsAlive(route))
            yield return null;

        if (Time.time < firstSpawnAt && LevelManager.Instance.IsAlive(route))
            yield return WarnRoute(route, path, firstSpawnAt);

        float nextSpawnAt = firstSpawnAt;
        interval = Mathf.Max(0.1f, interval);
        while (total > 0 && nextSpawnAt < endsAt && LevelManager.Instance.IsAlive(route))
        {
            while (Time.time < nextSpawnAt && LevelManager.Instance.IsAlive(route))
                yield return null;
            if (Time.time >= endsAt || !LevelManager.Instance.IsAlive(route)) yield break;

            int draw = Random.Range(0, total);
            int next = 0;
            while (draw >= remaining[next])
            {
                draw -= remaining[next];
                next++;
            }

            var data = types[next];
            var prefab = data.EnemyPrefab;
            var enemy = Instantiate(prefab, path[0], prefab.transform.rotation).GetComponent<Enemy>();
            enemy.Initialize(data, route, path);

            remaining[next]--;
            total--;
            nextSpawnAt += interval;
        }
    }

    IEnumerator WarnRoute(EnemyRoute route, List<Vector3> path, float firstSpawnAt)
    {
        var warning = new GameObject($"Route {route} Warning");
        warning.transform.SetParent(transform);
        warning.transform.position = path[0] + Vector3.up;
        _routeWarnings.Add(warning);

        var light = warning.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Color.red;
        light.range = 3f;
        light.intensity = 4f;

        var line = warning.AddComponent<LineRenderer>();
        line.sharedMaterial = routeWarningMaterial;
        line.useWorldSpace = true;
        line.positionCount = path.Count;
        line.SetPositions(path.ToArray());
        int baseColor = Shader.PropertyToID("_BaseColor");
        var properties = new MaterialPropertyBlock();
        properties.SetColor(baseColor, Color.red);
        line.SetPropertyBlock(properties);

        while (Time.time < firstSpawnAt && LevelManager.Instance.IsAlive(route))
        {
            line.widthMultiplier = Mathf.Lerp(.08f, .2f, Mathf.PingPong(Time.time * 3f, 1f));
            yield return null;
        }

        _routeWarnings.Remove(warning);
        Destroy(warning);
    }
}
