using Domain.Entities.IdentityModule;
using System;
using System.Linq.Expressions;

namespace Services.Specifications
{
    internal class InstructorSubjectsSpecification : BaseSpecifications<InstructorSubject, int>
    {
        public InstructorSubjectsSpecification(string instructorId)
            : base(rel => rel.InstructorId == instructorId)
        {
            AddIncludes(rel => rel.Subject);
        }
    }
}
