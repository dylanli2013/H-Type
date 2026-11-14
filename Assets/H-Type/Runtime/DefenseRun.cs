using System;
using System.Collections.Generic;
using UnityEngine;

namespace ASLSpaceDefense
{
    public enum GameMode { Arcade, Vocabulary }
    public enum SignOutcome { Ignored, Incorrect, Completed }

    public sealed class Enemy
    {
        public string Word { get; }
        public float Lane { get; }
        public float Distance { get; internal set; }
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
        private const float PracticeHoldDistance = 6f;
        private const float PracticeDescentSpeed = 3f;
        private const float PracticeSpawnDelay = 0.7f;

        private readonly WordBank words;
        private readonly DifficultySettings difficulty;
        private readonly DifficultyLevel level;
        private readonly Predicate<string> acceptsWord;
        private readonly List<Enemy> enemies = new();
        private readonly List<string> candidates = new();
        private float spawnTimer = 0.7f;

        public GameMode Mode { get; }
        public IReadOnlyList<Enemy> Enemies => enemies;
        public Enemy PracticeTarget => Mode == GameMode.Vocabulary && enemies.Count > 0 ? enemies[0] : null;
        public bool Ended { get; private set; }
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int Destroyed { get; private set; }
        public float Elapsed { get; private set; }
        public DifficultyStep CurrentDifficulty => Mode == GameMode.Vocabulary
            ? difficulty.AtStage(Destroyed / 5, level)
            : difficulty.At(Elapsed, level);
        public event Action<Enemy> Spawned;
        public event Action<Enemy> Defeated;
        public event Action Breached;

        public DefenseRun(GameMode mode, WordBank words, DifficultySettings difficulty, DifficultyLevel level,
            Predicate<string> acceptsWord = null)
        {
            Mode = mode;
            this.words = words;
            this.difficulty = difficulty;
            this.level = level;
            this.acceptsWord = acceptsWord;
        }

        public void Advance(float deltaTime)
        {
            if (Ended || deltaTime <= 0f) return;
            Elapsed += deltaTime;
            var step = CurrentDifficulty;
            if (Mode == GameMode.Vocabulary)
            {
                if (PracticeTarget is Enemy held)
                    held.Distance = Mathf.MoveTowards(held.Distance, PracticeHoldDistance, deltaTime * PracticeDescentSpeed);
                else
                {
                    spawnTimer -= deltaTime;
                    if (spawnTimer <= 0f && !TrySpawn(step)) spawnTimer = 0.3f;
                }
                return;
            }
            foreach (var enemy in enemies)
            {
                enemy.Distance -= deltaTime * step.Speed * enemy.SpeedFactor;
                if (enemy.Distance <= 0f)
                {
                    enemy.Distance = 0f;
                    Ended = true;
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
            if (Ended || enemies.Count == 0 || string.IsNullOrWhiteSpace(input)) return SignOutcome.Ignored;
            string sign = input.Trim().ToUpperInvariant();
            var target = ClosestMatching(sign);
            if (target == null)
            {
                Combo = 0;
                return SignOutcome.Incorrect;
            }
            Complete(target);
            return SignOutcome.Completed;
        }

        private Enemy ClosestMatching(string word)
        {
            Enemy closest = null;
            foreach (var enemy in enemies)
            {
                if (enemy.Word == word && (closest == null || enemy.Distance < closest.Distance))
                    closest = enemy;
            }
            return closest;
        }

        private void Complete(Enemy enemy)
        {
            enemies.Remove(enemy);
            Combo++;
            Destroyed++;
            Score += 50;
            if (Mode == GameMode.Vocabulary) spawnTimer = PracticeSpawnDelay;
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

            if (Mode == GameMode.Vocabulary)
            {
                Spawn(word, 0.5f, 1f);
                return true;
            }

            int startLane = UnityEngine.Random.Range(0, 3);
            for (int offset = 0; offset < 3; offset++)
            {
                float lane = 0.17f + ((startLane + offset) % 3) * 0.33f;
                bool occupied = enemies.Exists(enemy =>
                    Mathf.Abs(enemy.Lane - lane) < 0.2f && enemy.Distance > ApproachDistance - 2.5f);
                if (occupied) continue;
                Spawn(word, lane, UnityEngine.Random.Range(0.93f, 1.07f));
                return true;
            }
            return false;
        }

        private void Spawn(string word, float lane, float speedFactor)
        {
            var spawn = new Enemy(word, lane, ApproachDistance, speedFactor);
            enemies.Add(spawn);
            Spawned?.Invoke(spawn);
        }

        private string ChooseWord(WordTier tier, bool allowActive)
        {
            candidates.Clear();
            foreach (var entry in words.Words(tier))
            {
                string word = entry?.Text;
                if (WordBank.IsPlayable(word) && !candidates.Contains(word) &&
                    (acceptsWord == null || acceptsWord(word)) &&
                    (allowActive || !enemies.Exists(enemy => enemy.Word == word)))
                    candidates.Add(word);
            }
            return candidates.Count == 0 ? null : candidates[UnityEngine.Random.Range(0, candidates.Count)];
        }
    }
}
