using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>The first screen of the game. Starts the next level and opens the other features.</summary>
    public class HomeFlow : MonoBehaviour, IPlayerSession
    {
        private const int TargetFrameRate = 60;

        [SerializeField] private LevelList levels;
        [SerializeField] private TextLabel levelLabel;
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private SettingsWindow settings;

        [Header("Not finished yet")]
        [Tooltip("These only show the Coming soon message. Take a button out of this list when its feature is ready.")]
        [SerializeField] private Button[] comingSoonButtons;
        [SerializeField] private Toast comingSoon;

        private readonly ISaveService saveService = new EasySaveService();

        public PlayerData Player { get; private set; }
        public int LevelCount => levels.Count;
        public int CurrentLevel => Player.level;

        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
            Player = saveService.Load();
            settings.Connect(this);
        }

        private void OnEnable()
        {
            playButton.onClick.AddListener(Play);
            settingsButton.onClick.AddListener(settings.Open);
            foreach (Button button in comingSoonButtons) button.onClick.AddListener(comingSoon.Show);
        }

        private void OnDisable()
        {
            playButton.onClick.RemoveListener(Play);
            settingsButton.onClick.RemoveListener(settings.Open);
            foreach (Button button in comingSoonButtons) button.onClick.RemoveListener(comingSoon.Show);
        }

        private void Start()
        {
            ApplySettings();
            StartSavedLevel();
        }

        // Phones may close a game in the background without telling it.
        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused) SavePlayer();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) SavePlayer();
        }

        public void SavePlayer() => saveService.Save(Player);

        public void ApplySettings()
        {
            GameAudio.Apply(Player);
            Localization.Use(Player.language);
        }

        public void StartSavedLevel()
        {
            Player.level = Mathf.Clamp(Player.level, 1, levels.Count);
            levelLabel.SetNumber(Player.level);
        }

        private void Play()
        {
            playButton.interactable = false; // a second tap must not load the scene twice
            SavePlayer(); // the game scene reads the file again
            SceneManager.LoadScene(SceneNames.Game);
        }
    }
}
