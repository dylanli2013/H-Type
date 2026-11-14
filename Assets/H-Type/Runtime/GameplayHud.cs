using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ASLSpaceDefense
{
    internal sealed class GameplayHud
    {
        private readonly TextMeshProUGUI score;
        private readonly TextMeshProUGUI stage;
        private readonly TextMeshProUGUI status;
        private readonly TextMeshProUGUI inputCaption;
        private readonly List<string> words = new();
        private readonly WordBank bank;
        private readonly RectTransform controls;
        private readonly DefenseUI ui;
        private readonly Action<string> submit;
        private readonly (UnityEngine.UI.Button Button, TMP_Text Label)[] options =
            new (UnityEngine.UI.Button, TMP_Text)[8];
        private float missTime;
        private int previousScore = -1;
        private int previousStage = -1;
        private int previousCombo = -1;
        private Enemy previousTarget;
        private int previousProgress = -1;
        private bool previousMiss;

        public RectTransform Field { get; }

        public GameplayHud(RectTransform root, DefenseUI ui, GameMode mode, WordBank bank,
            Action<string> submit, Action pause)
        {
            this.ui = ui;
            this.submit = submit;
            this.bank = bank;
            float tray = submit == null ? 0.035f : 0.245f;
            var header = Region(root, "HUD", 0, 0.896f, 1, 1);
            DefenseUI.Image(header, Palette.Panel);
            ui.Text(Region(header, "Score title", 0.065f, 0.54f, 0.38f, 0.91f), "SCORE", 15, Palette.Muted,
                TextAlignmentOptions.MidlineLeft, true);
            score = ui.Text(Region(header, "Score", 0.065f, 0.08f, 0.41f, 0.60f), "0000", 36, Palette.White,
                TextAlignmentOptions.MidlineLeft, true);
            stage = ui.Text(Region(header, "Stage and combo", 0.38f, 0.12f, 0.70f, 0.87f), "", 17, Palette.Cyan,
                TextAlignmentOptions.Center, true);
            ui.Button(Region(header, "Pause", 0.735f, 0.21f, 0.955f, 0.79f), "Pause", pause, size: 19);
            Field = Region(root, "Playfield", 0, tray + 0.044f, 1, 0.896f);
            status = ui.Fit(Region(root, "Input feedback", 0.05f, tray, 0.95f, tray + 0.044f), "", 17, Palette.Muted);
            if (submit == null) return;

            var deck = Region(root, "Mock input tray", 0, 0, 1, tray);
            DefenseUI.Image(deck, Palette.Panel);
            DefenseUI.Image(Region(deck, "Top border", 0, 0.994f, 1, 1), Palette.Line);
            inputCaption = ui.Text(Region(deck, "Input mode", 0.06f, 0.765f, 0.94f, 0.97f),
                mode == GameMode.Fingerspelling ? "MOCK INPUT  /  LETTERS" : "MOCK INPUT  /  WORDS",
                15, Palette.Cyan, TextAlignmentOptions.MidlineLeft, true);
            controls = Region(deck, "Controls", 0.045f, 0.09f, 0.955f, 0.77f);
            if (mode == GameMode.Fingerspelling) CreateKeyboard();
            else CreateWordButtons();
        }

        public void Miss() => missTime = 0.45f;

        public void Update(DefenseRun run, float deltaTime)
        {
            if (previousScore != run.Score)
            {
                previousScore = run.Score;
                score.text = run.Score.ToString("D4");
            }
            int wave = run.CurrentDifficulty.Stage;
            if (previousStage != wave || previousCombo != run.Combo)
            {
                previousStage = wave;
                previousCombo = run.Combo;
                stage.text = $"WAVE {wave:00}\nCOMBO {run.Combo:00}";
            }

            missTime = Mathf.Max(0, missTime - deltaTime);
            bool missed = missTime > 0;
            int progress = run.Target?.Progress ?? 0;
            if (previousProgress == progress && previousTarget == run.Target && previousMiss == missed) return;
            previousProgress = progress;
            previousTarget = run.Target;
            previousMiss = missed;
            status.color = missed ? Palette.Red : Palette.Muted;
            string prompt = run.Mode == GameMode.Fingerspelling ?
                (run.Target == null ? "Match the first letter of a word" : $"Target locked  /  Next letter  {run.Target.Word[run.Target.Progress]}") :
                "Match a word on an approaching ship";
            status.text = missed ? "Try a different sign" : prompt;
        }

        public void RefreshWords(DefenseRun run)
        {
            if (submit == null || run.Mode != GameMode.Vocabulary) return;
            words.Clear();
            foreach (var enemy in run.Enemies)
                if (!words.Contains(enemy.Word)) words.Add(enemy.Word);

            // Fill the bank with decoys so the player still has to identify the word.
            foreach (WordTier tier in Enum.GetValues(typeof(WordTier)))
            {
                var entries = bank.Words(tier);
                if (entries.Count == 0) continue;
                int start = UnityEngine.Random.Range(0, entries.Count);
                for (int offset = 0; offset < entries.Count && words.Count < 4; offset++)
                {
                    string word = entries[(start + offset) % entries.Count]?.Text;
                    if (WordBank.IsPlayable(word) && !words.Contains(word)) words.Add(word);
                }
            }
            for (int i = words.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (words[i], words[j]) = (words[j], words[i]);
            }

            bool ready = run.Enemies.Count > 0;
            inputCaption.text = ready ? "MOCK INPUT  /  WORDS" : "MOCK INPUT  /  WAITING FOR TARGETS";
            for (int i = 0; i < options.Length; i++)
            {
                bool visible = ready && i < words.Count;
                options[i].Button.gameObject.SetActive(visible);
                if (visible) options[i].Label.text = words[i];
            }
        }

        private void CreateKeyboard()
        {
            string[] rows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
            for (int row = 0; row < rows.Length; row++)
            {
                string letters = rows[row];
                float inset = (10 - letters.Length) * 0.05f;
                for (int col = 0; col < letters.Length; col++)
                {
                    string sign = letters[col].ToString();
                    float x = inset + col * 0.1f;
                    float y = (2 - row) / 3f;
                    ui.Button(Region(controls, sign, x + 0.004f, y + 0.019f, x + 0.096f, y + 0.312f),
                        sign, () => submit(sign), size: 24);
                }
            }
        }

        private void CreateWordButtons()
        {
            for (int i = 0; i < options.Length; i++)
            {
                int slot = i;
                float x = (i % 4) * 0.25f;
                float y = (1 - i / 4) * 0.5f;
                var button = ui.Button(Region(controls, $"Word {i + 1}", x + 0.008f, y + 0.025f, x + 0.242f, y + 0.465f),
                    "", () => submit(words[slot]), size: 19);
                options[i] = (button, button.GetComponentInChildren<TMP_Text>());
            }
        }

        public static RectTransform Region(Transform parent, string name, float left, float bottom, float right, float top) =>
            DefenseUI.Rect(parent, name, new Vector2(left, bottom), new Vector2(right, top));
    }
}
