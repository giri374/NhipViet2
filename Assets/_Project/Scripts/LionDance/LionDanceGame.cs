using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NhipViet.LionDance
{
    public sealed class LionDanceGame : MonoBehaviour
    {
        [SerializeField] private TextAsset chartJson;
        [SerializeField] private AudioSource music;
        [SerializeField] private LionDancePoseInput poseInput;

        [Header("Scene UI")]
        [SerializeField] private RectTransform[] spawnAnchors;
        [SerializeField] private RectTransform[] hitAnchors;
        [SerializeField] private NoteView[] noteViews;
        [SerializeField] private Color[] directionColors;
        [SerializeField] private Text scoreLabel;
        [SerializeField] private Text feedbackLabel;
        [SerializeField] private Text messageLabel;
        [SerializeField] private Text trackingLabel;
        [SerializeField] private TMPro.TMP_Text gestureSource;
        [SerializeField] private Text gestureLabel;
        [SerializeField] private UnityEngine.UI.Image progressFill;
        [SerializeField] private UnityEngine.UI.Button startButton;
        [SerializeField] private Text startLabel;
        [SerializeField] private UnityEngine.UI.Button pauseButton;
        [SerializeField] private Text pauseLabel;
        [SerializeField] private RawImage cameraSource;
        [SerializeField] private RawImage cameraPreview;

        [Serializable]
        private sealed class NoteView
        {
            public RectTransform rect;
            public UnityEngine.UI.Image background;
            public GameObject[] arrows;
        }

        private enum State { Ready, Playing, Paused, Results }
        private static readonly Key[,] Keys = { { Key.W, Key.A, Key.D }, { Key.I, Key.J, Key.L } };

        private LionDanceChart chart;
        private LionDanceRun run;
        private State state;
        private string loadError;
        private double songOrigin;
        private double feedbackUntil;
        private double resumeDspTime;
        private bool previousListenerPause;
        private bool trackingShown;

        private double SongTime => AudioSettings.dspTime - songOrigin;
        private bool CanStart => loadError == null && music.clip.loadState == AudioDataLoadState.Loaded;

        private void Awake()
        {
            try
            {
                chart = LionDanceChart.Read(chartJson, music.clip);
                if (noteViews.Length < chart.RequiredViews(poseInput.MaxDelay))
                    throw new FormatException("Scene thiếu số ô hiển thị nốt cần thiết.");
                if (music.clip.loadState == AudioDataLoadState.Unloaded && !music.clip.LoadAudioData())
                    throw new FormatException("Không tải được nhạc múa lân.");
            }
            catch (Exception exception) when (exception is FormatException || exception is ArgumentException)
            {
                ReportLoadError(exception.Message);
            }
        }

        private void OnEnable()
        {
            poseInput.GestureStarted += OnGesture;
            startButton.onClick.AddListener(StartRound);
            pauseButton.onClick.AddListener(TogglePause);
            state = State.Ready;
            trackingShown = false;
            trackingLabel.text = "Đang chờ webcam";
            startLabel.text = "BẮT ĐẦU";
            startButton.gameObject.SetActive(true);
            pauseButton.gameObject.SetActive(false);
            messageLabel.text = loadError ?? "Giơ hoặc duỗi tay theo mũi tên khi nốt chạm vạch.";
            feedbackLabel.text = string.Empty;
            progressFill.fillAmount = 0;
            run = null;
            RefreshScore();
            HideNotes(0);
        }

        private void OnDisable()
        {
            poseInput.GestureStarted -= OnGesture;
            startButton.onClick.RemoveListener(StartRound);
            pauseButton.onClick.RemoveListener(TogglePause);
            music.Stop();
            if (state == State.Paused)
                AudioListener.pause = previousListenerPause;
        }

        private void Update()
        {
            if (poseInput.Tracking != trackingShown)
            {
                trackingShown = poseInput.Tracking;
                trackingLabel.text = trackingShown ? "Đã nhận diện người chơi" : "Đang chờ webcam";
            }

            if (gestureLabel != null && gestureSource != null)
                gestureLabel.text = poseInput.Tracking ? gestureSource.text.Replace("\n", "  |  ") : "Đang chờ động tác";

            if (loadError == null && music.clip.loadState == AudioDataLoadState.Failed)
                ReportLoadError("Không tải được nhạc múa lân.");
            startButton.interactable = CanStart;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                TogglePause();

            if (state != State.Playing)
                return;

            double time = SongTime;
            ExpireNotes(time);
            if (keyboard != null)
            {
                for (int lane = 0; lane < 2; lane++)
                for (int direction = 0; direction < 3; direction++)
                {
                    if (keyboard[Keys[lane, direction]].wasPressedThisFrame)
                        Submit(lane, (DanceDirection)direction, time);
                }
            }

            DrawNotes(time);
            progressFill.fillAmount = (float)Math.Clamp(time / music.clip.length, 0, 1);
            if (time > feedbackUntil)
                feedbackLabel.text = string.Empty;

            if (time < 0)
            {
                string count = Math.Ceiling(-time).ToString("0");
                if (messageLabel.text != count)
                    messageLabel.text = count;
            }
            else if (messageLabel.text.Length != 0)
                messageLabel.text = string.Empty;

            if (time >= music.clip.length && run.Complete)
                ShowResults();
        }

        private void LateUpdate()
        {
            Texture texture = cameraSource.texture;
            cameraPreview.enabled = texture != null;
            if (texture == null)
                return;

            if (cameraPreview.texture != texture)
                cameraPreview.texture = texture;
            if (cameraPreview.uvRect != cameraSource.uvRect)
                cameraPreview.uvRect = cameraSource.uvRect;
            if (cameraPreview.rectTransform.localRotation != cameraSource.rectTransform.localRotation)
                cameraPreview.rectTransform.localRotation = cameraSource.rectTransform.localRotation;
        }

        private void StartRound()
        {
            if ((state != State.Ready && state != State.Results) || !CanStart)
                return;

            run = new LionDanceRun(chart);
            RefreshScore();
            progressFill.fillAmount = 0;
            feedbackLabel.text = string.Empty;
            resumeDspTime = double.NegativeInfinity;
            songOrigin = AudioSettings.dspTime + LionDanceChart.ApproachSeconds;
            music.PlayScheduled(songOrigin);
            state = State.Playing;
            startButton.gameObject.SetActive(false);
            pauseButton.gameObject.SetActive(true);
            pauseLabel.text = "TẠM DỪNG";
            messageLabel.text = Math.Ceiling(LionDanceChart.ApproachSeconds).ToString("0");
            Debug.Log($"Lion dance started with {chart.notes.Length} notes.", this);
        }

        private void TogglePause()
        {
            if (state == State.Playing)
            {
                previousListenerPause = AudioListener.pause;
                AudioListener.pause = true;
                state = State.Paused;
                pauseLabel.text = "TIẾP TỤC";
                messageLabel.text = "Tạm dừng";
            }
            else if (state == State.Paused)
            {
                AudioListener.pause = previousListenerPause;
                resumeDspTime = AudioSettings.dspTime;
                state = State.Playing;
                pauseLabel.text = "TẠM DỪNG";
                messageLabel.text = string.Empty;
            }
        }

        private void OnGesture(int lane, DanceDirection direction, double delay)
        {
            if (state != State.Playing || AudioSettings.dspTime - delay < resumeDspTime)
                return;

            double time = SongTime;
            ExpireNotes(time);
            Submit(lane, direction, time - delay);
        }

        private void ExpireNotes(double time)
        {
            if (run.Expire(time - poseInput.MaxDelay))
                ShowJudgment(LionDanceRun.Judgment.Miss);
        }

        private void Submit(int lane, DanceDirection direction, double time)
        {
            var judgment = run.Hit(lane, direction, time);
            if (judgment.HasValue)
                ShowJudgment(judgment.Value);
        }

        private void ShowJudgment(LionDanceRun.Judgment judgment)
        {
            feedbackLabel.text = judgment switch
            {
                LionDanceRun.Judgment.Perfect => "HOÀN HẢO",
                LionDanceRun.Judgment.Good => "ĐÚNG NHỊP",
                _ => "TRƯỢT"
            };
            feedbackUntil = SongTime + 0.45;
            RefreshScore();
        }

        private void RefreshScore()
        {
            scoreLabel.text = $"{run?.Score ?? 0:N0}   ×{run?.Combo ?? 0}";
        }

        private void DrawNotes(double time)
        {
            int viewIndex = 0;
            for (int index = run.FirstPending; index < chart.notes.Length; index++)
            {
                var note = chart.notes[index];
                if (note.time > time + LionDanceChart.ApproachSeconds)
                    break;
                if (run.IsJudged(index))
                    continue;

                NoteView view = noteViews[viewIndex++];
                float remaining = (float)((note.time - time) / LionDanceChart.ApproachSeconds);
                Vector2 position = Vector2.LerpUnclamped(hitAnchors[note.lane].anchorMin,
                    spawnAnchors[note.lane].anchorMin, remaining);
                view.rect.anchorMin = view.rect.anchorMax = position;
                int direction = (int)note.type;
                view.background.color = directionColors[direction];
                for (int arrow = 0; arrow < view.arrows.Length; arrow++)
                    view.arrows[arrow].SetActive(arrow == direction);
                view.rect.gameObject.SetActive(true);
            }

            HideNotes(viewIndex);
        }

        private void HideNotes(int first)
        {
            for (int index = first; index < noteViews.Length; index++)
                noteViews[index].rect.gameObject.SetActive(false);
        }

        private void ShowResults()
        {
            music.Stop();
            state = State.Results;
            feedbackLabel.text = string.Empty;
            HideNotes(0);
            pauseButton.gameObject.SetActive(false);
            startLabel.text = "CHƠI LẠI";
            startButton.gameObject.SetActive(true);
            messageLabel.text = $"HẾT BÀI  ·  CHÍNH XÁC {run.Accuracy:P0}\n" +
                                $"Hoàn hảo {run.Perfect}   Đúng nhịp {run.Good}   Trượt {run.Miss}\n" +
                                $"Chuỗi dài nhất {run.BestCombo}";
            Debug.Log($"Lion dance complete: {run.Perfect} perfect, {run.Good} good, {run.Miss} missed.", this);
        }

        private void ReportLoadError(string error)
        {
            loadError = error;
            messageLabel.text = error;
            Debug.LogError(error, this);
        }
    }
}
