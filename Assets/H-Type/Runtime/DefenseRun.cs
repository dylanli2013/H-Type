using System;
using System.Collections.Generic;
using UnityEngine;

namespace ASLSpaceDefense
{
    public enum GameMode { Fingerspelling, Vocabulary }
    public enum SignOutcome { Ignored, Incorrect, Letter, Completed }

    public sealed class Enemy
    {
        public string Word { get; }
        public float Lane { get; }
        public float Distance { get; internal set; }
        public int Progress { get; internal set; }
        internal float SpeedFactor { get; }

        internal Enemy(string word, float lane, float distance, float speedFactor)
        {
            Word = word;
            Lane = lane;
            Distance = distance;
            SpeedFactor = speedFactor;
        }
    }

    public sealed class DefenseRun
    {
        public const float ApproachDistance = 12f;

        private readonly WordBank words;
        private readonly DifficultySettings difficulty;
        private readonly DifficultyLevel level;
        private readonly List<Enemy> enemies = new();
        private readonly List<string> candidates = new();
        private float spawnTimer = 0.7f;

        public GameMode Mode { get; }
        public IReadOnlyList<Enemy> Enemies => enemies;
        public Enemy Target { get; private set; }
        public bool Ended { get; private set; }
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int Destroyed { get; private set; }
        public float Elapsed { get; private set; }
        public DifficultyStep CurrentDifficulty => difficulty.At(Elapsed, level);
        public event Action<Enemy> Spawned;
        public event Action<Enemy> Defeated;
        public event Action Breached;

        public DefenseRun(GameMode mode, WordBank words, DifficultySettings difficulty, DifficultyLevel level)
        {
            Mode = mode;
            this.words = words;
            this.difficulty = difficulty;
            this.level = level;
        }

        public void Advance(float deltaTime)
        {
            if (Ended || deltaTime <= 0f) return;
            Elapsed += deltaTime;
            var step = CurrentDifficulty;
            foreach (var enemy in enemies)
            {
                enemy.Distance -= deltaTime * step.Speed * enemy.SpeedFactor;
                if (enemy.Distance <= 0f)
                {
                    enemy.Distance = 0f;
                    Ended = true;
                    Target = null;
                    Breached?.Invoke();
                    return;
                }
            }

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f && enemies.Count < step.Capacity)
                spawnTimer = TrySpawn(step) ? step.SpawnInterval : 0.3f;
        }

        public SignOutcome Recognize(string input)
        {
            if (Ended || string.IsNullOrWhiteSpace(input)) return SignOutcome.Ignored;
            string sign = input.Trim().ToUpperInvariant();
            if (Mode == GameMode.Vocabulary)
            {
                var match = Closest(sign, true);
                if (match == null) return Miss();
                Complete(match);
                return SignOutcome.Completed;
            }

            if (sign.Length != 1) return Miss();
            var target = Target ?? Closest(sign, false);
            if (target == null || target.Word[target.Progress] != sign[0]) return Miss();
            Target = target;
            target.Progress++;
            Score += 10;
            if (target.Progress < target.Word.Length) return SignOutcome.Letter;
            Complete(target);
            return SignOutcome.Completed;
        }

        private Enemy Closest(string sign, bool wholeWord)
        {
            Enemy closest = null;
            foreach (var enemy in enemies)
            {
                bool matches = wholeWord ? enemy.Word == sign : enemy.Word[0] == sign[0];
                if (matches && (closest == null || enemy.Distance < closest.Distance))
                    closest = enemy;
            }
            return closest;
        }

        private SignOutcome Miss()
        {
            Combo = 0;
            return SignOutcome.Incorrect;
        }

        private void Complete(Enemy enemy)
        {
            enemy.Progress = enemy.Word.Length;
            enemies.Remove(enemy);
            Target = null;
            Combo++;
            Destroyed++;
            Score += 50;
            Defeated?.Invoke(enemy);
        }

        private bool TrySpawn(DifficultyStep step)
        {
            float roll = UnityEngine.Random.value;
            WordTier tier = roll < step.HardChance ? WordTier.Hard :
                roll < step.HardChance + step.MediumChance ? WordTier.Medium : WordTier.Easy;
            string word = ChooseWord(tier, false) ?? ChooseWord(WordTier.Easy, false) ??
                ChooseWord(WordTier.Medium, false) ?? ChooseWord(WordTier.Hard, false) ??
                ChooseWord(tier, true) ?? ChooseWord(WordTier.Easy, true) ??
                ChooseWord(WordTier.Medium, true) ?? ChooseWord(WordTier.Hard, true);
            if (word == null) return false;

            int startLane = UnityEngine.Random.Range(0, 3);
            for (int offset = 0; offset < 3; offset++)
            {
                float lane = 0.17f + ((startLane + offset) % 3) * 0.33f;
                bool occupied = enemies.Exists(enemy =>
                    Mathf.Abs(enemy.Lane - lane) < 0.2f && enemy.Distance > ApproachDistance - 2.5f);
                if (occupied) continue;
                var spawn = new Enemy(word, lane, ApproachDistance, UnityEngine.Random.Range(0.93f, 1.07f));
                enemies.Add(spawn);
                Spawned?.Invoke(spawn);
                return true;
            }
            return false;
        }

        private string ChooseWord(WordTier tier, bool allowActive)
        {
            candidates.Clear();
            foreach (var entry in words.Words(tier))
            {
                string word = entry?.Text;
                if (WordBank.IsPlayable(word) && !candidates.Contains(word) &&
                    (allowActive || !enemies.Exists(enemy => enemy.Word == word)))
                    candidates.Add(word);
            }
            return candidates.Count == 0 ? null : candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }
    }
}
