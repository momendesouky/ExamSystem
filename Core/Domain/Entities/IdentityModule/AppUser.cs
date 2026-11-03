using Microsoft.AspNetCore.Identity;

namespace Domain.Entities.IdentityModule
{
    public class AppUser : IdentityUser
    {
        public string? DisplayName { get; set; }
    }
}
