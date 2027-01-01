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

        [Header("Lives and coins")]
        [SerializeField] private EconomySettings economy;
        [SerializeField] private LivesDisplay lives;
        [SerializeField] private CoinDisplay coins;
        [SerializeField] private Button livesButton;
        [SerializeField] private LivesWindow livesWindow;

        [Header("Not finished yet")]
        [Tooltip("These only show the Coming soon message. Take a button out of this list when its feature is ready.")]
        [SerializeField] private Button[] comingSoonButtons;
        [SerializeField] private Toast comingSoon;

        private readonly ISaveService saveService = new EasySaveService();

        public PlayerData Player { get; private set; }
        public Wallet Wallet { get; private set; }
        public int LevelCount => levels.Count;
        public int CurrentLevel => Player.level;

        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
            Player = saveService.Load();
            Wallet = new Wallet(Player, economy);
            settings.Connect(this);
            lives.Connect(Wallet);
            coins.Connect(Wallet);
            livesWindow.Connect(this);
            GameClock.Ask();
        }

        private void OnEnable()
        {
            playButton.onClick.AddListener(Play);
            settingsButton.onClick.AddListener(settings.Open);
            livesButton.onClick.AddListener(livesWindow.Open);
            foreach (Button button in comingSoonButtons) button.onClick.AddListener(comingSoon.Show);
        }

        private void OnDisable()
        {
            playButton.onClick.RemoveListener(Play);
            settingsButton.onClick.RemoveListener(settings.Open);
            livesButton.onClick.RemoveListener(livesWindow.Open);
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
            else GameClock.Ask();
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
            Wallet.Refresh();
        }

        public void StartSavedLevel()
        {
            Player.level = Mathf.Clamp(Player.level, 1, levels.Count);
            levelLabel.SetNumber(Player.level);
        }

        private void Play()
        {
            if (Wallet.Lives <= 0)
            {
                livesWindow.Open();
                return;
            }

            playButton.interactable = false; // a second tap must not load the scene twice
            SavePlayer(); // the game scene reads the file again
            SceneManager.LoadScene(SceneNames.Game);
        }
    }
}
