using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Video;

namespace ASLSpaceDefense
{
    public enum WordTier { Easy, Medium, Hard }

    [Serializable]
    public sealed class LearningEntry
    {
        [SerializeField] private string text;
        [SerializeField] private Sprite referenceImage;
        [SerializeField] private VideoClip referenceVideo;

        public string Text => text?.Trim().ToUpperInvariant() ?? string.Empty;
        public Sprite ReferenceImage => referenceImage;
        public VideoClip ReferenceVideo => referenceVideo;

        public LearningEntry(string text) => this.text = text;
    }

    [CreateAssetMenu(menuName = "ASL Space Defense/Word Bank")]
    public sealed class WordBank : ScriptableObject
    {
        [SerializeField] private LearningEntry[] alphabet = Entries("ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray());
        [SerializeField] private LearningEntry[] easy = Entries("CAT DOG SUN RED HAT YES NO BYE".Split(' '));
        [SerializeField] private LearningEntry[] medium = Entries("WATER HOME HAPPY GREEN FRIEND TEACHER".Split(' '));
        [SerializeField] private LearningEntry[] hard = Entries("HELICOPTER ELEPHANT BUTTERFLY DINOSAUR".Split(' '));

        public IReadOnlyList<LearningEntry> Alphabet => alphabet;
        public IEnumerable<LearningEntry> Vocabulary => easy.Concat(medium).Concat(hard);
        public IReadOnlyList<LearningEntry> Words(WordTier tier) => tier switch
        {
            WordTier.Hard => hard,
            WordTier.Medium => medium,
            _ => easy
        };

        public static bool IsPlayable(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (char letter in text)
                if (letter < 'A' || letter > 'Z') return false;
            return true;
        }

        private static LearningEntry[] Entries(char[] letters) =>
            Array.ConvertAll(letters, letter => new LearningEntry(letter.ToString()));

        private static LearningEntry[] Entries(string[] words) =>
            Array.ConvertAll(words, word => new LearningEntry(word));
    }
}
