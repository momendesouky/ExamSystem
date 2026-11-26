using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Abstractions.Contracts;
using Shared.Dtos;

namespace Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SubjectsController(IServiceManager serviceManager) : ControllerBase
    {
        [HttpGet] 
        [Authorize]
        public async Task<ActionResult<IEnumerable<SubjectDto>>> GetAllSubjectsAsync()
            => Ok(await serviceManager.SubjectService.GetAllSubjectsAsync());

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<SubjectDto>> CreateSubjectAsync(SubjectDto dto)
            => Ok(await serviceManager.SubjectService.CreateSubjectAsync(dto));

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<SubjectDto>> UpdateSubjectAsync(int id, SubjectDto dto)
            => Ok(await serviceManager.SubjectService.UpdateSubjectAsync(id, dto));

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteSubjectAsync(int id)
        {
            await serviceManager.SubjectService.DeleteSubjectAsync(id);
            return NoContent();
        }
    }
}
