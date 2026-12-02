using UnityEngine;

[System.Serializable]
public struct ToyPrefab
{
    public GameObject prefab;
}

public enum TowerAttack { Single, Area, Slow }

[CreateAssetMenu(fileName = "ToyScriptableObject", menuName = "ScriptableObjects/ToyScriptableObject")]
public class ToyScriptableObject : ScriptableObject
{
    [SerializeField] string typeName;

    [Header("Tower")]
    [SerializeField] ToyPrefab towerPrefab;
    [SerializeField] TowerAttack attackType;
    [SerializeField, Min(0f)] float attackRange = 3f;
    [SerializeField, Min(0)] int attackDamage;
    [SerializeField, Min(0f)] float attackInterval;
    [SerializeField, HideInInspector] float attackRate;
    [SerializeField, Min(0f)] float deployDelay = 0.5f;
    [SerializeField, Min(0)] int areaRadiusInCells = 2;
    [SerializeField, Range(0f, 1f)] float slowRate = 0.2f;
    [SerializeField, Min(0f)] float slowDuration = 3f;

    [Header("Enemy")]
    [SerializeField] GameObject enemyPrefab;
    [SerializeField, Min(1)] int maxHealth = 100;
    [SerializeField, Min(0f)] float speed = 0.5f;
    [SerializeField, Range(0f, 1f)] float armor;
    [SerializeField, Min(0f)] float breachHitDelay = 0.7f;

    [Header("Enemy Attack-Speed Debuff")]
    [SerializeField] bool appliesTowerDebuff;
    [Tooltip("Reserved for the special enemy ability once its targeting rules are defined.")]
    [SerializeField, Min(0f)] float towerDebuffRange;
    [SerializeField, Min(0f)] float towerDebuffCooldown;
    [SerializeField, Min(0f)] float towerDebuffDuration;
    [SerializeField, Range(0f, 0.99f)] float towerDebuffRate = 0.5f;

    public string TypeName => typeName;
    public ToyPrefab TowerPrefab => towerPrefab;
    public TowerAttack AttackType => attackType;
    public float AttackRange => attackRange;
    public int AttackDamage => attackDamage;
    public float AttackInterval => attackInterval > 0f ? attackInterval :
        attackRate > 0f ? 1f / attackRate : 0f;
    public float DeployDelay => deployDelay;
    public int AreaRadiusInCells => areaRadiusInCells;
    public float SlowRate => slowRate;
    public float SlowDuration => slowDuration;

    public GameObject EnemyPrefab => enemyPrefab;
    public int MaxHealth => maxHealth;
    public float Speed => speed;
    public float Armor => armor;
    public float BreachHitDelay => breachHitDelay;
    public bool AppliesTowerDebuff => appliesTowerDebuff;
    public float TowerDebuffRange => towerDebuffRange;
    public float TowerDebuffCooldown => towerDebuffCooldown;
    public float TowerDebuffDuration => towerDebuffDuration;
    public float TowerDebuffRate => towerDebuffRate;
}
