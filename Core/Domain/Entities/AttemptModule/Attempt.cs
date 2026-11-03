using System;
using System.Collections.Generic;
using System.Text;
using Domain.Entities.ExamModule;

namespace Domain.Entities.AttemptModule
{
    public class Attempt : BaseEntity<int>
    {
        public int ExamId { get; set; }
        public Exam? Exam { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public int AttemptNumber { get; set; }
        public string? QuestionOrder { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public AttemptStatus Status { get; set; } = AttemptStatus.InProgress;
        public decimal AutoScore { get; set; }
        public decimal? FinalScore { get; set; }
        public bool? Passed { get; set; }
        public List<AttemptAnswer> Answers { get; set; } = new();
    }
}
