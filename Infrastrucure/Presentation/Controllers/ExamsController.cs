using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Abstractions.Contracts;
using Shared.Dtos;
using System.Security.Claims;

namespace Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ExamsController(IServiceManager serviceManager) : ControllerBase
    {
        private string InstructorId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        private string InstructorName => User.FindFirstValue(ClaimTypes.Name)!;

        
        [HttpGet("my")]
        [Authorize(Roles = "Instructor")]
        public async Task<ActionResult<IEnumerable<ExamDto>>> GetMyExamsAsync()
            => Ok(await serviceManager.ExamService.GetInstructorExamsAsync(InstructorId));

        
        [HttpPost]
        [Authorize(Roles = "Instructor")]
        public async Task<ActionResult<ExamDto>> CreateExamAsync(CreateExamDto dto)
            => Ok(await serviceManager.ExamService.CreateExamAsync(InstructorId, InstructorName, dto));

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<ActionResult<ExamDto>> UpdateExamAsync(int id, CreateExamDto dto)
            => Ok(await serviceManager.ExamService.UpdateExamAsync(id, InstructorId, dto, User.IsInRole("Admin")));

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Instructor,Admin")]
        public async Task<IActionResult> DeleteExamAsync(int id)
        {
            await serviceManager.ExamService.DeleteExamAsync(id, InstructorId, User.IsInRole("Admin"));
            return NoContent();
        }

        
        [HttpPatch("{id:int}/publish")]
        [Authorize(Roles = "Instructor")]
        public async Task<ActionResult<ExamDto>> PublishExamAsync(int id)
            => Ok(await serviceManager.ExamService.PublishExamAsync(id, InstructorId));

        
        [HttpGet("available")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<ExamDto>>> GetAvailableExamsAsync()
            => Ok(await serviceManager.ExamService.GetAvailableExamsAsync());

        [HttpPost("generate/{subjectId:int}")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<ExamDto>> GenerateExamAsync(int subjectId, [FromQuery] int count = 10)
        {
            var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var studentName = User.FindFirstValue(ClaimTypes.Name)!;
            return Ok(await serviceManager.ExamService.GenerateExamAsync(subjectId, count, studentId, studentName));
        }
    }
}
