using UnityEngine;

public class Toy : MonoBehaviour
{
    ToyScriptableObject _data;
    Grid _grid;
    float _nextAttackAt;
    float _debuffUntil;
    float _attackSpeedReduction;

    public bool IsDeployed { get; private set; }

    public void Initialize(ToyScriptableObject data) => _data = data;

    public void Activate()
    {
        if (_data == null) return;

        _grid = GetComponent<ToyManager>()?.grid;
        _nextAttackAt = Time.time + _data.DeployDelay;
        IsDeployed = true;
    }

    public bool ApplyAttackSpeedDebuff(float rate, float duration)
    {
        if (!IsDeployed || Time.time < _debuffUntil || rate <= 0f || duration <= 0f)
            return false;

        _attackSpeedReduction = Mathf.Clamp(rate, 0f, 0.99f);
        _debuffUntil = Time.time + duration;
        return true;
    }

    void Update()
    {
        if (!IsDeployed || Time.time < _nextAttackAt || _data.AttackInterval <= 0f ||
            LevelManager.Instance == null || !LevelManager.Instance.IsPlaying) return;

        bool areaAttack = _data.AttackType == TowerAttack.Area;
        Enemy target = null;
        bool hit = false;
        float shortestDistance = float.PositiveInfinity;
        Vector3Int towerCell = _grid != null ? _grid.WorldToCell(transform.position) : default;

        for (int i = Enemy.ActiveEnemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = Enemy.ActiveEnemies[i];
            if (!enemy.IsTargetable) continue;
            if (areaAttack)
            {
                if (!IsInArea(enemy, towerCell)) continue;
                enemy.TakeDamage(_data.AttackDamage);
                hit = true;
                continue;
            }

            if ((enemy.transform.position - transform.position).sqrMagnitude >
                _data.AttackRange * _data.AttackRange) continue;

            float distance = enemy.DistanceToEnd;
            if (distance >= shortestDistance) continue;
            shortestDistance = distance;
            target = enemy;
        }

        if (target != null)
        {
            target.TakeDamage(_data.AttackDamage);
            if (_data.AttackType == TowerAttack.Slow)
                target.ApplyMovementSlow(_data.SlowRate, _data.SlowDuration);
            hit = true;
        }

        if (!hit) return;

        float speedMultiplier = Time.time < _debuffUntil ? 1f - _attackSpeedReduction : 1f;
        _nextAttackAt = Time.time + _data.AttackInterval / speedMultiplier;
    }

    bool IsInArea(Enemy enemy, Vector3Int towerCell)
    {
        if (_grid == null) return false;

        Vector3Int delta = _grid.WorldToCell(enemy.transform.position) - towerCell;
        int radius = _data.AreaRadiusInCells;
        return Mathf.Abs(delta.x) <= radius && Mathf.Abs(delta.y) <= radius;
    }
}
