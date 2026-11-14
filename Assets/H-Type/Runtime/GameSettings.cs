using UnityEngine;

namespace ASLSpaceDefense
{
    public sealed class GameSettings
    {
        private readonly string prefix;

        public GameSettings(string prefix = "ASLSpaceDefense.") => this.prefix = prefix;

        public bool Sound
        {
            get => Read("Sound", 1) != 0;
            set => Write("Sound", value ? 1 : 0);
        }

        public bool Music
        {
            get => Read("Music", 1) != 0;
            set => Write("Music", value ? 1 : 0);
        }

        public DifficultyLevel Difficulty
        {
            get => (DifficultyLevel)Mathf.Clamp(Read("Difficulty", 1), 0, 2);
            set => Write("Difficulty", (int)value);
        }

        public int HighScore => Read("HighScore", 0);

        public void RecordScore(int score)
        {
            if (score > HighScore) Write("HighScore", score);
        }

        public void ResetHighScore() => Write("HighScore", 0);

        private int Read(string key, int fallback) => PlayerPrefs.GetInt(prefix + key, fallback);
        private void Write(string key, int value)
        {
            PlayerPrefs.SetInt(prefix + key, value);
            PlayerPrefs.Save();
        }
    }
}
