using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Abstractions.Contracts;
using Shared.Dtos;
using System.Security.Claims;

namespace Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Student")]
    public class AttemptsController(IServiceManager serviceManager) : ControllerBase
    {
        private string StudentId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        private string StudentName => User.FindFirstValue(ClaimTypes.Name)!;

        
        [HttpPost("start/{examId:int}")]
        public async Task<ActionResult<ExamForTakingDto>> StartAttemptAsync(int examId)
            => Ok(await serviceManager.AttemptService.StartAttemptAsync(examId, StudentId, StudentName));

        
        [HttpPost("generate/{subjectId:int}")]
        public async Task<ActionResult<ExamForTakingDto>> GenerateExamAsync(int subjectId, [FromQuery] int count = 10)
            => Ok(await serviceManager.AttemptService.GenerateExamAsync(subjectId, count, StudentId, StudentName));

        
        [HttpGet("{attemptId:int}")]
        public async Task<ActionResult<ExamForTakingDto>> GetAttemptForTakingAsync(int attemptId)
            => Ok(await serviceManager.AttemptService.GetAttemptForTakingAsync(attemptId, StudentId));

        
        [HttpPost("{attemptId:int}/submit")]
        public async Task<ActionResult<SubmitResultDto>> SubmitAttemptAsync(int attemptId, SubmitAttemptDto dto)
            => Ok(await serviceManager.AttemptService.SubmitAttemptAsync(attemptId, StudentId, dto));

        
        [HttpGet("mine")]
        public async Task<ActionResult<IEnumerable<AttemptDto>>> GetMyAttemptsAsync()
            => Ok(await serviceManager.AttemptService.GetMyAttemptsAsync(StudentId));
    }
}
