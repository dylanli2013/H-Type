using UnityEngine;

namespace ASLSpaceDefense
{
    public enum DifficultyLevel { Easy, Normal, Hard }

    [CreateAssetMenu(menuName = "ASL Space Defense/Difficulty Settings")]
    public sealed class DifficultySettings : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float startingSpeed = 0.6f;
        [SerializeField, Min(0.5f)] private float startingSpawnInterval = 4f;
        [SerializeField, Min(0.5f)] private float minimumSpawnInterval = 1.5f;
        [SerializeField, Min(1)] private float secondsPerStage = 30f;
        [SerializeField, Range(0f, 1f)] private float speedIncreasePerStage = 0.12f;
        [SerializeField, Min(0f)] private float spawnReductionPerStage = 0.35f;
        [SerializeField, Range(1, 8)] private int startingEnemies = 3;
        [SerializeField, Range(1, 8)] private int maximumEnemies = 8;
        [SerializeField, Range(1, 10)] private int maximumStage = 8;
        [SerializeField, Range(0.25f, 2f)] private float easyMultiplier = 0.78f;
        [SerializeField, Range(0.25f, 2f)] private float hardMultiplier = 1.22f;

        public DifficultyStep At(float elapsed, DifficultyLevel level) =>
            AtStage(Mathf.FloorToInt(elapsed / secondsPerStage), level);

        internal DifficultyStep AtStage(int completedStages, DifficultyLevel level)
        {
            int stage = Mathf.Clamp(completedStages, 0, maximumStage - 1);
            float pace = level switch
            {
                DifficultyLevel.Easy => easyMultiplier,
                DifficultyLevel.Hard => hardMultiplier,
                _ => 1f
            };
            int vocabularyStage = stage + (level == DifficultyLevel.Hard ? 1 : 0);
            float medium = Mathf.Clamp01(0.22f * vocabularyStage);
            float hard = Mathf.Clamp((vocabularyStage - 2) * 0.12f, 0f, 0.5f);
            return new DifficultyStep(
                stage + 1,
                startingSpeed * pace * (1f + stage * speedIncreasePerStage),
                Mathf.Max(minimumSpawnInterval, (startingSpawnInterval - stage * spawnReductionPerStage) / pace),
                Mathf.Min(maximumEnemies, startingEnemies + stage),
                medium,
                hard);
        }
    }

    public readonly struct DifficultyStep
    {
        public readonly int Stage;
        public readonly float Speed;
        public readonly float SpawnInterval;
        public readonly int Capacity;
        public readonly float MediumChance;
        public readonly float HardChance;

        public DifficultyStep(int stage, float speed, float spawnInterval, int capacity, float mediumChance, float hardChance)
        {
            Stage = stage;
            Speed = speed;
            SpawnInterval = spawnInterval;
            Capacity = capacity;
            MediumChance = mediumChance;
            HardChance = hardChance;
        }
    }
}
