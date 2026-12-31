using UnityEngine;

namespace AntBridge
{
    /// <summary>The music and sound buttons, used in the settings and in the pause window.</summary>
    public class AudioToggles : MonoBehaviour
    {
        [SerializeField] private ToggleButton musicButton;
        [SerializeField] private ToggleButton soundButton;

        private IPlayerSession session;

        /// <summary>Call once before the window opens for the first time.</summary>
        public void Connect(IPlayerSession playerSession) => session = playerSession;

        private void OnEnable()
        {
            musicButton.Pressed += SwitchMusic;
            soundButton.Pressed += SwitchSound;
            Refresh();
        }

        private void OnDisable()
        {
            musicButton.Pressed -= SwitchMusic;
            soundButton.Pressed -= SwitchSound;
        }

        private void SwitchMusic(ToggleButton button)
        {
            session.Player.musicOn = !session.Player.musicOn;
            Save();
        }

        private void SwitchSound(ToggleButton button)
        {
            session.Player.soundOn = !session.Player.soundOn;
            Save();
            GameAudio.Play(SoundId.Tap); // lets the player hear that sounds are back
        }

        private void Save()
        {
            session.SavePlayer();
            session.ApplySettings();
            Refresh();
        }

        private void Refresh()
        {
            if (session == null) return;
            musicButton.Show(session.Player.musicOn);
            soundButton.Show(session.Player.soundOn);
        }
    }
}
