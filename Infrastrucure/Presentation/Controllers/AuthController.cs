using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Services.Abstractions.Contracts;
using Shared.Dtos;

namespace Presentation.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController(IServiceManager serviceManager, IConfiguration configuration) : ControllerBase
    {
        private const string AccessTokenCookieName = "access_token";
        private const string RefreshTokenCookieName = "refresh_token";

        private CookieOptions BuildAuthCookieOptions()
        {
            var isDevelopment = string.Equals(configuration["ASPNETCORE_ENVIRONMENT"], "Development", StringComparison.OrdinalIgnoreCase);
            return new CookieOptions
            {
                HttpOnly = true,
                Secure = !isDevelopment,
                SameSite = isDevelopment ? SameSiteMode.Lax : SameSiteMode.None,
                Path = "/",
            };
        }

        [HttpPost("register")]
        public async Task<ActionResult<UserDto>> RegisterAsync(RegisterDto dto)
            => Ok(await serviceManager.AuthService.RegisterAsync(dto));

        [HttpPost("login")]
        public async Task<ActionResult<UserDto>> LoginAsync(LoginDto dto)
            => Ok(await serviceManager.AuthService.LoginAsync(dto));

        [HttpGet("users")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<DirectoryUserDto>>> GetUsersAsync()
            => Ok(await serviceManager.AuthService.GetUsersAsync());

        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<ActionResult<UserDto>> RefreshTokenAsync()
            => Ok(await serviceManager.AuthService.RefreshTokenAsync());

        [HttpPost("logout")]
        [AllowAnonymous]
        public async Task<IActionResult> LogoutAsync()
        {
            await serviceManager.AuthService.RevokeTokenAsync();

            Response.Cookies.Delete(AccessTokenCookieName, BuildAuthCookieOptions());
            Response.Cookies.Delete(RefreshTokenCookieName, BuildAuthCookieOptions());
            return NoContent();
        }
    }
}
