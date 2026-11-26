using System.Collections.Generic;
using System.Threading.Tasks;
using Shared.Dtos;

namespace Services.Abstractions.Contracts
{
    public interface ISubjectService
    {
        Task<IEnumerable<SubjectDto>> GetAllSubjectsAsync();
        Task<SubjectDto> CreateSubjectAsync(SubjectDto dto);
        Task<SubjectDto> UpdateSubjectAsync(int subjectId, SubjectDto dto);
        Task DeleteSubjectAsync(int subjectId);
    }
}
