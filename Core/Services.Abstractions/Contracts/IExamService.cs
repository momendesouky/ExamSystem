using System.Collections.Generic;
using System.Threading.Tasks;
using Shared.Dtos;

namespace Services.Abstractions.Contracts
{
    public interface IExamService
    {
        Task<IEnumerable<ExamDto>> GetInstructorExamsAsync(string instructorId);
        Task<ExamDto> CreateExamAsync(string instructorId, string instructorName, CreateExamDto dto);
        Task<ExamDto> PublishExamAsync(int examId, string instructorId);
        Task<IEnumerable<ExamDto>> GetAvailableExamsAsync();
    }
}
