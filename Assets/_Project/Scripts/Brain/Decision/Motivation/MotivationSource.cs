using System;
using System.Collections.Generic;

namespace Guishan.Brain.Decision.Motivation
{
    [Serializable]
    public class MotiveCandidate
    {
        public string GoalId;
        public float BasePriority;      // 0.0 ~ 1.0
        public float FinalPriority;     // 0.0 ~ 1.0 (仲裁排序后)
        public string Source;           // "perception", "memory", "emotion", "obsession", "physiology", "injected"
        public string SourceExplanation;
        public List<string> Tags = new List<string>();

        public MotiveCandidate(string goalId, float basePriority, string source, string explanation)
        {
            this.GoalId = goalId;
            this.BasePriority = basePriority;
            this.FinalPriority = basePriority;
            this.Source = source;
            this.SourceExplanation = explanation;
        }
    }
}
