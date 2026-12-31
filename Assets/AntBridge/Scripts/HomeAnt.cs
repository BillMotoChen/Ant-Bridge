using UnityEngine;

namespace AntBridge
{
    /// <summary>An ant on the home screen that keeps playing one animation.</summary>
    public class HomeAnt : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Tooltip("Idle, Walk, CarryWalk, Bridge or Cheer.")]
        [SerializeField] private string animationName = "Idle";

        // A random start keeps the ants from moving in unison.
        private void OnEnable() => animator.Play(animationName, 0, Random.value);
    }
}
