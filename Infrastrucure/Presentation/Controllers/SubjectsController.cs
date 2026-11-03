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
    }
}
