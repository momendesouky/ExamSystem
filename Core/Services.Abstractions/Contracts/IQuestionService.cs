using System.Collections.Generic;
using System.Threading.Tasks;
using Shared.Dtos;

namespace Services.Abstractions.Contracts
{
    public interface IQuestionService
    {
        Task<IEnumerable<QuestionDto>> GetBankForInstructorAsync(string instructorId);
        Task<QuestionDto> AddQuestionToBankAsync(string instructorId, CreateQuestionDto dto);
        Task<QuestionDto> UpdateQuestionAsync(int questionId, string instructorId, CreateQuestionDto dto);
        Task DeleteQuestionAsync(int questionId, string instructorId);
    }
}
