using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>
    /// Decides which level is played, what an undo or an item costs, and saves the progress.
    /// All levels use this one scene.
    /// </summary>
    public class GameFlow : MonoBehaviour, IPlayerSession
    {
        private const int TargetFrameRate = 60;

        [SerializeField] private LevelList levels;
        [SerializeField] private LevelBoard board;
        [SerializeField] private LevelHud hud;
        [SerializeField] private EconomySettings economy;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button undoButton;
        [SerializeField] private Button goldenAntButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private GiveUpWindow giveUpWindow;
        [SerializeField] private BuyWindow buyWindow;
        [SerializeField] private TutorialHand tutorialHand;
        [Tooltip("Opens when no life is left to start a level.")]
        [SerializeField] private LivesWindow livesWindow;

        [Header("Stuck window")]
        [SerializeField] private Button stuckUndoButton;
        [SerializeField] private Button stuckGoldenAntButton;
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
        public Wallet Wallet { get; private set; }
        public int LevelCount => levels.Count;
        public int CurrentLevel => levelIndex + 1;

        private void Awake()
        {
            Application.targetFrameRate = TargetFrameRate;
            Player = saveService.Load();
            Wallet = new Wallet(Player, economy);
            audioToggles.Connect(this);
            livesWindow.Connect(this);
            buyWindow.Connect(Wallet);
            hud.Connect(Wallet);
            GameClock.Ask();
        }

        private void OnEnable()
        {
            board.FoodDelivered += hud.ShowProgress;
            board.SoundMade += GameAudio.Play;
            board.LevelCompleted += OnLevelCompleted;
            board.Stuck += OnStuck;
            board.UndoAvailableChanged += OnUndoAvailableChanged;
            Wallet.Changed += OnWalletChanged;
            livesWindow.Closed += GoHome;
            restartButton.onClick.AddListener(AskToRestart);
            undoButton.onClick.AddListener(Undo);
            goldenAntButton.onClick.AddListener(UseGoldenAnt);
            nextButton.onClick.AddListener(StartSavedLevel);
            stuckUndoButton.onClick.AddListener(Undo);
            stuckGoldenAntButton.onClick.AddListener(UseGoldenAnt);
            stuckRestartButton.onClick.AddListener(GiveUpAndRestart);
            pauseButton.onClick.AddListener(hud.ShowPause);
            resumeButton.onClick.AddListener(hud.HidePause);
            pauseRestartButton.onClick.AddListener(AskToRestart);
            homeButton.onClick.AddListener(AskToGoHome);
        }

        private void OnDisable()
        {
            board.FoodDelivered -= hud.ShowProgress;
            board.SoundMade -= GameAudio.Play;
            board.LevelCompleted -= OnLevelCompleted;
            board.Stuck -= OnStuck;
            board.UndoAvailableChanged -= OnUndoAvailableChanged;
            Wallet.Changed -= OnWalletChanged;
            livesWindow.Closed -= GoHome;
            restartButton.onClick.RemoveListener(AskToRestart);
            undoButton.onClick.RemoveListener(Undo);
            goldenAntButton.onClick.RemoveListener(UseGoldenAnt);
            nextButton.onClick.RemoveListener(StartSavedLevel);
            stuckUndoButton.onClick.RemoveListener(Undo);
            stuckGoldenAntButton.onClick.RemoveListener(UseGoldenAnt);
            stuckRestartButton.onClick.RemoveListener(GiveUpAndRestart);
            pauseButton.onClick.RemoveListener(hud.ShowPause);
            resumeButton.onClick.RemoveListener(hud.HidePause);
            pauseRestartButton.onClick.RemoveListener(AskToRestart);
            homeButton.onClick.RemoveListener(AskToGoHome);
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
            if (!string.IsNullOrEmpty(level.TipText))
            {
                if (level.TipText == economy.goldenAntTip) Player.hasSeenGoldenAnt = true;
                OpenTip(level.TipPicture, level.TipText);
                return;
            }

            // For players who were already past the level that explains them.
            if (Player.hasSeenGoldenAnt || !IsGoldenAntUnlocked) return;
            Player.hasSeenGoldenAnt = true;
            SavePlayer();
            OpenTip(economy.goldenAntPicture, economy.goldenAntTip);
        }

        private void OpenTip(Sprite picture, string text)
        {
            if (tipWindow == null) tipWindow = Instantiate(levels.TipWindow);
            tipWindow.Show(picture, text);
        }

        // After the last level it starts over from the first one.
        private void OnLevelCompleted()
        {
            giveUpWindow.Hide();
            buyWindow.Hide();
            Player.level = CurrentLevel % levels.Count + 1;
            Wallet.AddCoins(economy.winReward);
            SavePlayer();
            hud.ShowWin(economy.winReward);
            GameAudio.Play(SoundId.Win);
        }

        private void OnStuck(int delivered, int total)
        {
            giveUpWindow.Hide();
            buyWindow.Hide();
            ShowPrices();
            hud.ShowStuck(delivered, total);
            GameAudio.Play(SoundId.Stuck);
        }

        private void StartLevel()
        {
            hud.ShowLevel(levelIndex + 1);
            board.Load(levels.Get(levelIndex));
            if (Wallet.Lives > 0) livesWindow.Hide();
            else livesWindow.Open();
        }

        // ---------- Giving up costs a life ----------

        private void AskToRestart() => AskToGiveUp(StartLevel);
        private void AskToGoHome() => AskToGiveUp(GoHome);

        // Nothing is lost before the first move.
        private void AskToGiveUp(Action next)
        {
            if (!board.IsInProgress) next();
            else giveUpWindow.Ask(() => GiveUp(next));
        }

        private void GiveUpAndRestart() => GiveUp(StartLevel);

        private void GiveUp(Action next)
        {
            if (board.IsInProgress) Wallet.LoseLife();
            SavePlayer();
            next();
        }

        // ---------- Coins and items ----------

        private bool IsGoldenAntUnlocked => CurrentLevel >= economy.goldenAntLevel;

        private void OnUndoAvailableChanged(bool isAvailable)
        {
            hud.ShowUndoAvailable(isAvailable);
            ShowPrices();
        }

        private void OnWalletChanged()
        {
            ShowPrices();
            if (livesWindow.IsOpen && Wallet.Lives > 0) livesWindow.Hide(); // the level waits behind it
        }

        private void ShowPrices()
        {
            hud.ShowUndoPrice(economy.undoPrice, Wallet.CanPay(economy.undoPrice));
            bool canUseGoldenAnt = IsGoldenAntUnlocked && board.CanCallGoldenSquad;
            hud.ShowGoldenAnt(IsGoldenAntUnlocked, canUseGoldenAnt);

            // The finger shows the button until it was used once, but does not stay when the player starts without it.
            bool isNew = canUseGoldenAnt && !Player.hasUsedGoldenAnt && !board.IsInProgress;
            tutorialHand.Button = isNew ? (RectTransform)goldenAntButton.transform : null;
            if (!Player.hasUsedGoldenAnt) hud.ShowGoldenAntPrice(0, true); // the first one is free
            else if (Wallet.GoldenAnts > 0) hud.ShowGoldenAntCount(Wallet.GoldenAnts);
            else hud.ShowGoldenAntPrice(economy.goldenAntPrice, Wallet.CanPay(economy.goldenAntPrice));
        }

        private void Undo()
        {
            if (!board.CanUndo) return;
            if (!Wallet.TryPay(economy.undoPrice))
            {
                hud.ShakeUndo();
                hud.ShowCoins();
                GameAudio.Play(SoundId.NotAllowed);
                return;
            }

            SavePlayer();
            hud.HideStuck();
            hud.ShowCoins();
            board.Undo();
        }

        private void UseGoldenAnt()
        {
            if (!board.CanCallGoldenSquad) return;
            if (Player.hasUsedGoldenAnt && Wallet.GoldenAnts <= 0) buyWindow.Ask(economy.goldenAntPicture, economy.goldenAntPrice, CallGoldenSquad);
            else CallGoldenSquad();
        }

        private void CallGoldenSquad()
        {
            bool isFirstTime = !Player.hasUsedGoldenAnt;
            if (!board.CanCallGoldenSquad || (!isFirstTime && !Wallet.TryTakeGoldenAnt())) return;
            Player.hasUsedGoldenAnt = true;
            SavePlayer();
            hud.HideStuck();
            board.CallGoldenSquad(isFirstTime);
            ShowPrices();
        }

        private void GoHome()
        {
            homeButton.interactable = false; // a second tap must not load the scene twice
            SavePlayer(); // the home scene reads the file again
            SceneManager.LoadScene(SceneNames.Home);
        }
    }
}
