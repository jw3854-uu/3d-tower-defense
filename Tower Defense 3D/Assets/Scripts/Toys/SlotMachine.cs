using UnityEngine;

public class SlotMachine : MonoBehaviour
{
    [System.Serializable]
    struct ToyChance
    {
        public ToyScriptableObject toy;
        [Range(0f, 100f)] public float probability;

        public float Weight => toy != null && toy.TowerPrefab.prefab != null && probability > 0f
            ? probability
            : 0f;
    }

    [SerializeField, Min(0f)] float spinDuration = 4f;
    [SerializeField, Tooltip("Relative probabilities. Use values that add to 100 for exact percentages.")]
    ToyChance[] toyList = System.Array.Empty<ToyChance>();

    public float SpinDuration => spinDuration;

    public ToyScriptableObject ResolveToy()
    {
        float total = 0f;
        foreach (var entry in toyList)
            total += entry.Weight;

        if (total <= 0f)
        {
            Debug.LogWarning("[SlotMachine] Add a tower asset with a positive probability to Toy List.", this);
            return null;
        }

        float draw = Random.value * total;
        ToyScriptableObject lastEligibleToy = null;
        foreach (var entry in toyList)
        {
            float weight = entry.Weight;
            if (weight <= 0f) continue;

            lastEligibleToy = entry.toy;
            if (draw < weight) return entry.toy;
            draw -= weight;
        }

        return lastEligibleToy;
    }
}
