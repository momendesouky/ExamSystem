using Domain.Entities.IdentityModule;

namespace Services.Specifications
{
    internal class RefreshTokenSpecification : BaseSpecifications<RefreshToken, int>
    {
        public RefreshTokenSpecification(string tokenHash)
            : base(rt => rt.Token == tokenHash)
        {
        }
    }
}
