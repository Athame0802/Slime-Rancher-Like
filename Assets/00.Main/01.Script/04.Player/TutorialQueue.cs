using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    internal enum TutorialId { WindGlide, CaptureAnimal, DoubleJump, MistLantern }

    internal sealed class TutorialQueue
    {
        internal sealed class Lesson
        {
            internal readonly string Title, Control, Instruction;
            internal readonly float Goal;
            internal float Progress { get; set; }
            internal float Fraction => Mathf.Clamp01(Progress / Goal);
            internal bool Complete => Progress >= Goal;

            internal Lesson(string title, string control, string instruction, float goal)
            {
                Title = title;
                Control = control;
                Instruction = instruction;
                Goal = goal;
            }
        }

        readonly Dictionary<TutorialId, Lesson> lessons = new();
        readonly Queue<Lesson> pending = new();

        internal Lesson Current => pending.TryPeek(out var lesson) ? lesson : null;

        internal void OfferCapture() =>
            Begin(TutorialId.CaptureAnimal, "동물 생포", "Shift+E", "야생 동물을 바라보고 생포하세요.", 1f);

        internal void CompleteCapture()
        {
            OfferCapture();
            Advance(TutorialId.CaptureAnimal, 1f);
        }

        internal void Begin(TutorialId id, string title, string control, string instruction, float goal)
        {
            if (lessons.ContainsKey(id)) return;
            if (!(goal > 0f)) throw new System.ArgumentOutOfRangeException(nameof(goal));
            var lesson = new Lesson(title, control, instruction, goal);
            lessons.Add(id, lesson);
            pending.Enqueue(lesson);
        }

        internal void Advance(TutorialId id, float amount)
        {
            if (amount <= 0f || !lessons.TryGetValue(id, out var lesson) || lesson.Complete) return;
            lesson.Progress = Mathf.Min(lesson.Goal, lesson.Progress + amount);
            while (pending.TryPeek(out var next) && next.Complete) pending.Dequeue();
        }
    }
}
