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
    public class ReviewController(IServiceManager serviceManager) : ControllerBase
    {
        private string InstructorId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        
        [HttpGet("exams/{examId:int}/attempts")]
        public async Task<ActionResult<IEnumerable<ReviewAttemptDto>>> GetAttemptsToReviewAsync(int examId)
            => Ok(await serviceManager.ReviewService.GetAttemptsToReviewAsync(examId, InstructorId));

        
        [HttpGet("attempts/{attemptId:int}")]
        public async Task<ActionResult<ReviewAttemptDto>> GetAttemptForReviewAsync(int attemptId)
            => Ok(await serviceManager.ReviewService.GetAttemptForReviewAsync(attemptId, InstructorId));

        
        [HttpPost("attempts/{attemptId:int}/grade")]
        public async Task<IActionResult> GradeEssayAnswersAsync(int attemptId, List<GradeEssayDto> grades)
        {
            await serviceManager.ReviewService.GradeEssayAnswersAsync(attemptId, InstructorId, grades);
            return Ok(new { message = "Essay answers graded." });
        }

        
        [HttpPost("attempts/{attemptId:int}/finalize")]
        public async Task<ActionResult<AttemptDto>> FinalizeAttemptAsync(int attemptId)
            => Ok(await serviceManager.ReviewService.FinalizeAttemptAsync(attemptId, InstructorId));
    }
}
