using System.Collections.Generic;
using System.Threading.Tasks;
using Shared.Dtos;

namespace Services.Abstractions.Contracts
{
    public interface IReviewService
    {
        Task<IEnumerable<ReviewAttemptDto>> GetAttemptsToReviewAsync(int examId, string instructorId);
        Task<ReviewAttemptDto> GetAttemptForReviewAsync(int attemptId, string instructorId);
        Task GradeEssayAnswersAsync(int attemptId, string instructorId, List<GradeEssayDto> grades);
        Task<AttemptDto> FinalizeAttemptAsync(int attemptId, string instructorId);
    }
}
