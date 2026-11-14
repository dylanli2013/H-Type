using System;
using System.Collections.Generic;
using Gtk.Unity;
using UnityEngine;

namespace ASLSpaceDefense
{
    internal sealed class PopSignInputProvider : ISignInputProvider
    {
        private const string GalleryId = "pop";
        private const string GalleryPrefix = GalleryId + ":";
        private static readonly HashSet<string> SupportedWords = new(StringComparer.Ordinal)
        {
            "CAT", "DOG", "SUN", "RED", "HAT", "YES", "NO", "BYE",
            "WATER", "HOME", "HAPPY", "GREEN", "FRIEND", "TEACHER",
            "HELICOPTER", "ELEPHANT", "BUTTERFLY", "DINOSAUR"
        };

        private readonly SignRecognizer recognizer;
        private bool listening;

        public static bool PlatformSupported =>
            Application.platform is RuntimePlatform.WindowsEditor or RuntimePlatform.Android;

        public static bool SupportsWord(string word) => SupportedWords.Contains(word);

        public event Action<string> OnSignRecognized;

        public PopSignInputProvider(SignRecognizer recognizer, IEnumerable<string> vocabulary)
        {
            this.recognizer = recognizer;
            recognizer.Galleries = new[] { GalleryId };
            var labels = new List<string>();
            foreach (string word in vocabulary)
                labels.Add(GalleryPrefix + word.ToLowerInvariant());
            recognizer.Focus(labels.ToArray());
        }

        public void StartListening()
        {
            if (listening) return;
            listening = true;
            recognizer.Recognized.AddListener(OnRecognition);
            recognizer.gameObject.SetActive(true);
        }

        public void StopListening()
        {
            if (!listening) return;
            listening = false;
            if (recognizer == null) return;
            recognizer.Recognized.RemoveListener(OnRecognition);
            ClearBuffer();
            recognizer.gameObject.SetActive(false);
        }

        private void OnRecognition(string label, float score)
        {
            if (!listening) return;
            if (string.IsNullOrWhiteSpace(label) ||
                string.Equals(label.Trim(), SignRecognition.NoSign, StringComparison.OrdinalIgnoreCase))
            {
                LogRecognition(label, score, "ignored (no sign)");
                return;
            }
            string sign = label.Trim();
            if (sign.StartsWith(GalleryPrefix, StringComparison.OrdinalIgnoreCase))
                sign = sign.Substring(GalleryPrefix.Length);
            sign = sign.ToUpperInvariant();
            if (!SupportsWord(sign))
            {
                LogRecognition(label, score, "ignored (unsupported sign)");
                return;
            }
            LogRecognition(label, score, $"sent to game as {sign}");
            ClearBuffer();
            OnSignRecognized?.Invoke(sign);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void LogRecognition(string label, float score, string result)
        {
            string rawLabel = label == null ? "<null>" : $"\"{label}\"";
            Debug.Log(FormattableString.Invariant(
                $"[H-Type ASL] Raw label: {rawLabel} | Match score: {score:F3} | {result}"), recognizer);
        }

        private void ClearBuffer()
        {
            try
            {
                recognizer.Clear();
            }
            catch (Agnostic.AgnosticException error)
            {
                Debug.LogWarning($"SLRGTk could not clear the sign buffer: {error.Message}", recognizer);
            }
        }
    }
}
