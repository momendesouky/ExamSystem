using System;
using System.Collections.Generic;
using System.Text;
using Domain.Entities.QuestionModule;
using Domain.Entities.SubjectModule;

namespace Domain.Entities.ExamModule
{
    public class Exam : BaseEntity<int>
    {
        
        public const string SystemInstructorId = "SYSTEM";

        public string? Title { get; set; }
        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }
        public string InstructorId { get; set; } = string.Empty;
        public string InstructorName { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal PassingScore { get; set; }
        public int MaxAttempts { get; set; }
        public bool IsPublished { get; set; }
        public bool IsGenerated { get; set; }
        public List<ExamQuestion> ExamQuestions { get; set; } = new();
    }
}
