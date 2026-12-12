using System;
using UnityEngine;

namespace NhipViet.LionDance
{
    public enum DanceDirection { Up, Left, Right }

    [Serializable]
    internal sealed class LionDanceChart
    {
        public const double ApproachSeconds = 1.5;
        public const double HitWindow = 0.15;
        public const double PerfectWindow = 0.065;

        [Serializable]
        internal sealed class Note
        {
            public double time;
            public int lane;
            public DanceDirection type;
        }

        public int version;
        public double duration;
        public int lanes;
        public int types;
        public Note[] notes;

        public static LionDanceChart Read(TextAsset json, AudioClip song)
        {
            if (json == null || song == null)
                throw new FormatException("Thiếu nhạc hoặc bản đồ nốt.");

            var chart = JsonUtility.FromJson<LionDanceChart>(json.text);
            if (chart == null || chart.version != 1 || chart.lanes != 2 || chart.types != 3 ||
                chart.notes == null || chart.notes.Length == 0 ||
                !(Math.Abs(chart.duration - song.length) <= HitWindow))
                throw new FormatException("Bản đồ múa lân không hợp lệ hoặc không khớp với nhạc.");

            var laneTimes = new System.Collections.Generic.HashSet<double>[] { new(), new() };
            foreach (Note note in chart.notes)
            {
                if (note == null || !(note.time >= 0 && note.time < song.length) ||
                    note.lane < 0 || note.lane >= chart.lanes || (uint)note.type >= chart.types ||
                    !laneTimes[note.lane].Add(note.time))
                    throw new FormatException("Bản đồ chứa nốt không hợp lệ hoặc trùng thời điểm trên cùng làn.");
            }

            Array.Sort(chart.notes, (a, b) => a.time.CompareTo(b.time));
            return chart;
        }

        public int RequiredViews(double inputDelay)
        {
            int first = 0;
            int highestCount = 0;
            double visibleInterval = ApproachSeconds + HitWindow + inputDelay;
            for (int last = 0; last < notes.Length; last++)
            {
                while (notes[last].time - notes[first].time > visibleInterval)
                    first++;
                highestCount = Math.Max(highestCount, last - first + 1);
            }
            return highestCount;
        }
    }

    internal sealed class LionDanceRun
    {
        public enum Judgment { Perfect, Good, Miss }

        private readonly LionDanceChart.Note[] notes;
        private readonly bool[] judged;

        public int FirstPending { get; private set; }
        public int Perfect { get; private set; }
        public int Good { get; private set; }
        public int Miss { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public int Score => Perfect * 100 + Good * 50;
        public double Accuracy => Score / (100.0 * notes.Length);
        public bool Complete => FirstPending == notes.Length;

        public LionDanceRun(LionDanceChart chart)
        {
            notes = chart.notes;
            judged = new bool[notes.Length];
        }

        public bool IsJudged(int index) => judged[index];

        public Judgment? Hit(int lane, DanceDirection direction, double time)
        {
            int best = -1;
            double bestDistance = double.PositiveInfinity;
            for (int index = FirstPending; index < notes.Length; index++)
            {
                var note = notes[index];
                if (note.time > time + LionDanceChart.HitWindow)
                    break;
                if (judged[index] || note.lane != lane || note.type != direction ||
                    note.time < time - LionDanceChart.HitWindow)
                    continue;

                double distance = Math.Abs(time - note.time);
                if (distance < bestDistance)
                {
                    best = index;
                    bestDistance = distance;
                }
            }

            if (best < 0)
                return null;

            MarkJudged(best);
            Combo++;
            BestCombo = Math.Max(BestCombo, Combo);
            if (bestDistance <= LionDanceChart.PerfectWindow + 1e-9)
            {
                Perfect++;
                return Judgment.Perfect;
            }

            Good++;
            return Judgment.Good;
        }

        public bool Expire(double time)
        {
            bool missed = false;
            while (!Complete && time > notes[FirstPending].time + LionDanceChart.HitWindow)
            {
                MarkJudged(FirstPending);
                Miss++;
                Combo = 0;
                missed = true;
            }
            return missed;
        }

        private void MarkJudged(int index)
        {
            judged[index] = true;
            while (FirstPending < judged.Length && judged[FirstPending])
                FirstPending++;
        }
    }
}
