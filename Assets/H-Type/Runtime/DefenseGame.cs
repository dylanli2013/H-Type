using System;
using System.Linq;
using Gtk.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ASLSpaceDefense
{
    public sealed class DefenseGame : MonoBehaviour
    {
        private enum State { Menu, Playing, Paused, DefeatAnimation, GameOver }

        [SerializeField] private Canvas canvas;
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private Starfield stars;
        [SerializeField] private WordBank words;
        [SerializeField] private DifficultySettings difficulty;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Sprite playerShip;
        [SerializeField] private Sprite glow;
        [SerializeField] private EnemyView enemyPrefab;
        [SerializeField] private MonoBehaviour signInputProvider;
        [SerializeField] private bool showMockInput = true;
        [SerializeField] private AudioSource music;
        [SerializeField] private AudioSource effects;

        private readonly GameSettings settings = new();
        private ISignInputProvider input;
        private ISignInputProvider touchInput;
        private string[] cameraVocabulary;
        private DefenseUI ui;
        private DefenseAudio audioPlayback;
        private GameMenus menus;
        private RectTransform portrait;
        private RectTransform gameplay;
        private DefenseRun run;
        private GameplayHud hud;
        private BattleView battle;
        private State state;
        private GameMode selectedMode;
        private bool selectedCamera;
        private float lossCountdown;
        private Rect lastSafeArea;
        private Vector2Int lastSize;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            touchInput = signInputProvider as ISignInputProvider ??
                throw new InvalidOperationException("Assign a component that implements ISignInputProvider.");
            cameraVocabulary = words.Vocabulary.Select(entry => entry?.Text)
                .Where(PopSignInputProvider.SupportsWord).Distinct().ToArray();
            portrait = DefenseUI.Fill(safeArea, "Portrait content");
            ui = new DefenseUI(font);
            audioPlayback = new DefenseAudio(music, effects, settings);
            menus = new GameMenus(portrait, ui, settings, words, playerShip);
            Layout();
            OpenMenu();
        }

        private void Update()
        {
            Layout();
            float deltaTime = Time.deltaTime;
            menus.Tick(Time.unscaledDeltaTime);
            if (state == State.Playing)
            {
                run.Advance(deltaTime);
                battle.Tick(deltaTime);
                hud.Update(run, deltaTime);
            }
            else if (state == State.DefeatAnimation)
            {
                battle.Tick(deltaTime);
                lossCountdown -= deltaTime;
                if (lossCountdown <= 0)
                {
                    state = State.GameOver;
                    menus.GameOver(run, () => StartRun(selectedMode, selectedCamera), OpenMenu);
                }
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && state == State.Playing) Pause();
        }

        private void OnDestroy()
        {
            DisconnectInput();
            audioPlayback?.Dispose();
        }

        private void OpenMenu()
        {
            ClearRun();
            state = State.Menu;
            stars.Moving = true;
            bool useCamera = PopSignInputProvider.PlatformSupported && cameraVocabulary.Length > 0;
            menus.Title(() => menus.Modes(
                    () => StartRun(GameMode.Arcade, useCamera),
                    () => StartRun(GameMode.Vocabulary, useCamera),
                    useCamera ? () => StartRun(GameMode.Vocabulary, false) : null,
                    OpenMenu), () => menus.Learn(OpenMenu),
                () => menus.Settings(OpenMenu, audioPlayback.ApplySettings));
        }

        private void StartRun(GameMode mode, bool useCamera)
        {
            ClearRun();
            menus.Clear();
            selectedMode = mode;
            selectedCamera = useCamera;
            gameplay = DefenseUI.Fill(portrait, "Gameplay");
            var mock = touchInput as MockSignInputProvider;
            Action<string> submit = !useCamera && showMockInput && mock != null ? mock.Submit : null;
            hud = new GameplayHud(gameplay, ui, mode, words, submit, Pause, WatchSign, useCamera);
            battle = new BattleView(hud.Field, playerShip, glow, enemyPrefab, mode == GameMode.Arcade);
            run = new DefenseRun(mode, words, difficulty, settings.Difficulty,
                useCamera ? PopSignInputProvider.SupportsWord : null);
            run.Spawned += OnSpawned;
            run.Defeated += OnDefeated;
            run.Breached += OnBreached;
            hud.Update(run, 0);
            hud.RefreshWords(run);
            input = useCamera ? CreateCameraInput() : touchInput;
            input.OnSignRecognized += OnSignRecognized;
            state = State.Playing;
            stars.Moving = true;
            input.StartListening();
        }

        private void ClearRun()
        {
            DisconnectInput();
            if (run != null)
            {
                run.Spawned -= OnSpawned;
                run.Defeated -= OnDefeated;
                run.Breached -= OnBreached;
            }
            if (gameplay != null)
            {
                gameplay.gameObject.SetActive(false);
                Destroy(gameplay.gameObject);
            }
            run = null;
            battle = null;
            hud = null;
        }

        private void DisconnectInput()
        {
            if (input == null) return;
            input.OnSignRecognized -= OnSignRecognized;
            input.StopListening();
            input = null;
        }

        private ISignInputProvider CreateCameraInput()
        {
            var slot = GameplayHud.Region(hud.CameraTray, "Camera area", 0.06f, 0.08f, 0.94f, 0.92f);
            var preview = DefenseUI.Fill(slot, "Tap to recognize a sign");
            preview.gameObject.SetActive(false);
            preview.gameObject.AddComponent<CanvasRenderer>();
            var fit = preview.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;
            var recognizer = preview.gameObject.AddComponent<SignRecognizer>();
            recognizer.Mirror = true;
            recognizer.Resolution = new Vector2Int(640, 360);
            return new PopSignInputProvider(recognizer, cameraVocabulary);
        }

        private void Pause()
        {
            if (state != State.Playing) return;
            SuspendRun();
            menus.Pause(Resume, () => StartRun(selectedMode, selectedCamera), OpenMenu);
        }

        private void WatchSign()
        {
            if (state != State.Playing || run.PracticeTarget == null) return;
            string word = run.PracticeTarget.Word;
            var entry = words.Vocabulary.FirstOrDefault(candidate => candidate?.Text == word);
            if (entry == null) return;
            SuspendRun();
            menus.WatchSign(entry, Resume);
        }

        private void SuspendRun()
        {
            input.StopListening();
            stars.Moving = false;
            state = State.Paused;
        }

        private void Resume()
        {
            menus.Clear();
            state = State.Playing;
            stars.Moving = true;
            input.StartListening();
        }

        private void OnSignRecognized(string sign)
        {
            if (state != State.Playing) return;
            var outcome = run.Recognize(sign);
            audioPlayback.Play(outcome);
            if (outcome == SignOutcome.Incorrect) hud.Miss();
            if (outcome == SignOutcome.Completed)
                settings.RecordScore(run.Score);
        }

        private void OnSpawned(Enemy enemy)
        {
            battle.Spawn(enemy);
            hud.RefreshWords(run);
        }

        private void OnDefeated(Enemy enemy)
        {
            battle.Fire(enemy);
            hud.RefreshWords(run);
        }

        private void OnBreached()
        {
            input.StopListening();
            settings.RecordScore(run.Score);
            audioPlayback.Breach();
            battle.Lose();
            lossCountdown = 0.7f;
            state = State.DefeatAnimation;
        }

        private void Layout()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            var inset = Screen.safeArea;
            if (size == lastSize && inset == lastSafeArea) return;
            if (size.x <= 0 || size.y <= 0) return;
            if (inset.width < 1 || inset.height < 1) inset = new Rect(0, 0, size.x, size.y);
            lastSize = size;
            lastSafeArea = inset;
            safeArea.anchorMin = new Vector2(inset.xMin / size.x, inset.yMin / size.y);
            safeArea.anchorMax = new Vector2(inset.xMax / size.x, inset.yMax / size.y);
            float availableWidth = Mathf.Min(inset.width, inset.height * 0.64f);
            float margin = (1 - availableWidth / inset.width) * 0.5f;
            portrait.anchorMin = new Vector2(margin, 0);
            portrait.anchorMax = new Vector2(1 - margin, 1);
            // Scale by usable portrait width, including when the Editor is in a landscape Game view.
            canvas.GetComponent<CanvasScaler>().scaleFactor = Mathf.Max(0.1f, availableWidth / 600f);
        }
    }
}
