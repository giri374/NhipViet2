using System;

public sealed class DrumRhythmRun
{
    public enum Judgment { Perfect, Good, Miss }

    private readonly DrumRhythmChart chart;
    private readonly bool[] judged;
    private int firstPending;

    public int Perfect { get; private set; }
    public int Good { get; private set; }
    public int Miss { get; private set; }
    public int Combo { get; private set; }
    public int BestCombo { get; private set; }
    public int Score => Perfect * 100 + Good * 50;
    public int JudgedCount => Perfect + Good + Miss;
    public double Accuracy => JudgedCount == 0 ? 0 : Score / (100.0 * JudgedCount);
    public int FirstPending => firstPending;

    public DrumRhythmRun(DrumRhythmChart chart)
    {
        this.chart = chart;
        judged = new bool[chart.notes.Length];
    }

    public bool IsJudged(int index) => judged[index];

    public bool Strike(int hand, double time, Action<Judgment, int> onJudged)
    {
        Expire(time, onJudged);
        int bestIndex = -1;
        double bestDistance = double.PositiveInfinity;
        for (int index = firstPending; index < chart.notes.Length; index++)
        {
            DrumRhythmChart.Note note = chart.notes[index];
            if (time < note.time - DrumRhythmChart.HitWindow)
                break;

            if (judged[index] || chart.HandFor(note) != hand)
                continue;

            double distance = Math.Abs(note.time - time);
            if (distance < bestDistance - 1e-9)
            {
                bestDistance = distance;
                bestIndex = index;
            }
        }

        if (bestIndex < 0)
            return false;

        double target = chart.notes[bestIndex].time;
        bool perfect = time >= target - DrumRhythmChart.PerfectWindow && time <= target + DrumRhythmChart.PerfectWindow;
        Record(bestIndex, perfect ? Judgment.Perfect : Judgment.Good, onJudged);
        return true;
    }

    public void Expire(double time, Action<Judgment, int> onJudged)
    {
        while (firstPending < chart.notes.Length &&
               time > chart.notes[firstPending].time + DrumRhythmChart.HitWindow)
            Record(firstPending, Judgment.Miss, onJudged);
    }

    private void Record(int index, Judgment judgment, Action<Judgment, int> onJudged)
    {
        judged[index] = true;
        while (firstPending < judged.Length && judged[firstPending])
            firstPending++;

        switch (judgment)
        {
            case Judgment.Perfect:
                Perfect++;
                Combo++;
                break;
            case Judgment.Good:
                Good++;
                Combo++;
                break;
            case Judgment.Miss:
                Miss++;
                Combo = 0;
                break;
        }

        BestCombo = Math.Max(BestCombo, Combo);
        onJudged?.Invoke(judgment, chart.HandFor(chart.notes[index]));
    }
}


