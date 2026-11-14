using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ASLSpaceDefense.Tests
{
    public sealed class DefenseRunTests
    {
        private WordBank words;
        private DifficultySettings difficulty;
        private Random.State previousRandom;

        [SetUp]
        public void SetUp()
        {
            previousRandom = Random.state;
            Random.InitState(742);
            words = ScriptableObject.CreateInstance<WordBank>();
            difficulty = ScriptableObject.CreateInstance<DifficultySettings>();
        }

        [TearDown]
        public void TearDown()
        {
            Random.state = previousRandom;
            Object.DestroyImmediate(words);
            Object.DestroyImmediate(difficulty);
        }

        [Test]
        public void ASLDefense_FingerspellingLocksClosestAndIgnoresWrongLetters()
        {
            RestrictTo("CAT", "COW");
            var run = NewRun(GameMode.Fingerspelling);
            run.Advance(0.8f);
            run.Advance(4.1f);
            Assert.That(run.Enemies.Count, Is.EqualTo(2));
            Assert.That(run.Enemies.Select(enemy => enemy.Word).Distinct().Count(), Is.EqualTo(2));
            var closest = run.Enemies.OrderBy(enemy => enemy.Distance).First();

            Assert.That(run.Recognize("c"), Is.EqualTo(SignOutcome.Letter));
            Assert.That(run.Target, Is.SameAs(closest));
            Assert.That(run.Recognize("X"), Is.EqualTo(SignOutcome.Incorrect));
            Assert.That(closest.Progress, Is.EqualTo(1));
            Assert.That(run.Score, Is.EqualTo(10));
            Assert.That(run.Target, Is.SameAs(closest));
            run.Recognize(closest.Word[1].ToString());
            Assert.That(run.Recognize(closest.Word[2].ToString()), Is.EqualTo(SignOutcome.Completed));
            Assert.That(run.Target, Is.Null);
            Assert.That(run.Score, Is.EqualTo(80));
            Assert.That(run.Combo, Is.EqualTo(1));
            Assert.That(run.Destroyed, Is.EqualTo(1));
            Assert.That(run.Recognize("C"), Is.EqualTo(SignOutcome.Letter));
            Assert.That(run.Target, Is.Not.SameAs(closest));
            Assert.That(run.Recognize("X"), Is.EqualTo(SignOutcome.Incorrect));
            Assert.That(run.Combo, Is.Zero);
        }

        [Test]
        public void ASLDefense_VocabularyCompletesLowestMatchingEnemy()
        {
            RestrictTo("CAT");
            var run = NewRun(GameMode.Vocabulary);
            run.Advance(0.8f);
            run.Advance(4.1f);
            Assert.That(run.Enemies.Count, Is.EqualTo(2));
            var closest = run.Enemies.OrderBy(enemy => enemy.Distance).First();
            Assert.That(run.Recognize("C"), Is.EqualTo(SignOutcome.Incorrect));
            Assert.That(run.Recognize(" cat "), Is.EqualTo(SignOutcome.Completed));
            Assert.That(run.Enemies.Contains(closest), Is.False);
            Assert.That(run.Score, Is.EqualTo(50));
        }

        [Test]
        public void ASLDefense_MovementAndBreachStopTheRun()
        {
            var run = NewRun(GameMode.Fingerspelling);
            run.Advance(0.8f);
            var enemy = run.Enemies[0];
            float before = enemy.Distance;
            run.Advance(1);
            Assert.That(enemy.Distance, Is.LessThan(before));
            for (int i = 0; i < 300 && !run.Ended; i++) run.Advance(0.1f);
            Assert.That(run.Ended, Is.True);
            Assert.That(enemy.Distance, Is.Zero);
            Assert.That(run.Recognize(enemy.Word[0].ToString()), Is.EqualTo(SignOutcome.Ignored));
            float elapsed = run.Elapsed;
            run.Advance(1);
            Assert.That(run.Elapsed, Is.EqualTo(elapsed));
        }

        [Test]
        public void ASLDefense_DifficultyIncreasesPaceCapacityAndVocabulary()
        {
            var first = difficulty.At(0, DifficultyLevel.Normal);
            var later = difficulty.At(100, DifficultyLevel.Normal);
            Assert.That(later.Speed, Is.GreaterThan(first.Speed));
            Assert.That(later.SpawnInterval, Is.LessThan(first.SpawnInterval));
            Assert.That(later.Capacity, Is.GreaterThan(first.Capacity));
            Assert.That(later.MediumChance, Is.GreaterThan(first.MediumChance));
            Assert.That(later.HardChance, Is.GreaterThan(first.HardChance));
            Assert.That(difficulty.At(10000, DifficultyLevel.Hard).SpawnInterval, Is.GreaterThanOrEqualTo(1.5f));
            Assert.That(difficulty.At(0, DifficultyLevel.Easy).Speed, Is.LessThan(first.Speed));
        }

        [Test]
        public void ASLDefense_BestScorePersistsAndResetClearsIt()
        {
            string prefix = "ASLDefenseTest." + System.Guid.NewGuid() + ".";
            try
            {
                var settings = new GameSettings(prefix);
                settings.RecordScore(80);
                settings.RecordScore(30);
                Assert.That(new GameSettings(prefix).HighScore, Is.EqualTo(80));
                settings.ResetHighScore();
                Assert.That(new GameSettings(prefix).HighScore, Is.Zero);
            }
            finally
            {
                PlayerPrefs.DeleteKey(prefix + "HighScore");
                PlayerPrefs.Save();
            }
        }

        private DefenseRun NewRun(GameMode mode) => new(mode, words, difficulty, DifficultyLevel.Normal);

        private void RestrictTo(params string[] entries)
        {
            var bank = new SerializedObject(words);
            var easy = bank.FindProperty("easy");
            easy.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
                easy.GetArrayElementAtIndex(i).FindPropertyRelative("text").stringValue = entries[i];
            bank.FindProperty("medium").arraySize = 0;
            bank.FindProperty("hard").arraySize = 0;
            bank.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
