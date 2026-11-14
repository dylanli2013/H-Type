using System;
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
        private float lossCountdown;
        private Rect lastSafeArea;
        private Vector2Int lastSize;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            input = signInputProvider as ISignInputProvider ??
                throw new InvalidOperationException("Assign a component that implements ISignInputProvider.");
            input.OnSignRecognized += OnSignRecognized;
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
                battle.Tick(run, deltaTime);
                hud.Update(run, deltaTime);
            }
            else if (state == State.DefeatAnimation)
            {
                battle.Tick(run, deltaTime);
                lossCountdown -= deltaTime;
                if (lossCountdown <= 0)
                {
                    state = State.GameOver;
                    menus.GameOver(run, () => StartRun(selectedMode), OpenMenu);
                }
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && state == State.Playing) Pause();
        }

        private void OnDestroy()
        {
            if (input != null)
            {
                input.StopListening();
                input.OnSignRecognized -= OnSignRecognized;
            }
            audioPlayback?.Dispose();
        }

        private void OpenMenu()
        {
            ClearRun();
            state = State.Menu;
            stars.Moving = true;
            menus.Title(() => menus.Modes(StartRun, OpenMenu), () => menus.Learn(OpenMenu),
                () => menus.Settings(OpenMenu, audioPlayback.ApplySettings));
        }

        private void StartRun(GameMode mode)
        {
            ClearRun();
            menus.Clear();
            selectedMode = mode;
            gameplay = DefenseUI.Fill(portrait, "Gameplay");
            var mock = input as MockSignInputProvider;
            if (mock != null) mock.KeyboardLetters = mode == GameMode.Fingerspelling;
            Action<string> submit = showMockInput && mock != null ? mock.Submit : null;
            hud = new GameplayHud(gameplay, ui, mode, words, submit, Pause);
            battle = new BattleView(hud.Field, playerShip, glow, enemyPrefab);
            run = new DefenseRun(mode, words, difficulty, settings.Difficulty);
            run.Spawned += OnSpawned;
            run.Defeated += OnDefeated;
            run.Breached += OnBreached;
            hud.Update(run, 0);
            hud.RefreshWords(run);
            state = State.Playing;
            stars.Moving = true;
            input.StartListening();
        }

        private void ClearRun()
        {
            input.StopListening();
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

        private void Pause()
        {
            if (state != State.Playing) return;
            input.StopListening();
            stars.Moving = false;
            state = State.Paused;
            menus.Pause(Resume, () => StartRun(selectedMode), OpenMenu);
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
            if (outcome == SignOutcome.Letter || outcome == SignOutcome.Completed)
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
