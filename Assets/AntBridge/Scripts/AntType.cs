using UnityEngine;

namespace AntBridge
{
    /// <summary>One ant color and the food it carries. Adding a color = adding one of these files.</summary>
    [CreateAssetMenu(menuName = "Ant Bridge/Ant Type")]
    public class AntType : ScriptableObject
    {
        [SerializeField] private Ant antPrefab;
        [SerializeField] private GameObject foodPrefab;
        [Tooltip("Half the height of the food model, so it stands on the ground.")]
        [SerializeField, Min(0f)] private float foodHalfHeight = 0.4f;

        public Ant AntPrefab => antPrefab;
        public GameObject FoodPrefab => foodPrefab;
        public float FoodHalfHeight => foodHalfHeight;
    }
}
