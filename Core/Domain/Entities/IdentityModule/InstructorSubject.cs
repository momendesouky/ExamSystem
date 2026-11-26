using Domain.Entities.SubjectModule;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities.IdentityModule
{
    public class InstructorSubject : BaseEntity<int>
    {
        public string InstructorId { get; set; } = string.Empty;
        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }
    }
}
