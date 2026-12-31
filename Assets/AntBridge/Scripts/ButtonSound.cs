using UnityEngine;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>Makes a button click audible.</summary>
    [RequireComponent(typeof(Button))]
    public class ButtonSound : MonoBehaviour
    {
        private Button button;

        private void Awake() => button = GetComponent<Button>();
        private void OnEnable() => button.onClick.AddListener(PlayTap);
        private void OnDisable() => button.onClick.RemoveListener(PlayTap);

        private static void PlayTap() => GameAudio.Play(SoundId.Tap);
    }
}
