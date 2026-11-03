using AutoMapper;
using Domain.Contracts;
using Domain.Entities.IdentityModule;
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
        IUnitOfWork _unitOfWork) : IAuthService
    {
        public async Task<UserDto> RegisterAsync(RegisterDto dto)
        {
            if (await _userManager.FindByEmailAsync(dto.Email) is not null)
                throw new Domain.Exceptions.BadRequestException("This email is already registered.");

            var user = new AppUser
            {
                DisplayName = dto.DisplayName,
                UserName = dto.Email,
                Email = dto.Email
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (!result.Succeeded)
                throw new Domain.Exceptions.BadRequestException(string.Join(" | ", result.Errors.Select(e => e.Description)));

            await _userManager.AddToRoleAsync(user, "Student");

            return await CreateUserDtoAsync(user);
        }

        public async Task<UserDto> LoginAsync(LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email)
                ?? throw new Domain.Exceptions.NotFoundException("Wrong email or password.");

            var isPasswordValid = await _userManager.CheckPasswordAsync(user, dto.Password);
            if (!isPasswordValid)
                throw new Domain.Exceptions.BadRequestException("Wrong email or password.");

            return await CreateUserDtoAsync(user);
        }

        public async Task<UserDto> RefreshTokenAsync(RefreshTokenDto dto)
        {
            var tokens = _unitOfWork.GetRepository<RefreshToken, int>();

            var storedToken = await tokens.GetByIdAsync(new RefreshTokenSpecification(HashToken(dto.Token)))
                ?? throw new Domain.Exceptions.BadRequestException("Invalid refresh token.");

            if (storedToken.IsRevoked)
                throw new Domain.Exceptions.BadRequestException("Revoked refresh token.");
            if (storedToken.IsExpired)
                throw new Domain.Exceptions.BadRequestException("Expired refresh token — please sign in again.");

            var user = await _userManager.FindByIdAsync(storedToken.UserId)
                ?? throw new Domain.Exceptions.BadRequestException("Invalid refresh token.");

            return await CreateUserDtoAsync(user, storedToken);
        }

        public async Task<bool> RevokeTokenAsync(RefreshTokenDto dto)
        {
            var tokens = _unitOfWork.GetRepository<RefreshToken, int>();

            var storedToken = await tokens.GetByIdAsync(new RefreshTokenSpecification(HashToken(dto.Token)));
            if (storedToken is null || storedToken.IsRevoked)
                return false;

            storedToken.RevokedOn = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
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
            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(TryParseOrDefault(_configuration["Jwt:DurationInMinutes"], 30)),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256Signature));

            // Rotate: revoke the token that was just used and replace it with a fresh one.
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

            return new UserDto
            {
                Id = user.Id,
                DisplayName = user.DisplayName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                Roles = roles,
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                RefreshToken = rawRefreshToken,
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
