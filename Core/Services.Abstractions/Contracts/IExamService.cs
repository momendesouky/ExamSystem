using System.Collections.Generic;
using System.Threading.Tasks;
using Shared.Dtos;

namespace Services.Abstractions.Contracts
{
    public interface IExamService
    {
        Task<IEnumerable<ExamDto>> GetInstructorExamsAsync(string instructorId);
        Task<ExamDto> CreateExamAsync(string instructorId, string instructorName, CreateExamDto dto);
        Task<ExamDto> GenerateExamAsync(int subjectId, int questionCount, string studentId, string studentName);
        Task<ExamDto> PublishExamAsync(int examId, string instructorId);
        Task<ExamDto> UpdateExamAsync(int examId, string instructorId, CreateExamDto dto, bool isAdmin = false);
        Task DeleteExamAsync(int examId, string instructorId, bool isAdmin = false);
        Task<IEnumerable<ExamDto>> GetAvailableExamsAsync();
    }
}
