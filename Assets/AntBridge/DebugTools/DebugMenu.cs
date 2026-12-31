using System;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AntBridge.DebugTools
{
    /// <summary>
    /// Test tool for the Editor and the phone: jump to any level and change the player data.
    /// It creates itself in every scene that has player data, so nothing in the scene knows about it.
    /// It is in every build. Delete the DebugTools folder to remove it before the game goes to a store or publisher.
    /// </summary>
    public class DebugMenu : MonoBehaviour
    {
        private const int LevelsPerRow = 5;
        private const float RowHeight = 110f;
        private const float Space = 16f;
        private const float TapSlack = 0.08f; // inches a finger may slide and still count as a tap

        private static readonly Color Dark = new(0.13f, 0.13f, 0.16f, 0.96f);
        private static readonly Color Button = new(0.3f, 0.32f, 0.38f);
        private static readonly Color Current = new(0.93f, 0.43f, 0.12f);
        private static readonly Color Danger = new(0.7f, 0.2f, 0.18f);

        private IPlayerSession session;
        private GameObject openButton, window;
        private EventSystem events;
        private int gameDragThreshold;
        private RectTransform content;

        // The first scene does not always raise sceneLoaded in the Editor, so its menu is made here.
        // Removing before adding keeps it to one, because static values survive between two Play sessions in this project.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInFirstScene()
        {
            SceneManager.sceneLoaded -= Create;
            SceneManager.sceneLoaded += Create;
            Create(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void Create(Scene scene, LoadSceneMode mode)
        {
            IPlayerSession found = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out found)) break;
            if (found == null) return; // another scene, for example the art preview

            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out DebugMenu _)) return;

            var menu = new GameObject("Debug Menu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).AddComponent<DebugMenu>();
            menu.session = found;
            menu.Build();
        }

        private void Build()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            RectTransform safe = Child("Safe Area", transform);
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.sizeDelta = Vector2.zero;
            safe.gameObject.AddComponent<SafeAreaRoot>();

            // See-through, below the pause button, and big enough for a finger.
            Button open = AddButton(safe, "DEBUG", new Color(0f, 0f, 0f, 0.35f), Open, 34f);
            openButton = open.gameObject;
            openButton.name = "Debug Open Button";
            var openRect = (RectTransform)open.transform;
            openRect.anchorMin = openRect.anchorMax = openRect.pivot = new Vector2(0f, 1f);
            openRect.anchoredPosition = new Vector2(39f, -180f);
            openRect.sizeDelta = new Vector2(190f, 110f);

            BuildWindow(safe);
            window.SetActive(false);
        }

        private void BuildWindow(RectTransform parent)
        {
            RectTransform back = Child("Debug Window", parent);
            back.anchorMin = new Vector2(0.04f, 0.06f);
            back.anchorMax = new Vector2(0.96f, 0.94f);
            back.sizeDelta = Vector2.zero;
            back.gameObject.AddComponent<Image>().color = Dark;
            window = back.gameObject;

            var scroll = window.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;
            window.AddComponent<RectMask2D>();

            content = Child("Content", back);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(36, 36, 36, 36);
            layout.spacing = Space;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            scroll.viewport = back;
        }

        // A finger always slides a little. On a sharp phone screen that is more than the usual 10 pixels,
        // so the list would scroll and the button under the finger would not react.
        private void OnEnable()
        {
            events = EventSystem.current;
            if (events != null) gameDragThreshold = events.pixelDragThreshold;
        }

        private void OnDisable() => AllowSliding(false);

        private void AllowSliding(bool isAllowed)
        {
            if (events != null) events.pixelDragThreshold = isAllowed ? Mathf.Max(gameDragThreshold, Mathf.RoundToInt(Screen.dpi * TapSlack)) : gameDragThreshold;
        }

        private void Open()
        {
            Refresh();
            AllowSliding(true);
            window.SetActive(true);
            openButton.SetActive(false);
        }

        private void Close()
        {
            AllowSliding(false);
            window.SetActive(false);
            openButton.SetActive(true);
        }

        // Builds the whole list again, so it always shows the real values.
        private void Refresh()
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject old = content.GetChild(i).gameObject;
                old.SetActive(false); // Destroy only happens at the end of the frame
                Destroy(old);
            }

            RectTransform header = AddRow();
            AddLabel(header, "DEBUG MENU", 48f);
            SetWidth(AddButton(header, "Close", Button, Close), 220f);

            AddLabel(AddRow(), "Level", 38f);
            RectTransform row = null;
            for (int i = 1; i <= session.LevelCount; i++)
            {
                if ((i - 1) % LevelsPerRow == 0) row = AddRow();
                int level = i;
                AddButton(row, i.ToString(), i == session.CurrentLevel ? Current : Button, () => PlayLevel(level)).name = "Level " + i;
            }

            // Keeps the buttons of a last, half filled row as wide as the others.
            for (int i = session.LevelCount; i % LevelsPerRow != 0; i++) Child("Empty", row).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            AddLabel(AddRow(), "Player data", 38f);
            foreach (FieldInfo field in typeof(PlayerData).GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (field.Name != nameof(PlayerData.version)) AddField(field);

            AddButton(AddRow(), "Reset player data", Danger, ResetPlayer);
        }

        private void PlayLevel(int level)
        {
            session.Player.level = level;
            session.StartSavedLevel();
            session.SavePlayer();
            Close();
        }

        private void ResetPlayer()
        {
            var empty = new PlayerData();
            foreach (FieldInfo field in typeof(PlayerData).GetFields(BindingFlags.Public | BindingFlags.Instance))
                field.SetValue(session.Player, field.GetValue(empty));
            Apply(true);
        }

        // ---------- One row for each value ----------

        private void AddField(FieldInfo field)
        {
            object value = field.GetValue(session.Player);
            RectTransform row = AddRow();
            row.name = "Field " + field.Name;
            AddLabel(row, field.Name, 36f);

            if (value is bool isOn)
            {
                SetWidth(AddButton(row, isOn ? "ON" : "OFF", isOn ? Current : Button, () => Change(field, !isOn)), 420f);
                return;
            }

            if (value is int number)
            {
                SetWidth(AddButton(row, "-", Button, () => Change(field, number - 1)), RowHeight);
                AddInput(row, field, number.ToString(), TMP_InputField.ContentType.IntegerNumber);
                SetWidth(AddButton(row, "+", Button, () => Change(field, number + 1)), RowHeight);
                return;
            }

            if (value is float decimalNumber) AddInput(row, field, decimalNumber.ToString(), TMP_InputField.ContentType.DecimalNumber);
            else if (field.FieldType == typeof(string)) AddInput(row, field, (string)value, TMP_InputField.ContentType.Standard);
            else AddLabel(row, "(" + field.FieldType.Name + " cannot be changed here)", 28f); // lists and other types
        }

        private void AddInput(RectTransform row, FieldInfo field, string text, TMP_InputField.ContentType type)
        {
            GameObject box = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            box.transform.SetParent(row, false);
            box.name = "Input " + field.Name;
            SetWidth(box.GetComponent<Selectable>(), 260f);

            var input = box.GetComponent<TMP_InputField>();
            input.contentType = type;
            input.pointSize = 40f;
            input.textComponent.alignment = TextAlignmentOptions.Center;
            input.SetTextWithoutNotify(text);
            input.onEndEdit.AddListener(entered =>
            {
                if (entered != text) TryChange(field, entered);
            });
        }

        private void TryChange(FieldInfo field, string entered)
        {
            try
            {
                Change(field, Convert.ChangeType(entered, field.FieldType));
            }
            catch (Exception error) when (error is FormatException or OverflowException)
            {
                Refresh(); // not a number, show the old value again
            }
        }

        private void Change(FieldInfo field, object value)
        {
            field.SetValue(session.Player, value);
            Apply(field.Name == nameof(PlayerData.level));
        }

        private void Apply(bool isLevelChanged)
        {
            if (isLevelChanged) session.StartSavedLevel();
            session.SavePlayer();
            session.ApplySettings();
            Refresh();
        }

        // ---------- Plain UI parts ----------

        private RectTransform AddRow()
        {
            RectTransform row = Child("Row", content);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = RowHeight;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = Space;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            return row;
        }

        private static void AddLabel(RectTransform row, string text, float size)
        {
            TMP_Text label = AddText(row, text, size);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        private static Button AddButton(RectTransform parent, string text, Color color, UnityEngine.Events.UnityAction action, float size = 40f)
        {
            RectTransform rect = Child(text + " Button", parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = 0f;
            element.flexibleWidth = 1f;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);

            TMP_Text label = AddText(rect, text, size);
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.sizeDelta = Vector2.zero;
            return button;
        }

        private static void SetWidth(Selectable control, float width)
        {
            if (!control.TryGetComponent(out LayoutElement element)) element = control.gameObject.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = width;
            element.flexibleWidth = 0f;
        }

        private static TMP_Text AddText(RectTransform parent, string text, float size)
        {
            var label = Child("Label", parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = Color.white;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Child(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
