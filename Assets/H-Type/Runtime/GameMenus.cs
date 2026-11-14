using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ASLSpaceDefense.GameplayHud;

namespace ASLSpaceDefense
{
    internal sealed class GameMenus
    {
        private readonly RectTransform root;
        private readonly DefenseUI ui;
        private readonly GameSettings settings;
        private readonly WordBank words;
        private readonly Sprite ship;
        private RectTransform current;
        private CanvasGroup fade;
        private IReadOnlyList<LearningEntry> entries;
        private int entryIndex;
        private TMP_Text entryText;
        private TMP_Text entryCount;
        private LearningReferencePlayer learningReference;
        private bool learningAlphabet;

        public GameMenus(RectTransform root, DefenseUI ui, GameSettings settings, WordBank words, Sprite ship)
        {
            this.root = root;
            this.ui = ui;
            this.settings = settings;
            this.words = words;
            this.ship = ship;
        }

        public void Tick(float deltaTime)
        {
            if (fade != null) fade.alpha = Mathf.MoveTowards(fade.alpha, 1, deltaTime * 7f);
        }

        public void Clear()
        {
            learningReference?.Stop();
            learningReference = null;
            if (current != null)
            {
                current.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(current.gameObject);
            }
            current = null;
            fade = null;
        }

        public void Title(Action play, Action learn, Action openSettings)
        {
            var panel = Page("Main Menu");
            var hero = DefenseUI.Rect(panel, "Ship emblem", new Vector2(0.5f, 0.814f), new Vector2(0.5f, 0.814f));
            hero.sizeDelta = new Vector2(127, 127);
            DefenseUI.Image(hero, Color.white, ship);
            Label(panel, "H-Type", 0.603f, 0.771f, 105, Palette.Cyan, true);
            Label(panel, "An American Sign Language arcade", 0.543f, 0.600f, 20, Palette.Muted);
            DefenseUI.Image(Region(panel, "Divider", 0.36f, 0.522f, 0.64f, 0.525f), Palette.Line);
            MenuButton(panel, "Play", 0.407f, play, true);
            MenuButton(panel, "Learn", 0.318f, learn);
            MenuButton(panel, "Settings", 0.229f, openSettings);
            Label(panel, $"BEST SCORE   {settings.HighScore:D4}", 0.113f, 0.166f, 20, Palette.Cyan, true);
        }

        public void Modes(Action startArcade, Action startPractice, Action touchPractice, Action back)
        {
            var panel = Page("Choose a mode");
            Heading(panel, "Choose a mode", "Clear ships by matching whole ASL signs.");
            ModeCard(panel, "Arcade", "Clear ships before they cross the defense line.", 0.553f, startArcade, true);
            ModeCard(panel, "Vocabulary Practice",
                "Practice one word at a time, at your own pace.",
                touchPractice == null ? 0.369f : 0.384f, startPractice, false);
            if (touchPractice != null)
                ModeCard(panel, "Touch Vocabulary", "Practice the same words with touch controls.", 0.215f,
                    touchPractice, false);
            MenuButton(panel, "Back", touchPractice == null ? 0.185f : 0.105f, back);
        }

        public void Pause(Action resume, Action restart, Action home)
        {
            var panel = Page("Pause menu", overlay: true);
            Heading(panel, "Paused", "Your run is on hold.");
            MenuButton(panel, "Resume", 0.540f, resume, true);
            MenuButton(panel, "Restart", 0.446f, restart);
            MenuButton(panel, "Main Menu", 0.352f, home);
        }

        public void WatchSign(LearningEntry entry, Action resume)
        {
            var panel = Page("Sign reference", overlay: true);
            Heading(panel, entry.Text, "Watch the ASL demonstration, then try it yourself.");
            var card = Region(panel, "Reference card", 0.07f, 0.315f, 0.93f, 0.675f);
            DefenseUI.Image(card, Palette.Panel);
            var viewport = Region(card, "Reference viewport", 0.035f, 0.04f, 0.965f, 0.96f);
            var replay = Region(panel, "Replay video", 0.13f, 0.223f, 0.87f, 0.292f);
            CreateReferencePlayer(viewport, replay);
            learningReference.Show(entry, false);
            MenuButton(panel, "Back to practice", 0.123f, resume, true);
        }

