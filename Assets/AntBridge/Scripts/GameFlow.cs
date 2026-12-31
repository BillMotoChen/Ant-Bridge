using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>Decides which level is played and saves the progress. All levels use this one scene.</summary>
    public class GameFlow : MonoBehaviour, IPlayerSession
    {
        private const int TargetFrameRate = 60;

        [SerializeField] private LevelList levels;
        [SerializeField] private LevelBoard board;
        [SerializeField] private LevelHud hud;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button undoButton;
        [SerializeField] private Button nextButton;

        [Header("Stuck window")]
        [SerializeField] private Button stuckUndoButton;
        [SerializeField] private Button stuckRestartButton;

        [Header("Pause window")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private AudioToggles audioToggles;

        private readonly ISaveService saveService = new EasySaveService();
        private TipWindow tipWindow; // made when it is needed for the first time
        private int levelIndex; // the level on screen; player.level already moves on when it is won

        public PlayerData Player { get; private set; }
        public int LevelCount => levels.Count;
        public int CurrentLevel => levelIndex + 1;

        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
            Player = saveService.Load();
            audioToggles.Connect(this);
        }

        private void OnEnable()
        {
            board.FoodDelivered += hud.ShowProgress;
            board.SoundMade += GameAudio.Play;
            board.LevelCompleted += OnLevelCompleted;
            board.Stuck += OnStuck;
            board.UndoAvailableChanged += hud.ShowUndoAvailable;
            restartButton.onClick.AddListener(StartLevel);
            undoButton.onClick.AddListener(board.Undo);
            nextButton.onClick.AddListener(StartSavedLevel);
            stuckUndoButton.onClick.AddListener(UndoStuckMove);
            stuckRestartButton.onClick.AddListener(StartLevel);
            pauseButton.onClick.AddListener(hud.ShowPause);
            resumeButton.onClick.AddListener(hud.HidePause);
            pauseRestartButton.onClick.AddListener(StartLevel);
            homeButton.onClick.AddListener(GoHome);
        }

        private void OnDisable()
        {
            board.FoodDelivered -= hud.ShowProgress;
            board.SoundMade -= GameAudio.Play;
            board.LevelCompleted -= OnLevelCompleted;
            board.Stuck -= OnStuck;
            board.UndoAvailableChanged -= hud.ShowUndoAvailable;
            restartButton.onClick.RemoveListener(StartLevel);
            undoButton.onClick.RemoveListener(board.Undo);
            nextButton.onClick.RemoveListener(StartSavedLevel);
            stuckUndoButton.onClick.RemoveListener(UndoStuckMove);
            stuckRestartButton.onClick.RemoveListener(StartLevel);
            pauseButton.onClick.RemoveListener(hud.ShowPause);
            resumeButton.onClick.RemoveListener(hud.HidePause);
            pauseRestartButton.onClick.RemoveListener(StartLevel);
            homeButton.onClick.RemoveListener(GoHome);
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

        /// <summary>Starts the level in the player data.</summary>
        public void StartSavedLevel()
        {
            Player.level = Mathf.Clamp(Player.level, 1, levels.Count);
            levelIndex = Player.level - 1;
            StartLevel();
            ShowTip(levels.Get(levelIndex)); // not when the level is only restarted
        }

        private void ShowTip(LevelData level)
        {
            if (tipWindow != null) tipWindow.Hide();
            if (string.IsNullOrEmpty(level.TipText)) return;
            if (tipWindow == null) tipWindow = Instantiate(levels.TipWindow);
            tipWindow.Show(level.TipPicture, level.TipText);
        }

        // After the last level it starts over from the first one.
        private void OnLevelCompleted()
        {
            Player.level = CurrentLevel % levels.Count + 1;
            SavePlayer();
            hud.ShowWin();
            GameAudio.Play(SoundId.Win);
        }

        private void OnStuck(int delivered, int total)
        {
            hud.ShowStuck(delivered, total);
            GameAudio.Play(SoundId.Stuck);
        }

        private void StartLevel()
        {
            hud.ShowLevel(levelIndex + 1);
            board.Load(levels.Get(levelIndex));
        }

        private void UndoStuckMove()
        {
            hud.HideStuck();
            board.Undo();
        }

        private void GoHome()
        {
            homeButton.interactable = false; // a second tap must not load the scene twice
            SavePlayer(); // the home scene reads the file again
            SceneManager.LoadScene(SceneNames.Home);
        }
    }
}
