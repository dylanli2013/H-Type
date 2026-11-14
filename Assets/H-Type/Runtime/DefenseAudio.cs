using UnityEngine;

namespace ASLSpaceDefense
{
    internal sealed class DefenseAudio
    {
        private readonly AudioSource music;
        private readonly AudioSource sfx;
        private readonly AudioClip letter;
        private readonly AudioClip laser;
        private readonly AudioClip miss;
        private readonly AudioClip loss;
        private readonly GameSettings settings;

        public DefenseAudio(AudioSource music, AudioSource sfx, GameSettings settings)
        {
            this.music = music;
            this.sfx = sfx;
            this.settings = settings;
            letter = Sweep("Letter", 540, 810, 0.12f);
            laser = Sweep("Laser", 1080, 210, 0.24f);
            miss = Sweep("Miss", 180, 145, 0.11f);
            loss = Sweep("Breach", 330, 55, 0.48f);
            float[] roots = { 55, 65.406f, 49, 73.416f };
            music.clip = Make("Orbital loop", 8f, (time, _) =>
            {
                float beat = time % 2f;
                int bar = Mathf.Min(3, (int)(time / 2f));
                float root = roots[bar];
                float pad = Mathf.Pow(Mathf.Sin(Mathf.PI * beat / 2f), 2);
                float pulse = Mathf.Exp(-10f * (beat % 0.5f)) * Mathf.Min((beat % 0.5f) * 180f, 1f);
                return pad * (Mathf.Sin(2 * Mathf.PI * root * time) * 0.22f +
                    Mathf.Sin(2 * Mathf.PI * root * 1.5f * time) * 0.11f) +
                    pulse * Mathf.Sin(2 * Mathf.PI * root * 4f * time) * 0.12f;
            });
            music.loop = true;
            music.volume = 0.24f;
            sfx.volume = 0.55f;
            ApplySettings();
        }

        public void ApplySettings()
        {
            if (settings.Music && !music.isPlaying) music.Play();
            if (!settings.Music && music.isPlaying) music.Stop();
            sfx.mute = !settings.Sound;
        }

        public void Play(SignOutcome result)
        {
            if (result == SignOutcome.Letter) sfx.PlayOneShot(letter);
            if (result == SignOutcome.Completed) sfx.PlayOneShot(laser);
            if (result == SignOutcome.Incorrect) sfx.PlayOneShot(miss, 0.55f);
        }

        public void Breach() => sfx.PlayOneShot(loss);

        public void Dispose()
        {
            music.Stop();
            UnityEngine.Object.Destroy(music.clip);
            UnityEngine.Object.Destroy(letter);
            UnityEngine.Object.Destroy(laser);
            UnityEngine.Object.Destroy(miss);
            UnityEngine.Object.Destroy(loss);
        }

        private static AudioClip Sweep(string name, float start, float end, float duration) =>
            Make(name, duration, (time, normalized) =>
            {
                float phase = 2 * Mathf.PI * (start * time + (end - start) * time * normalized * 0.5f);
                return Mathf.Sin(phase) * Mathf.Min(time * 250f, 1f) * Mathf.Pow(1f - normalized, 2f) * 0.45f;
            });

        private static AudioClip Make(string name, float duration, System.Func<float, float, float> sample)
        {
            const int sampleRate = 22050;
            var samples = new float[Mathf.RoundToInt(sampleRate * duration)];
            for (int i = 0; i < samples.Length; i++) samples[i] = sample((float)i / sampleRate, (float)i / samples.Length);
            var clip = AudioClip.Create(name, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
