using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Abstractions.Contracts;
using Shared.Dtos;
using System.Security.Claims;

namespace Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Instructor")]
    public class QuestionsController(IServiceManager serviceManager) : ControllerBase
    {
        private string InstructorId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        
        [HttpGet]
        public async Task<ActionResult<IEnumerable<QuestionDto>>> GetBankAsync()
            => Ok(await serviceManager.QuestionService.GetBankForInstructorAsync(InstructorId));

        [HttpPost]
        public async Task<ActionResult<QuestionDto>> AddQuestionToBankAsync(CreateQuestionDto dto)
            => Ok(await serviceManager.QuestionService.AddQuestionToBankAsync(InstructorId, dto));

        [HttpPut("{id:int}")]
        public async Task<ActionResult<QuestionDto>> UpdateQuestionAsync(int id, CreateQuestionDto dto)
            => Ok(await serviceManager.QuestionService.UpdateQuestionAsync(id, InstructorId, dto));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteQuestionAsync(int id)
        {
            await serviceManager.QuestionService.DeleteQuestionAsync(id, InstructorId);
            return NoContent();
        }
    }
}
