using System.Collections.Generic;
using System.Threading.Tasks;
using Shared.Dtos;

namespace Services.Abstractions.Contracts
{
    public interface ISubjectService
    {
        Task<IEnumerable<SubjectDto>> GetAllSubjectsAsync();
    }
}
