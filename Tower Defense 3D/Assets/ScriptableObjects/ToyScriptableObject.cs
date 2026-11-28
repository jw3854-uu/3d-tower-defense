using UnityEngine;

[System.Serializable]
public struct ToyPrefab
{
    public GameObject prefab;
}

[CreateAssetMenu(fileName = "ToyScriptableObject", menuName = "ScriptableObjects/ToyScriptableObject")]
public class ToyScriptableObject : ScriptableObject
{
    [Header("Toy Types")]
    [SerializeField] string typeName;
    [SerializeField] int maxHealth;

    [Header("As Tower")]
    [Tooltip("Loaded by LaunchManager after the slot machine selects this toy.")]
    [SerializeField] ToyPrefab towerPrefab;
    [SerializeField] float attackRange;
    [SerializeField] float attackRate;
    [SerializeField] int attackDamage;

    [Header("As Enemy")]
    [Tooltip("Spawned by EnemyManager for waves — carries Enemy.")]
    [SerializeField] GameObject enemyPrefab;
    [SerializeField] float speed;
    [Range(0f, 1f)]
    [SerializeField] float armor; // fraction: 0 = no reduction, 0.5 = 50%

    public string TypeName => typeName;
    public int MaxHealth => maxHealth;
    public ToyPrefab TowerPrefab => towerPrefab;
    public GameObject EnemyPrefab => enemyPrefab;

    public float AttackRange => attackRange;
    public float AttackRate => attackRate;
    public int AttackDamage => attackDamage;

    public float Speed => speed;
    public float Armor => armor;
}
