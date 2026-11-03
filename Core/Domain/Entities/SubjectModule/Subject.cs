using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities.SubjectModule
{
    public class Subject : BaseEntity<int>
    {
        public string? Name { get; set; }

    }
}
