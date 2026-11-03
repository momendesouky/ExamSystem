using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services.Abstractions.Contracts;
using Shared.Dtos;

namespace Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController(IServiceManager serviceManager) : ControllerBase
    {

        [HttpPost("register")]
        public async Task<ActionResult<UserDto>> RegisterAsync(RegisterDto dto)
            => Ok(await serviceManager.AuthService.RegisterAsync(dto));

        [HttpPost("login")]
        public async Task<ActionResult<UserDto>> LoginAsync(LoginDto dto)
            => Ok(await serviceManager.AuthService.LoginAsync(dto));

        /// <summary>
        /// Exchanges a valid refresh token for a new access + refresh token pair (token rotation).
        /// </summary>
        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<ActionResult<UserDto>> RefreshTokenAsync(RefreshTokenDto dto)
            => Ok(await serviceManager.AuthService.RefreshTokenAsync(dto));

        /// <summary>
        /// Revokes the given refresh token so it can no longer be used (server-side sign-out).
        /// Always returns 204 — logging out with an unknown/old token is a no-op.
        /// </summary>
        [HttpPost("logout")]
        [AllowAnonymous]
        public async Task<IActionResult> LogoutAsync(RefreshTokenDto dto)
        {
            await serviceManager.AuthService.RevokeTokenAsync(dto);
            return NoContent();
        }
    }
}
