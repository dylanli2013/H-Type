using System;
using System.Collections.Generic;
using System.IO;
using Gtk.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ASLSpaceDefense
{
    internal sealed class LearningReferencePlayer
    {
        private const string PopSignListing = "Assets/MultiSign/references/pop/references.csv";
        private readonly RectTransform viewport;
        private readonly TMP_Text message;
        private readonly Button replay;
        private readonly Lazy<HashSet<string>> popSignWords = new(ReadPopSignCatalog);
        private VideoView popSign;
        private VideoPlayer localPlayer;
        private RawImage localImage;
        private AspectRatioFitter localFit;
        private LearningEntry entry;
        private bool alphabet;

        public LearningReferencePlayer(RectTransform viewport, TMP_Text message, Button replay)
        {
            this.viewport = viewport;
            this.message = message;
            this.replay = replay;
        }

        public void Show(LearningEntry selected, bool isAlphabet)
        {
            entry = selected;
            alphabet = isAlphabet;
            Play();
        }

        public void Stop()
        {
            if (popSign != null)
            {
                popSign.Stop();
                popSign.gameObject.SetActive(false);
            }
            if (localPlayer != null)
            {
                localPlayer.Stop();
                localPlayer.clip = null;
                localImage.texture = null;
                localImage.gameObject.SetActive(false);
            }
        }

        public void Play()
        {
            Stop();
            if (entry?.ReferenceVideo != null)
            {
                PlayLocal(entry.ReferenceVideo);
                return;
            }

            if (alphabet || string.IsNullOrWhiteSpace(entry?.Text))
            {
                SetMessage(alphabet ? "No fingerspelling video available" : "No reference video available");
                return;
            }

            if (Application.platform is not (RuntimePlatform.WindowsEditor or RuntimePlatform.WindowsPlayer or RuntimePlatform.Android))
            {
                SetMessage("PopSign video playback is unavailable on this platform");
                return;
            }

            if (!popSignWords.Value.Contains(entry.Text))
            {
                SetMessage("No PopSign video for this word");
                return;
            }

            try
            {
                if (popSign == null)
                {
                    var rect = VideoRect("PopSign video", 16f / 9f);
                    popSign = rect.gameObject.AddComponent<VideoView>();
                    popSign.raycastTarget = false;
                    popSign.Autoplay = Coretk.Proto.Toggle.On;
                    popSign.Loop = Coretk.Proto.Toggle.On;
                }
                popSign.gameObject.SetActive(true);
                popSign.Play("pop:" + entry.Text.ToLowerInvariant());
                SetMessage(string.Empty, true);
            }
            catch (Exception error) when (error is ArgumentException or InvalidOperationException or DllNotFoundException)
            {
                Stop();
                Debug.LogWarning($"Could not play the PopSign reference for {entry.Text}: {error.Message}");
                SetMessage("Could not play this reference video");
            }
        }

        private void PlayLocal(VideoClip clip)
        {
            if (localPlayer == null)
            {
                var rect = VideoRect("Assigned reference video", 16f / 9f);
                localFit = rect.GetComponent<AspectRatioFitter>();
                localImage = rect.gameObject.AddComponent<RawImage>();
                localImage.raycastTarget = false;
                localPlayer = rect.gameObject.AddComponent<VideoPlayer>();
                localPlayer.playOnAwake = false;
                localPlayer.isLooping = true;
                localPlayer.renderMode = VideoRenderMode.APIOnly;
                localPlayer.audioOutputMode = VideoAudioOutputMode.None;
                localPlayer.prepareCompleted += player =>
                {
                    localImage.texture = player.texture;
                    SetMessage(string.Empty, true);
                    player.Play();
                };
                localPlayer.errorReceived += (_, error) =>
                {
                    Stop();
                    Debug.LogWarning($"Could not play the assigned reference video: {error}");
                    SetMessage("Could not play this reference video");
                };
            }
            localFit.aspectRatio = clip.height > 0 ? (float)clip.width / clip.height : 16f / 9f;
            localImage.gameObject.SetActive(true);
            localPlayer.clip = clip;
            SetMessage("Loading reference video…");
            localPlayer.Prepare();
        }

        private RectTransform VideoRect(string name, float aspect)
        {
            var rect = DefenseUI.Fill(viewport, name);
            var fit = rect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = aspect;
            rect.gameObject.AddComponent<CanvasRenderer>();
            return rect;
        }

        private void SetMessage(string text, bool canReplay = false)
        {
            message.text = text;
            replay.interactable = canReplay;
        }

        private static HashSet<string> ReadPopSignCatalog()
        {
            var words = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using var assets = global::Assets.Assets.Open();
                using var rows = new StringReader(assets.Read(new global::Assets.Path { Path_ = PopSignListing })
                    .Contents_.ToStringUtf8());
                rows.ReadLine(); // The catalog header is sign,file,integrity.
                while (rows.ReadLine() is string row)
                {
                    int comma = row.IndexOf(',');
                    if (comma > 0) words.Add(row.Substring(0, comma).Trim());
                }
            }
            catch (Exception error) when (error is ArgumentException or InvalidOperationException or DllNotFoundException)
            {
                Debug.LogWarning($"Could not read the PopSign reference catalog: {error.Message}");
            }
            return words;
        }
    }
}
