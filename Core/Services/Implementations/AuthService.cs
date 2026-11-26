using AutoMapper;
using Domain.Contracts;
using Domain.Entities.IdentityModule;
using Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Services.Abstractions.Contracts;
using Services.Specifications;
using Shared.Dtos;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Services.Implementations
{
    internal class AuthService(
        UserManager<AppUser> _userManager,
        IConfiguration _configuration,
        IUnitOfWork _unitOfWork,
        IHttpContextAccessor _httpContextAccessor) : IAuthService
    {
        private const string AccessTokenCookieName = "access_token";
        private const string RefreshTokenCookieName = "refresh_token";

        private CookieOptions BuildAuthCookieOptions(DateTime expires)
        {
            var isDevelopment = string.Equals(_configuration["ASPNETCORE_ENVIRONMENT"], "Development", StringComparison.OrdinalIgnoreCase);
            return new CookieOptions
            {
                HttpOnly = true,
                Secure = !isDevelopment,
                SameSite = isDevelopment ? SameSiteMode.Lax : SameSiteMode.None,
                Expires = expires,
                Path = "/",
            };
        }

        private void SetAuthCookies(string accessToken, string refreshToken, DateTime accessTokenExpires, DateTime refreshTokenExpires)
        {
            var context = _httpContextAccessor.HttpContext;
            if (context is null)
                return;
            context.Response.Cookies.Append(AccessTokenCookieName, accessToken, BuildAuthCookieOptions(accessTokenExpires));
            context.Response.Cookies.Append(RefreshTokenCookieName, refreshToken, BuildAuthCookieOptions(refreshTokenExpires));
        }

        private string? GetRefreshTokenFromCookie()
        {
            var context = _httpContextAccessor.HttpContext;
            return context?.Request.Cookies[RefreshTokenCookieName];
        }
        public async Task<UserDto> RegisterAsync(RegisterDto dto)
        {
            if (await _userManager.FindByEmailAsync(dto.Email) is not null)
                throw new BadRequestException("This email is already registered.");

            var user = new AppUser
            {
                DisplayName = dto.DisplayName,
                UserName = dto.Email,
                Email = dto.Email
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
                throw new BadRequestException(string.Join(" | ", result.Errors.Select(e => e.Description)));
            await _userManager.AddToRoleAsync(user, "Student");
            return await CreateUserDtoAsync(user);
        }

        public async Task<UserDto> LoginAsync(LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email)
                ?? throw new NotFoundException("Wrong email or password.");
            var isPasswordValid = await _userManager.CheckPasswordAsync(user, dto.Password);
            if (!isPasswordValid)
                throw new BadRequestException("Wrong email or password.");
            return await CreateUserDtoAsync(user);
        }
        public async Task<UserDto> RefreshTokenAsync()
        {
            var token = GetRefreshTokenFromCookie();
            if (string.IsNullOrEmpty(token))
                throw new Domain.Exceptions.BadRequestException("Invalid refresh token.");

            var tokens = _unitOfWork.GetRepository<RefreshToken, int>();

            var storedToken = await tokens.GetByIdAsync(new RefreshTokenSpecification(HashToken(token)))
                ?? throw new Domain.Exceptions.BadRequestException("Invalid refresh token.");
            if (storedToken.IsRevoked)
                throw new Domain.Exceptions.BadRequestException("Revoked refresh token.");
            if (storedToken.IsExpired)
                throw new Domain.Exceptions.BadRequestException("Expired refresh token — please sign in again.");
            var user = await _userManager.FindByIdAsync(storedToken.UserId)
                ?? throw new BadRequestException("Invalid refresh token.");
            return await CreateUserDtoAsync(user, storedToken);
        }
        public async Task<bool> RevokeTokenAsync()
        {
            var token = GetRefreshTokenFromCookie();
            if (string.IsNullOrEmpty(token))
                return false;

            var tokens = _unitOfWork.GetRepository<RefreshToken, int>();
            var storedToken = await tokens.GetByIdAsync(new RefreshTokenSpecification(HashToken(token)));
            if (storedToken is null || storedToken.IsRevoked)
                return false;
            storedToken.RevokedOn = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<DirectoryUserDto>> GetUsersAsync()
        {
            var users = _userManager.Users.OrderBy(user => user.DisplayName).ToList();
            var result = new List<DirectoryUserDto>();
            foreach (var user in users)
            {
                result.Add(new DirectoryUserDto
                {
                    Id = user.Id,
                    DisplayName = user.DisplayName ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    Roles = (await _userManager.GetRolesAsync(user)).ToList()
                });
            }
            return result;
        }

        private async Task<UserDto> CreateUserDtoAsync(AppUser user, RefreshToken? previousToken = null)
        {
            var roles = (await _userManager.GetRolesAsync(user)).ToList();
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Email, user.Email ?? string.Empty),
                new(ClaimTypes.Name, user.DisplayName ?? string.Empty)
            };
            foreach (var role in roles)
                claims.Add(new Claim(ClaimTypes.Role, role));
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
            var accessTokenExpires = DateTime.UtcNow.AddMinutes(TryParseOrDefault(_configuration["Jwt:DurationInMinutes"], 15));
            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: accessTokenExpires,
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256Signature));
            var rawRefreshToken = GenerateRawRefreshToken();
            var tokensRepository = _unitOfWork.GetRepository<RefreshToken, int>();
            var refreshDurationInDays = TryParseOrDefault(_configuration["Jwt:RefreshDurationInDays"], 7);
            var refreshTokenExpiresOn = DateTime.UtcNow.AddDays(refreshDurationInDays);

            await tokensRepository.AddAsync(new RefreshToken
            {
                Token = HashToken(rawRefreshToken),
                UserId = user.Id,
                CreatedOn = DateTime.UtcNow,
                ExpiresOn = refreshTokenExpiresOn
            });

            if (previousToken is not null)
            {
                previousToken.RevokedOn = DateTime.UtcNow;
                previousToken.ReplacedByToken = HashToken(rawRefreshToken);
            }
            await _unitOfWork.SaveChangesAsync();

            var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
            SetAuthCookies(accessToken, rawRefreshToken, accessTokenExpires, refreshTokenExpiresOn);

            return new UserDto
            {
                Id = user.Id,
                DisplayName = user.DisplayName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                Roles = roles,
                RefreshTokenExpiresOn = refreshTokenExpiresOn
            };
        }
        private int TryParseOrDefault(string? value, int fallback)
            => int.TryParse(value, out var parsed) && parsed > 0 ? parsed : fallback;

        private static string GenerateRawRefreshToken()
            => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        private static string HashToken(string rawToken)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
    }
}
