using System.Threading.Tasks;
using Shared.Dtos;
using System.Collections.Generic;

namespace Services.Abstractions.Contracts
{
    public interface IAuthService
    {
        Task<UserDto> RegisterAsync(RegisterDto dto);
        Task<UserDto> LoginAsync(LoginDto dto);
        Task<UserDto> RefreshTokenAsync();
        Task<bool> RevokeTokenAsync();
        Task<IEnumerable<DirectoryUserDto>> GetUsersAsync();
    }
}
