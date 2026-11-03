using System.Threading.Tasks;
using Shared.Dtos;

namespace Services.Abstractions.Contracts
{
    public interface IAuthService
    {
        Task<UserDto> RegisterAsync(RegisterDto dto);
        Task<UserDto> LoginAsync(LoginDto dto);
        Task<UserDto> RefreshTokenAsync(RefreshTokenDto dto);
        Task<bool> RevokeTokenAsync(RefreshTokenDto dto);
    }
}
