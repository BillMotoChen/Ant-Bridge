using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>The first screen of the game. Starts the next level and opens the other features.</summary>
    public class HomeFlow : MonoBehaviour, IPlayerSession
    {
        private const int TargetFrameRate = 60;
        private const string LevelTitleKey = "level_title";

        [SerializeField] private LevelList levels;
        [SerializeField] private TextTable textTable;
        [SerializeField] private TMP_Text levelLabel;
        [SerializeField] private Button playButton;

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
        }

        private void OnEnable()
        {
            playButton.onClick.AddListener(Play);
            foreach (Button button in comingSoonButtons) button.onClick.AddListener(comingSoon.Show);
        }

        private void OnDisable()
        {
            playButton.onClick.RemoveListener(Play);
            foreach (Button button in comingSoonButtons) button.onClick.RemoveListener(comingSoon.Show);
        }

        private void Start() => StartSavedLevel();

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

        public void StartSavedLevel()
        {
            Player.level = Mathf.Clamp(Player.level, 1, levels.Count);
            levelLabel.SetText(textTable.Get(LevelTitleKey), Player.level);
        }

        private void Play()
        {
            playButton.interactable = false; // a second tap must not load the scene twice
            SavePlayer(); // the game scene reads the file again
            SceneManager.LoadScene(SceneNames.Game);
        }
    }
}
