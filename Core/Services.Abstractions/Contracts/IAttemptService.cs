using System.Collections.Generic;
using System.Threading.Tasks;
using Shared.Dtos;

namespace Services.Abstractions.Contracts
{
    public interface IAttemptService
    {
        Task<ExamForTakingDto> StartAttemptAsync(int examId, string studentId, string studentName);
        
        Task<ExamForTakingDto> GenerateExamAsync(int subjectId, int questionCount, string studentId, string studentName);
        Task<ExamForTakingDto> GetAttemptForTakingAsync(int attemptId, string studentId);
        Task<SubmitResultDto> SubmitAttemptAsync(int attemptId, string studentId, SubmitAttemptDto dto);
        Task<IEnumerable<AttemptDto>> GetMyAttemptsAsync(string studentId);
    }
}
