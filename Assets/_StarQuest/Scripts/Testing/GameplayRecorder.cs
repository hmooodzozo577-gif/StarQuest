using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using StarQuest.Audio;
using StarQuest.Core;
using StarQuest.Localization;
using StarQuest.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace StarQuest.Testing
{
    /// <summary>
    /// Records a complete gameplay video from the BUILT game. Inactive unless started with:
    ///   StarQuest.exe -sqRecord "video.mp4" -sqFfmpeg "ffmpeg.exe" -sqAudioLog "audio_events.csv" [-sqSuper 2] [-sqStopAfter 8]
    /// The game runs on a fixed 1/30 s clock (Time.captureDeltaTime), every rendered frame is piped
    /// to ffmpeg (optionally rendered at 2x the window size), and every music/sound event is logged
    /// with its video time so the soundtrack can be mixed afterwards in perfect sync
    /// (Tools/make_gameplay_video.py). The tour shows the menus, settings in both languages, the
    /// story and a full autopilot playthrough of the level ending on the Victory screen.
    /// </summary>
    public class GameplayRecorder : MonoBehaviour
    {
        public const int Fps = 30;

        private Process _ffmpeg;
        private Stream _pipe;
        private StreamWriter _audioLog;
        private int _frames;
        private bool _recording;
        private string _videoPath, _ffmpegPath;
        private int _superSize = 1;
        private float _stopAfter;

        public float VideoTime => _frames / (float)Fps;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            string video = Arg("-sqRecord");
            if (string.IsNullOrEmpty(video)) return;
            var go = new GameObject("GameplayRecorder");
            DontDestroyOnLoad(go);
            go.AddComponent<GameplayRecorder>().Begin(video, Arg("-sqFfmpeg"), Arg("-sqAudioLog"));
        }

        private static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.FindIndex(args, a => a.Equals(name, StringComparison.OrdinalIgnoreCase));
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        private void Begin(string videoPath, string ffmpegPath, string audioLogPath)
        {
            Application.runInBackground = true;
            Time.captureDeltaTime = 1f / Fps;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(videoPath)));
            _videoPath = videoPath;
            _ffmpegPath = ffmpegPath;
            if (int.TryParse(Arg("-sqSuper"), out int super)) _superSize = Mathf.Clamp(super, 1, 4);
            float.TryParse(Arg("-sqStopAfter"), NumberStyles.Float, CultureInfo.InvariantCulture, out _stopAfter);

            if (!string.IsNullOrEmpty(audioLogPath))
            {
                _audioLog = new StreamWriter(audioLogPath, false);
                _audioLog.WriteLine("time,kind,clip,volume,loop_or_pitch,fade");
                AudioManager.EventSink = line => _audioLog.WriteLine(VideoTime.ToString("F3", CultureInfo.InvariantCulture) + "," + line);
            }

            _recording = true;
            StartCoroutine(CaptureLoop());
            StartCoroutine(Tour());
            Debug.Log($"[Recorder] recording window {Screen.width}x{Screen.height} at {Fps} fps to {videoPath}");
        }

        private IEnumerator CaptureLoop()
        {
            var endOfFrame = new WaitForEndOfFrame();
            while (_recording)
            {
                yield return endOfFrame;
                if (!_recording) break;
                var tex = ScreenCapture.CaptureScreenshotAsTexture(_superSize);
                if (_ffmpeg == null) StartEncoder(tex.width, tex.height);
                var data = tex.GetRawTextureData();
                _pipe.Write(data, 0, data.Length);
                Destroy(tex);
                _frames++;
                if (_stopAfter > 0f && VideoTime >= _stopAfter)
                {
                    Stop();
                    Application.Quit(0);
                }
            }
        }

        private void StartEncoder(int width, int height)
        {
            var info = new ProcessStartInfo
            {
                FileName = string.IsNullOrEmpty(_ffmpegPath) ? "ffmpeg" : _ffmpegPath,
                Arguments = $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {width}x{height} -r {Fps} -i - " +
                            $"-vf vflip -c:v libx264 -preset medium -crf 18 -pix_fmt yuv420p \"{_videoPath}\"",
                UseShellExecute = false,
                RedirectStandardInput = true,
                CreateNoWindow = true
            };
            _ffmpeg = Process.Start(info);
            _pipe = _ffmpeg.StandardInput.BaseStream;
            Debug.Log($"[Recorder] encoding {width}x{height} (super size {_superSize}) at {Fps} fps to {_videoPath}");
        }

        // Waits are counted in recorded frames, so every pause lasts exactly that long in the video
        // (unscaled time can run ahead of the fixed capture clock during scene loads or while paused).
        private static IEnumerator Seconds(float s)
        {
            int frames = Mathf.RoundToInt(s * Fps);
            for (int i = 0; i < frames; i++) yield return null;
        }

        private static IEnumerator Until(Func<bool> condition, float timeout)
        {
            int frames = Mathf.RoundToInt(timeout * Fps);
            for (int i = 0; i < frames && !condition(); i++) yield return null;
        }

        private IEnumerator Tour()
        {
            GameServices.Settings?.SetLanguage(Language.English);
            yield return Until(() => SceneManager.GetActiveScene().name == SceneNames.MainMenu, 10f);
            Debug.Log($"[Recorder] main menu at {VideoTime:F1}s (unscaled {Time.unscaledTime:F1}s, realtime {Time.realtimeSinceStartup:F1}s)");
            yield return Seconds(3.5f);

            var menu = FindFirstObjectByType<MainMenuController>();
            menu.Settings.Open(null);
            yield return Seconds(2.5f);
            menu.Settings.SetLanguage(Language.Arabic);
            yield return Seconds(2.5f);
            menu.Settings.SetLanguage(Language.English);
            yield return Seconds(1.2f);
            menu.Settings.Close();
            yield return Seconds(1.5f);
            menu.PlayButton.onClick.Invoke();

            yield return Until(() => SceneManager.GetActiveScene().name == SceneNames.StoryIntro, 10f);
            var story = FindFirstObjectByType<StoryIntroController>();
            for (int page = 0; page < story.PageCount; page++)
            {
                yield return Seconds(5.5f);
                story.Continue(); // completes the typewriter if needed
                yield return Seconds(0.4f);
                if (story.PageIndex == page) story.Continue();
            }

            yield return Until(() => LevelContext.Current != null && LevelContext.Current.State.IsPlaying, 15f);
            Debug.Log($"[Recorder] level at {VideoTime:F1}s (unscaled {Time.unscaledTime:F1}s, realtime {Time.realtimeSinceStartup:F1}s)");
            yield return Seconds(1f);
            var pilot = AutoPilot.StartOn(LevelContext.Current);
            yield return Until(() => pilot.Finished || pilot.Failed, 900f);
            Debug.Log("[Recorder] autopilot: " + pilot.Status + "\n" + string.Join("\n", pilot.Log));
            yield return Seconds(7f); // victory screen
            Stop();
            Application.Quit(pilot.Finished ? 0 : 1);
        }

        private void Stop()
        {
            if (!_recording) return;
            _recording = false;
            AudioManager.EventSink = null;
            _audioLog?.Flush();
            _audioLog?.Dispose();
            _audioLog = null;
            try
            {
                if (_pipe != null)
                {
                    _pipe.Flush();
                    _pipe.Close();
                    _ffmpeg.WaitForExit(120000);
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            Debug.Log($"[Recorder] wrote {_frames} frames ({VideoTime:F1} s)");
        }

        private void OnApplicationQuit() => Stop();
    }
}