        public void GameOver(DefenseRun run, Action retry, Action home)
        {
            var panel = Page("Game Over", overlay: true);
            Heading(panel, "Game Over", "The defense line was breached.");
            var stats = Region(panel, "Run results", 0.13f, 0.410f, 0.87f, 0.690f);
            DefenseUI.Image(stats, Palette.Panel);
            Label(stats, "FINAL SCORE", 0.74f, 0.95f, 18, Palette.Muted, true);
            Label(stats, run.Score.ToString("D4"), 0.43f, 0.77f, 58, Palette.Cyan, true);
            Label(stats, $"DESTROYED  {run.Destroyed}    /    SURVIVED  {TimeSpan.FromSeconds(run.Elapsed):mm\\:ss}",
                0.24f, 0.43f, 18, Palette.White);
            Label(stats, $"BEST SCORE   {settings.HighScore:D4}", 0.06f, 0.24f, 19, Palette.Muted);
            MenuButton(panel, "Retry", 0.301f, retry, true);
            MenuButton(panel, "Main Menu", 0.211f, home);
        }

        public void Learn(Action back, int selected = 0)
        {
            var panel = Page("Learn");
            Heading(panel, "Learn", "Browse the alphabet and the game's word bank.");
            string[] filters = { "A–Z", "Easy", "Medium", "Hard" };
            for (int i = 0; i < filters.Length; i++)
            {
                int filter = i;
                float x = 0.07f + i * 0.218f;
                ui.Button(Region(panel, filters[i], x, 0.671f, x + 0.207f, 0.741f), filters[i],
                    () => Learn(back, filter), selected == i, 19);
            }
            learningAlphabet = selected == 0;
            entries = learningAlphabet ? words.Alphabet : words.Words((WordTier)(selected - 1));
            entryIndex = 0;
            var card = Region(panel, "Learning entry", 0.07f, 0.321f, 0.93f, 0.642f);
            DefenseUI.Image(card, Palette.Panel);
            entryText = Label(card, "", 0.765f, 0.995f, 46, Palette.White, true);
            entryCount = Label(card, "", 0.015f, 0.14f, 20, Palette.Cyan);
            var viewport = Region(card, "Reference viewport", 0.045f, 0.145f, 0.955f, 0.76f);
            var replay = Region(panel, "Replay video", 0.13f, 0.252f, 0.87f, 0.307f);
            CreateReferencePlayer(viewport, replay);
            var previous = ui.Button(Region(panel, "Previous", 0.07f, 0.163f, 0.47f, 0.234f), "Previous", () => Browse(-1));
            var next = ui.Button(Region(panel, "Next", 0.53f, 0.163f, 0.93f, 0.234f), "Next", () => Browse(1));
            previous.interactable = next.interactable = entries.Count > 1;
            Browse(0);
            MenuButton(panel, "Back", 0.073f, back);
        }

        private void CreateReferencePlayer(RectTransform viewport, RectTransform replay)
        {
            var message = ui.Fit(DefenseUI.Fill(viewport, "Reference status"), "", 21, Palette.Muted);
            var button = ui.Button(replay, "Replay video", () => learningReference.Play(), size: 21);
            learningReference = new LearningReferencePlayer(viewport, message, button);
        }

