using UnityEngine;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>Decides which level is played: start, restart and next. All levels use this one scene.</summary>
    public class GameFlow : MonoBehaviour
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

        [Tooltip("Level to start with when pressing Play. 1 is the first level in the list.")]
        [SerializeField, Min(1)] private int startLevel = 1;

        private int levelIndex;

        private void Awake() => Application.targetFrameRate = TargetFrameRate;

        private void OnEnable()
        {
            board.FoodDelivered += hud.ShowProgress;
            board.LevelCompleted += hud.ShowWin;
            board.Stuck += hud.ShowStuck;
            board.UndoAvailableChanged += hud.ShowUndoAvailable;
            restartButton.onClick.AddListener(StartLevel);
            undoButton.onClick.AddListener(board.Undo);
            nextButton.onClick.AddListener(StartNextLevel);
            stuckUndoButton.onClick.AddListener(UndoStuckMove);
            stuckRestartButton.onClick.AddListener(StartLevel);
        }

        private void OnDisable()
        {
            board.FoodDelivered -= hud.ShowProgress;
            board.LevelCompleted -= hud.ShowWin;
            board.Stuck -= hud.ShowStuck;
            board.UndoAvailableChanged -= hud.ShowUndoAvailable;
            restartButton.onClick.RemoveListener(StartLevel);
            undoButton.onClick.RemoveListener(board.Undo);
            nextButton.onClick.RemoveListener(StartNextLevel);
            stuckUndoButton.onClick.RemoveListener(UndoStuckMove);
            stuckRestartButton.onClick.RemoveListener(StartLevel);
        }

        private void Start()
        {
            levelIndex = Mathf.Clamp(startLevel - 1, 0, levels.Count - 1);
            StartLevel();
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

        // After the last level it starts over from the first one.
        private void StartNextLevel()
        {
            levelIndex = (levelIndex + 1) % levels.Count;
            StartLevel();
        }
    }
}
