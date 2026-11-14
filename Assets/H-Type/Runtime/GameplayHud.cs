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
        private readonly UnityEngine.UI.Button watchSign;
        private readonly List<string> words = new();
        private readonly WordBank bank;
        private readonly RectTransform controls;
        private readonly DefenseUI ui;
        private readonly Action<string> submit;
        private readonly bool usesCamera;
        private readonly (UnityEngine.UI.Button Button, TMP_Text Label)[] options =
            new (UnityEngine.UI.Button, TMP_Text)[8];
        private float missTime;
        private int previousScore = -1;
        private int previousStage = -1;
        private int previousCombo = -1;
        private string previousStatus;

        public RectTransform Field { get; }
        public RectTransform CameraTray { get; }

        public GameplayHud(RectTransform root, DefenseUI ui, GameMode mode, WordBank bank,
            Action<string> submit, Action pause, Action showReference, bool usesCamera)
        {
            this.ui = ui;
            this.submit = submit;
            this.bank = bank;
            this.usesCamera = usesCamera;
            float tray = submit != null || usesCamera ? 0.245f : 0.035f;
            var header = Region(root, "HUD", 0, 0.896f, 1, 1);
            DefenseUI.Image(header, Palette.Panel);
            ui.Text(Region(header, "Score title", 0.065f, 0.54f, 0.38f, 0.91f), "SCORE", 15, Palette.Muted,
                TextAlignmentOptions.MidlineLeft, true);
            score = ui.Text(Region(header, "Score", 0.065f, 0.08f, 0.41f, 0.60f), "0000", 36, Palette.White,
                TextAlignmentOptions.MidlineLeft, true);
            if (mode == GameMode.Vocabulary)
            {
                watchSign = ui.Button(Region(header, "Watch sign", 0.38f, 0.21f, 0.705f, 0.79f),
                    "Watch sign", showReference, primary: true, size: 19);
                watchSign.interactable = false;
            }
            else
            {
                stage = ui.Text(Region(header, "Stage and combo", 0.38f, 0.12f, 0.70f, 0.87f), "", 17, Palette.Cyan,
                    TextAlignmentOptions.Center, true);
            }
            ui.Button(Region(header, "Pause", 0.735f, 0.21f, 0.955f, 0.79f), "Pause", pause, size: 19);
            Field = Region(root, "Playfield", 0, tray + 0.044f, 1, 0.896f);
            status = ui.Fit(Region(root, "Input feedback", 0.05f, tray, 0.95f, tray + 0.044f), "", 17, Palette.Muted);
            if (usesCamera)
            {
                CameraTray = Region(root, "Camera tray", 0, 0, 1, tray);
                DefenseUI.Image(CameraTray, Palette.Panel);
                return;
            }
            if (submit == null) return;

            var deck = Region(root, "Mock input tray", 0, 0, 1, tray);
            DefenseUI.Image(deck, Palette.Panel);
            DefenseUI.Image(Region(deck, "Top border", 0, 0.994f, 1, 1), Palette.Line);
            inputCaption = ui.Text(Region(deck, "Input mode", 0.06f, 0.765f, 0.94f, 0.97f),
                "TOUCH INPUT  /  WORDS",
                15, Palette.Cyan, TextAlignmentOptions.MidlineLeft, true);
            controls = Region(deck, "Controls", 0.045f, 0.09f, 0.955f, 0.77f);
            CreateWordButtons();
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
            if (stage != null && (previousStage != wave || previousCombo != run.Combo))
            {
                previousStage = wave;
                previousCombo = run.Combo;
                stage.text = $"WAVE {wave:00}\nCOMBO {run.Combo:00}";
            }

            missTime = Mathf.Max(0, missTime - deltaTime);
            bool missed = missTime > 0;
            string prompt = run.Enemies.Count == 0 ? "Waiting for a ship" :
                usesCamera ? "Sign a word, then tap the camera preview" : "Tap a word shown under a ship";
            string feedback = missed ? "Try a different sign" : prompt;
            if (previousStatus == feedback) return;
            previousStatus = feedback;
            status.color = missed ? Palette.Red : Palette.Muted;
            status.text = feedback;
        }

        public void RefreshWords(DefenseRun run)
        {
            if (watchSign != null) watchSign.interactable = run.PracticeTarget != null;
            if (submit == null) return;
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
            inputCaption.text = ready ? "TOUCH INPUT  /  WORDS" : "TOUCH INPUT  /  WAITING FOR SHIPS";
            for (int i = 0; i < options.Length; i++)
            {
                bool visible = ready && i < words.Count;
                options[i].Button.gameObject.SetActive(visible);
                if (visible) options[i].Label.text = words[i];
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