        public void Settings(Action back, Action audioChanged)
        {
            var panel = Page("Settings");
            Heading(panel, "Settings", "Choose a pace that gives you time to sign.");
            SettingsRow(panel, "Sound effects", () => settings.Sound, value => settings.Sound = value,
                0.656f, audioChanged);
            SettingsRow(panel, "Music", () => settings.Music, value => settings.Music = value, 0.553f, audioChanged);
            Label(panel, "DIFFICULTY", 0.453f, 0.517f, 17, Palette.Cyan, true);
            foreach (DifficultyLevel level in Enum.GetValues(typeof(DifficultyLevel)))
            {
                float x = 0.085f + (int)level * 0.28f;
                ui.Button(Region(panel, level.ToString(), x, 0.374f, x + 0.27f, 0.445f), level.ToString(), () =>
                {
                    settings.Difficulty = level;
                    Settings(back, audioChanged);
                }, settings.Difficulty == level, 20);
            }
            MenuButton(panel, "Reset high score", 0.250f, () =>
            {
                var confirm = Page("Confirm reset");
                Heading(confirm, "Reset high score?", "This clears the best score saved on this device.");
                MenuButton(confirm, "Reset score", 0.535f, () =>
                {
                    settings.ResetHighScore();
                    Settings(back, audioChanged);
                }, true);
                MenuButton(confirm, "Cancel", 0.442f, () => Settings(back, audioChanged));
            });
            MenuButton(panel, "Back", 0.145f, back);
        }

        private void SettingsRow(RectTransform parent, string title, Func<bool> read, Action<bool> write,
            float y, Action changed)
        {
            var row = Region(parent, title, 0.085f, y, 0.915f, y + 0.082f);
            DefenseUI.Image(row, Palette.Panel);
            ui.Text(Region(row, "Name", 0.055f, 0, 0.66f, 1), title, 25, Palette.White, TextAlignmentOptions.MidlineLeft, true);
            TMP_Text label = null;
            var button = ui.Button(Region(row, "Toggle", 0.68f, 0.14f, 0.967f, 0.86f), read() ? "On" : "Off",
                () =>
                {
                    write(!read());
                    label.text = read() ? "On" : "Off";
                    changed();
                }, size: 20);
            label = button.GetComponentInChildren<TMP_Text>();
        }

        private RectTransform Page(string name, bool overlay = false)
        {
            Clear();
            current = DefenseUI.Fill(root, name);
            fade = current.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0;
            if (overlay)
            {
                var shield = DefenseUI.Image(current, new Color(Palette.Space.r, Palette.Space.g, Palette.Space.b, 0.96f));
                shield.raycastTarget = true;
            }
            return current;
        }

        private void Heading(RectTransform panel, string title, string detail)
        {
            Label(panel, title, 0.768f, 0.873f, 53, Palette.White, true);
            Label(panel, detail, 0.726f, 0.773f, 20, Palette.Muted);
        }

        private TMP_Text Label(RectTransform panel, string text, float bottom, float top, float size, Color color,
            bool bold = false) => ui.Fit(Region(panel, text.Length == 0 ? "Value" : text, 0.06f, bottom, 0.94f, top),
                text, size, color, bold);

        private void MenuButton(RectTransform panel, string label, float y, Action action, bool primary = false) =>
            ui.Button(Region(panel, label, 0.13f, y, 0.87f, y + 0.071f), label, action, primary, 26);

        private void ModeCard(RectTransform parent, string label, string detail, float y, Action action, bool primary)
        {
            var card = Region(parent, label + " card", 0.07f, y, 0.93f, y + 0.149f);
            DefenseUI.Image(card, Palette.Panel);
            ui.Button(Region(card, label, 0.045f, 0.49f, 0.955f, 0.91f), label, action, primary, 28);
            Label(card, detail, 0.07f, 0.47f, 20, Palette.Muted);
        }

        private void Browse(int step)
        {
            if (entries.Count == 0)
            {
                entryText.text = "No entries";
                entryCount.text = "";
                learningReference.Show(null, learningAlphabet);
                return;
            }
            entryIndex = (entryIndex + step + entries.Count) % entries.Count;
            entryText.text = entries[entryIndex]?.Text ?? "";
            entryCount.text = $"{entryIndex + 1} / {entries.Count}";
            learningReference.Show(entries[entryIndex], learningAlphabet);
        }
    }
}
