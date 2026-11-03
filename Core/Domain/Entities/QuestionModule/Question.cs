using System;
using System.Collections.Generic;
using System.Text;
using Domain.Entities.SubjectModule;

namespace Domain.Entities.QuestionModule
{
    public class Question : BaseEntity<int>
    {
        public string? Text { get; set; }
        public QuestionType Type { get; set; }
        public decimal Points { get; set; }
        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }
        
        public bool IsBank { get; set; } = true;
        public List<Choice> Choices { get; set; } = new();
    }
}
