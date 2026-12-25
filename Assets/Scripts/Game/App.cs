using System;
using System.Collections.Generic;
using EnigmaSnake.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EnigmaSnake
{
    /// <summary>Starts the game from an empty scene, keeps the shared objects and moves between the screens.</summary>
    public sealed class App : MonoBehaviour
    {
        public static App I { get; private set; }

        public Campaign Campaign { get; private set; }
        public List<Level> DailyPool { get; private set; }
        public Progress Progress { get; private set; }
        public Sound Sound { get; private set; }
        public Camera Camera { get; private set; }
        /// <summary>Whole canvas, for what must reach the borders of the screen.</summary>
        public RectTransform Root { get; private set; }
        /// <summary>Part of the canvas free from notches.</summary>
        public RectTransform Safe { get; private set; }
        public GameScreen Game { get; private set; }

        private SpriteRenderer background;
        private Theme currentTheme;
        private Action back;
        private readonly List<GameObject> dialogs = new List<GameObject>();
        private readonly List<Action> dialogBacks = new List<Action>();

        /// <summary>The Tour uses its own progress and never touches the saved one.</summary>
        public static bool TestMode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (I == null) new GameObject("App").AddComponent<App>();
        }

        private void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Input.multiTouchEnabled = false;

            Campaign = new Campaign(LevelPack.Parse(Resources.Load<TextAsset>("Levels/levels").text));
            DailyPool = LevelPack.Parse(Resources.Load<TextAsset>("Levels/daily").text);
            Progress = TestMode ? new Progress() : SaveFile.Read();

            foreach (var other in Camera.allCameras) other.gameObject.SetActive(false);
            Camera = new GameObject("Camera").AddComponent<Camera>();
            Camera.transform.SetParent(transform, false);
            Camera.transform.position = new Vector3(0, 0, -10);
            Camera.orthographic = true;
            Camera.orthographicSize = 9.6f;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.gameObject.AddComponent<AudioListener>();

            background = new GameObject("Background").AddComponent<SpriteRenderer>();
            background.transform.SetParent(transform, false);
            background.sortingOrder = 0;

            var canvas = new GameObject("Canvas").AddComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera;
            canvas.planeDistance = 5;
            canvas.sortingOrder = 100;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            Root = (RectTransform)canvas.transform;
            Safe = Ui.Rect(Root, "Safe");
            Safe.gameObject.AddComponent<SafeArea>();

            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            Sound = gameObject.AddComponent<Sound>();
            Sound.EffectsOn = Progress.Sounds;
            Sound.MusicOn = Progress.Music;
            Menus.Home();
        }

        /// <summary>Removes the current screen and prepares an empty one.</summary>
        public RectTransform NewScreen(int world, string music, Action onBack)
        {
            while (dialogs.Count > 0) CloseDialog();
            for (int i = Safe.childCount - 1; i >= 0; i--)
            {
                Safe.GetChild(i).gameObject.SetActive(false);
                Destroy(Safe.GetChild(i).gameObject);
            }
            if (Game != null) { Game.Close(); Destroy(Game.gameObject); Game = null; }
            currentTheme = Theme.Of(world);
            Camera.backgroundColor = currentTheme.Sky;
            background.sprite = Art.Get("bg_" + (world + 1));
            background.color = Art.Missing.Contains("bg_" + (world + 1)) ? currentTheme.Sky : Color.white;
            back = onBack;
            Sound.PlayMusic(music);
            return Ui.Fill(Ui.Rect(Safe, "Screen"));
        }

        public void Play(Level level, int index, int day)
        {
            int world = day >= 0 ? 7 : index / Campaign.LevelsPerWorld;
            var root = NewScreen(world, world % 2 == 0 ? "music_play" : "music_deep", null);
            Game = new GameObject("Game").AddComponent<GameScreen>();
            Game.Open(root, level, index, day, currentTheme);
            back = Game.Pause;
        }

        /// <summary>Opens a panel above everything. Returns the panel to fill.</summary>
        public RectTransform Dialog(float width, float height, Action onBack)
        {
            var veil = Ui.Veil(Root, 0.62f);
            veil.transform.SetAsLastSibling();
            dialogs.Add(veil.gameObject);
            dialogBacks.Add(onBack);
            var panel = Ui.Picture(veil.transform, "panel", Theme.Paper, true);
            return Ui.At(panel.rectTransform, 0.5f, 0.5f, 0, 0, width, height);
        }

        public bool DialogOpen { get { return dialogs.Count > 0; } }

        public void CloseDialog()
        {
            int last = dialogs.Count - 1;
            if (last < 0) return;
            dialogs[last].SetActive(false);
            Destroy(dialogs[last]);
            dialogs.RemoveAt(last);
            dialogBacks.RemoveAt(last);
        }

        private void Update()
        {
            // The camera height is fixed: the background must cover any shape of screen.
            float h = Camera.orthographicSize * 2, w = h * Camera.aspect;
            var size = background.sprite.bounds.size;
            float k = Mathf.Max(w / size.x, h / size.y);
            background.transform.localScale = new Vector3(k, k, 1);

            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (dialogs.Count > 0)
            {
                var action = dialogBacks[dialogs.Count - 1];
                if (action != null) action();
            }
            else if (back != null) back();
        }

        public void Save()
        {
            if (!TestMode) SaveFile.Write(Progress);
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused || Progress == null) return;
            if (Game != null) Game.Remember();
            Save();
        }

        private void OnApplicationQuit() { OnApplicationPause(true); }

        /// <summary>Level for a saved id: "3-4" in the campaign, "day:700" for a puzzle of the day.</summary>
        public bool TryResume()
        {
            string id = Progress.ResumeId;
            if (id.Length == 0) return false;
            int day;
            if (id.StartsWith("day:") && int.TryParse(id.Substring(4), out day))
            {
                Play(Daily.Pick(DailyPool, day), -1, day);
                return true;
            }
            int index = Campaign.Levels.FindIndex(l => l.Id == id);
            if (index < 0) return false;
            Play(Campaign.Levels[index], index, -1);
            return true;
        }
    }
}
