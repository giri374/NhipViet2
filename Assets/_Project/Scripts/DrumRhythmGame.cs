using System;
using Mediapipe.Unity.Sample;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class DrumRhythmGame : MonoBehaviour
{
    [SerializeField] private DrumStrikeDetector detector;
    [SerializeField] private PoseJointProvider pose;
    [SerializeField] private DrumPoseGraphic poseOverlay;
    [SerializeField] private TextAsset chartJson;
    [SerializeField] private AudioClip song;
    [SerializeField] private AudioSource music;
    [SerializeField, Range(0, 250)] private float inputDelayMilliseconds;
    [SerializeField] private GameObject highway;
    [SerializeField] private RectTransform hitTarget;
    [SerializeField] private RectTransform noteSpawn;
    [SerializeField] private RectTransform[] noteViews;
    [SerializeField] private TMP_Text[] noteLabels;
    [SerializeField] private Color leftNoteColor = new Color32(44, 222, 255, 255);
    [SerializeField] private Color rightNoteColor = new Color32(255, 103, 156, 255);
    [SerializeField] private Button startButton;
    [SerializeField] private Button pauseButton;
    [SerializeField] private TMP_Text startLabel;
    [SerializeField] private TMP_Text pauseLabel;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text tracking;
    [SerializeField] private TMP_Text score;
    [SerializeField] private TMP_Text combo;
    [SerializeField] private TMP_Text accuracy;
    [SerializeField] private TMP_Text elapsed;
    [SerializeField] private TMP_Text message;
    [SerializeField] private TMP_Text judgmentFeedback;
    [SerializeField] private Image progressFill;

    private enum State { Ready, Playing, Paused, Results }
    private static readonly Color Gold = new Color32(255, 223, 135, 255);
    private static readonly Color Mint = new Color32(130, 235, 177, 255);

    private DrumRhythmChart chart;
    private DrumRhythmRun run;
    private State state;
    private double origin;
    private double playDuration;
    private double lastPoseAt = double.NegativeInfinity;
    private bool hasPose;
    private bool previousListenerPause;
    private string loadError;
    private Graphic[] noteGraphics;
    private double feedbackUntil;
    private Action<DrumRhythmRun.Judgment, int> onJudged;
    private int displayedSecond = -1;

    private bool TrackingReady => hasPose && Time.realtimeSinceStartupAsDouble - lastPoseAt <= 0.5;
    private double SongTime => AudioSettings.dspTime - origin;
    private double InputDelay => Math.Clamp(inputDelayMilliseconds / 1000.0, 0, DrumRhythmChart.MaxInputDelay);

    private void Awake()
    {
        onJudged = ShowJudgment;
        noteGraphics = new Graphic[noteViews.Length];
        for (int index = 0; index < noteViews.Length; index++)
            noteGraphics[index] = noteViews[index].GetComponent<Graphic>();

        try
        {
            chart = DrumRhythmChart.Read(chartJson, song);
            if (noteViews.Length < chart.RequiredNoteViews())
                throw new FormatException("The scene needs more serialized note views for this chart.");
            if (detector == null || pose == null || music == null)
                throw new FormatException("Assign the strike detector, pose provider and music source.");

            playDuration = Math.Max(chart.duration, song.length);
            title.text = string.IsNullOrWhiteSpace(chart.title) ? song.name : chart.title;
            if (song.loadState == AudioDataLoadState.Unloaded && !song.LoadAudioData())
                throw new FormatException("The song audio could not be loaded.");
        }
        catch (Exception exception) when (exception is FormatException || exception is ArgumentException)
        {
            loadError = exception.Message;
            Debug.LogError(loadError, this);
        }
    }

    private void OnEnable()
    {
        ShowReady();
        if (detector != null)
            detector.StrikeDetected += OnStrike;
        if (pose != null)
            pose.PoseUpdated += OnPose;
        startButton.onClick.AddListener(StartRound);
        pauseButton.onClick.AddListener(TogglePause);
    }

    private void OnDisable()
    {
        if (detector != null)
            detector.StrikeDetected -= OnStrike;
        if (pose != null)
            pose.PoseUpdated -= OnPose;
        startButton.onClick.RemoveListener(StartRound);
        pauseButton.onClick.RemoveListener(TogglePause);
        if (state == State.Paused)
            AudioListener.pause = previousListenerPause;
        if (music != null)
            music.Stop();

        hasPose = false;
    }

    private void OnPose()
    {
        hasPose = pose.HasPose;
        lastPoseAt = Time.realtimeSinceStartupAsDouble;
    }

    private void Update()
    {
        bool ready = TrackingReady;
        tracking.text = ready ? "Tracking active" : "Tracking lost";
        tracking.color = ready ? Mint : Gold;
        poseOverlay.enabled = ready;
        if (loadError == null && song.loadState == AudioDataLoadState.Failed)
        {
            loadError = "The song audio could not be loaded.";
            message.text = loadError;
            Debug.LogError(loadError, this);
        }
        startButton.interactable = CanStart;

        if (state != State.Playing)
            return;

        double time = SongTime;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.wasPressedThisFrame)
                run.Strike(0, time - InputDelay, onJudged);
            if (keyboard.dKey.wasPressedThisFrame)
                run.Strike(1, time - InputDelay, onJudged);
        }

        run.Expire(time - InputDelay, onJudged);
        DrawNotes(time);
        UpdateProgress(time);

        if (time >= feedbackUntil)
            judgmentFeedback.text = string.Empty;

        if (time < 0)
            message.text = Math.Ceiling(-time).ToString("0");
        else
            message.text = string.Empty;

        if (time >= playDuration && run.JudgedCount == chart.notes.Length)
            ShowResults();
    }

    private bool CanStart => loadError == null && (TrackingReady || Keyboard.current != null) &&
                             song.loadState == AudioDataLoadState.Loaded;

    private void StartRound()
    {
        if ((state != State.Ready && state != State.Results) || !CanStart)
            return;

        run = new DrumRhythmRun(chart);
        ClearNotes();
        RefreshScore();
        displayedSecond = -1;
        UpdateProgress(0);
        music.clip = song;
        music.loop = false;
        music.pitch = 1;
        origin = AudioSettings.dspTime + DrumRhythmChart.ApproachSeconds;
        music.PlayScheduled(origin);

        state = State.Playing;
        highway.SetActive(true);
        startButton.gameObject.SetActive(false);
        pauseButton.gameObject.SetActive(true);
        pauseLabel.text = "Pause";
        message.text = Math.Ceiling(DrumRhythmChart.ApproachSeconds).ToString("0");
    }

    private void TogglePause()
    {
        if (state == State.Playing)
        {
            state = State.Paused;
            previousListenerPause = AudioListener.pause;
            AudioListener.pause = true;
            pauseLabel.text = "Resume";
            message.text = "Paused";
        }
        else if (state == State.Paused)
        {
            AudioListener.pause = previousListenerPause;
            state = State.Playing;
            pauseLabel.text = "Pause";
            message.text = string.Empty;
        }
    }

    private void OnStrike(DrumStrikeDetector.Hand hand, long timestamp)
    {
        if (state != State.Playing || !TrackingReady)
            return;

        // MediaPipe reports hands in the transformed image and timestamps in the camera clock.
        var source = ImageSourceProvider.ImageSource;
        bool flippedInput = source != null && source.GetTransformationOptions().flipHorizontally;
        int handType = hand == DrumStrikeDetector.Hand.Left ? 0 : 1;
        run.Strike(flippedInput ? 1 - handType : handType, SongTime - InputDelay, onJudged);
    }

    private void ShowJudgment(DrumRhythmRun.Judgment judgment, int hand)
    {
        judgmentFeedback.text = judgment.ToString();
        judgmentFeedback.color = judgment == DrumRhythmRun.Judgment.Miss ? Gold : HandColor(hand);
        feedbackUntil = SongTime + 0.45;
        RefreshScore();
    }

    private void DrawNotes(double time)
    {
        int view = 0;
        for (int index = run.FirstPending; index < chart.notes.Length; index++)
        {
            DrumRhythmChart.Note note = chart.notes[index];
            if (note.time > time + DrumRhythmChart.ApproachSeconds)
                break;
            if (run.IsJudged(index))
                continue;

            float remaining = (float)((note.time - time) / DrumRhythmChart.ApproachSeconds);
            RectTransform rect = noteViews[view];
            rect.localPosition = Vector3.LerpUnclamped(hitTarget.localPosition, noteSpawn.localPosition, remaining);
            int hand = chart.HandFor(note);
            noteGraphics[view].color = HandColor(hand);
            noteLabels[view].text = hand == 0 ? "A" : "D";
            rect.gameObject.SetActive(true);
            view++;
        }

        for (; view < noteViews.Length; view++)
            noteViews[view].gameObject.SetActive(false);
    }

    private Color HandColor(int hand) => hand == 0 ? leftNoteColor : rightNoteColor;

    private void UpdateProgress(double time)
    {
        progressFill.fillAmount = (float)Math.Clamp(time / playDuration, 0, 1);
        int seconds = (int)Math.Clamp(time, 0, playDuration);
        if (seconds == displayedSecond)
            return;

        displayedSecond = seconds;
        elapsed.text = $"{FormatTime(seconds)} / {FormatTime((int)Math.Round(playDuration))}";
    }

    private static string FormatTime(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

    private void RefreshScore()
    {
        score.text = (run?.Score ?? 0).ToString("N0");
        combo.text = (run?.Combo ?? 0).ToString();
        accuracy.text = (run?.Accuracy ?? 0).ToString("P1");
    }

    private void ClearNotes()
    {
        foreach (RectTransform view in noteViews)
            view.gameObject.SetActive(false);
        judgmentFeedback.text = string.Empty;
        feedbackUntil = 0;
    }

    private void ShowReady()
    {
        state = State.Ready;
        run = null;
        ClearNotes();
        RefreshScore();
        highway.SetActive(true);
        startButton.gameObject.SetActive(true);
        startButton.interactable = false;
        startLabel.text = "Start";
        pauseButton.gameObject.SetActive(false);
        message.text = loadError ?? "Strike to the beat or press A / D.";
        if (loadError == null)
        {
            displayedSecond = -1;
            UpdateProgress(0);
        }
    }

    private void ShowResults()
    {
        state = State.Results;
        music.Stop();
        highway.SetActive(false);
        pauseButton.gameObject.SetActive(false);
        startButton.gameObject.SetActive(true);
        startLabel.text = "Play Again";
        progressFill.fillAmount = 1;
        message.text = $"Round complete\nScore {run.Score:N0}    Accuracy {run.Accuracy:P1}\n" +
                       $"Best combo {run.BestCombo}\nPerfect {run.Perfect}    Good {run.Good}    Miss {run.Miss}";
    }
}


