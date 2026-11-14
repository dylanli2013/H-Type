using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ASLSpaceDefense.Tests
{
    public sealed class DefenseSceneTests
    {
        private const string HighScore = "ASLSpaceDefense.HighScore";
        private int? savedScore;
        private float timeScale;

        [UnitySetUp]
        public IEnumerator Load()
        {
            savedScore = PlayerPrefs.HasKey(HighScore) ? PlayerPrefs.GetInt(HighScore) : null;
            PlayerPrefs.DeleteKey(HighScore);
            timeScale = Time.timeScale;
            yield return SceneManager.LoadSceneAsync("ASL Space Defense", LoadSceneMode.Single);
            yield return Until(() => GameObject.Find("Main Menu") != null);
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.timeScale = timeScale;
            if (savedScore.HasValue) PlayerPrefs.SetInt(HighScore, savedScore.Value);
            else PlayerPrefs.DeleteKey(HighScore);
            PlayerPrefs.Save();
            yield return null;
        }

        [UnityTest]
        public IEnumerator ASLDefense_FingerspellingPauseCombatBreachAndRetry()
        {
            Assert.That(EventSystem.current, Is.Not.Null);
            yield return Tap("Play");
            yield return Tap("Fingerspelling");
            yield return Until(() => Enemy() != null);
            var enemy = Enemy();
            var initial = enemy.Rect.anchorMin;
            yield return new WaitForSeconds(0.25f);
            Assert.That(enemy.Rect.anchorMin.y, Is.LessThan(initial.y));

            yield return Tap("Pause");
            var paused = enemy.Rect.anchorMin;
            yield return new WaitForSeconds(0.30f);
            Assert.That(enemy.Rect.anchorMin, Is.EqualTo(paused));
            yield return Tap("Resume");

            string word = enemy.name;
            string wrong = word[0] == 'Z' ? "X" : "Z";
            yield return Tap(wrong);
            yield return null;
            Assert.That(Label("Score"), Is.EqualTo("0000"));
            yield return Tap(word[0].ToString());
            yield return null;
            StringAssert.Contains("<color=", enemy.GetComponentInChildren<TMP_Text>().text);
            Assert.That(Label("Score"), Is.EqualTo("0010"));
            foreach (char letter in word.Skip(1)) yield return Tap(letter.ToString());
            var laser = GameObject.Find("Laser");
            Assert.That(laser, Is.Not.Null);
            Vector2 launch = ((RectTransform)laser.transform).anchorMin;
            yield return new WaitForSeconds(0.09f);
            Assert.That(((RectTransform)laser.transform).anchorMin.y, Is.GreaterThan(launch.y));
            yield return Until(() => enemy == null);
            Assert.That(Label("Score"), Is.EqualTo((50 + 10 * word.Length).ToString("D4")));

            yield return Tap("Pause");
            yield return Tap("Restart");
            Assert.That(Label("Score"), Is.EqualTo("0000"));
            Time.timeScale = 12;
            yield return Until(() => GameObject.Find("Game Over") != null, 8f);
            Assert.That(new GameSettings().HighScore, Is.EqualTo(50 + 10 * word.Length));
            Time.timeScale = 1;
            yield return Tap("Retry");
            Assert.That(GameObject.Find("Gameplay"), Is.Not.Null);
            Assert.That(GameObject.Find("Game Over"), Is.Null);
            Debug.Log("ASL Defense smoke: fingerspelling, laser travel, pause, restart, breach and retry verified.");
        }

        [UnityTest]
        public IEnumerator ASLDefense_VocabularyAndLearningUseTheSceneData()
        {
            yield return Tap("Learn");
            Assert.That(Label("Learning entry/Value"), Is.EqualTo("A"));
            yield return Tap("Next");
            Assert.That(Label("Learning entry/Value"), Is.EqualTo("B"));
            yield return Tap("Hard");
            Assert.That(Label("Learning entry/Value"), Is.EqualTo("COMPUTER"));
            yield return Tap("Back");
            yield return Tap("Play");
            yield return Tap("Vocabulary Practice");
            yield return Until(() => Enemy() != null);
            var enemy = Enemy();
            var option = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Single(button => button.name.StartsWith("Word ") &&
                    button.GetComponentInChildren<TMP_Text>().text == enemy.name);
            yield return Tap(option.name);
            yield return Until(() => enemy == null);
            Assert.That(Label("Score"), Is.EqualTo("0050"));
            yield return Tap("Pause");
            yield return Tap("Main Menu");
            Assert.That(GameObject.Find("Main Menu"), Is.Not.Null);
            Debug.Log("ASL Defense smoke: alphabet, vocabulary filters, whole-word combat and return to menu verified.");
        }

        private static EnemyView Enemy() => UnityEngine.Object.FindAnyObjectByType<EnemyView>();

        private static string Label(string path) => GameObject.Find(path).GetComponent<TMP_Text>().text;

        private static IEnumerator Tap(string name)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            var button = ButtonNamed(name);
            var data = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, button.transform.position),
                button = PointerEventData.InputButton.Left
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Assert.That(hits.Count, Is.GreaterThan(0), $"No hit for {name}");
            Assert.That(ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject),
                Is.EqualTo(button.gameObject), $"Wrong hit for {name}");
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
        }

        private static Button ButtonNamed(string name) =>
            UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(button => button.name == name);

        private static IEnumerator Until(Func<bool> condition, float timeout = 4)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, "Expected scene state did not appear before timeout.");
        }
    }
}
