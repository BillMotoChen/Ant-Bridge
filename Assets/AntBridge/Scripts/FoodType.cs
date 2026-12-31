using UnityEngine;

namespace AntBridge
{
    /// <summary>One kind of food and what is special about it. Adding a food = adding one of these files.</summary>
    [CreateAssetMenu(menuName = "Ant Bridge/Food Type")]
    public class FoodType : ScriptableObject
    {
        [Tooltip("The ants that can carry this food.")]
        [SerializeField] private AntType carrier;
        [SerializeField] private GameObject prefab;
        [Tooltip("Half the height of the model, so it stands on the ground.")]
        [SerializeField, Min(0f)] private float halfHeight = 0.4f;

        [Header("Special food")]
        [Tooltip("One huge food that two squads of the same color lift together. Give it a food line of its own.")]
        [SerializeField] private bool needsTwoSquads;
        [Tooltip("Honey: every bridge it is carried over sticks and can never be taken apart again.")]
        [SerializeField] private bool gluesBridges;

        public AntType Carrier => carrier;
        public GameObject Prefab => prefab;
        public float HalfHeight => halfHeight;
        public bool NeedsTwoSquads => needsTwoSquads;
        public bool GluesBridges => gluesBridges;
        public int SquadsNeeded => needsTwoSquads ? 2 : 1;
    }
}
