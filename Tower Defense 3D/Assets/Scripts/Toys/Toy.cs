using UnityEngine;

public class Toy : MonoBehaviour
{
    ToyScriptableObject _data;
    float _cooldown;

    bool _active;

    public void Initialize(ToyScriptableObject data) => _data = data;

    public void Activate() => _active = _data != null;

    void Update()
    {
        if (!_active || _data.AttackRate <= 0f || Time.timeScale == 0f) return;

        _cooldown -= Time.deltaTime;
        if (_cooldown > 0f) return;

        Enemy target = FindLowestHpInRange();
        if (target == null) return;

        target.TakeDamage(_data.AttackDamage);
        _cooldown = 1f / _data.AttackRate;
    }

    Enemy FindLowestHpInRange()
    {
        Enemy[] all = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        Enemy best = null;
        float lowestHp = float.MaxValue;

        foreach (Enemy e in all)
        {
            if (e.CurrentHp <= 0f || e.HasReachedEnd()) continue;
            if (Vector3.Distance(transform.position, e.transform.position) > _data.AttackRange) continue;
            if (e.CurrentHp < lowestHp)
            {
                lowestHp = e.CurrentHp;
                best = e;
            }
        }

        return best;
    }
}
