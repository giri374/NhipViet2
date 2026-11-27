using System;
using UnityEngine;

[Serializable]
public sealed class DrumRhythmChart
{
    public const double HitWindow = 0.15;
    public const double PerfectWindow = 0.065;
    public const double ApproachSeconds = 1.5;
    public const double MaxInputDelay = 0.25;

    [Serializable]
    public sealed class Note
    {
        public double time;
        public int lane;
        public int type;
    }

    public int version;
    public string title;
    public double duration;
    public int lanes;
    public int types;
    public Note[] notes;

    public static DrumRhythmChart Read(TextAsset json, AudioClip clip)
    {
        if (json == null || clip == null)
            throw new FormatException("Assign both the rhythm chart and its audio clip.");

        var chart = JsonUtility.FromJson<DrumRhythmChart>(json.text);
        if (chart == null || chart.version != 1 ||
            !((chart.lanes == 1 && chart.types == 2) || (chart.lanes == 2 && chart.types == 1)) ||
            chart.notes == null || chart.notes.Length == 0 || double.IsNaN(chart.duration) ||
            double.IsInfinity(chart.duration) || Math.Abs(chart.duration - clip.length) > HitWindow)
            throw new FormatException("Invalid drum chart or mismatched audio duration.");

        foreach (Note note in chart.notes)
        {
            if (note == null || !(note.time >= 0 && note.time < chart.duration) ||
                note.lane < 0 || note.lane >= chart.lanes || note.type < 0 || note.type >= chart.types)
                throw new FormatException("The chart contains an invalid drum note.");
        }

        Array.Sort(chart.notes, (left, right) => left.time.CompareTo(right.time));
        for (int index = 1; index < chart.notes.Length; index++)
        {
            if (chart.notes[index].time == chart.notes[index - 1].time)
                throw new FormatException("A drum chart cannot contain simultaneous notes.");
        }

        return chart;
    }

    public int HandFor(Note note) => lanes == 1 ? note.type : note.lane;

    public int RequiredNoteViews()
    {
        int first = 0;
        int maximum = 0;
        double visibleInterval = ApproachSeconds + HitWindow + MaxInputDelay;
        for (int last = 0; last < notes.Length; last++)
        {
            while (notes[last].time - notes[first].time > visibleInterval)
                first++;

            maximum = Math.Max(maximum, last - first + 1);
        }

        return maximum;
    }
}

