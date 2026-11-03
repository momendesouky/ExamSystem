using Domain.Entities.IdentityModule;

namespace Presistence.Data.Configurations
{
    public class RefreshTokenConfigurations : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            // Stored value is a SHA-256 hex digest (64 chars), so the raw token never hits the DB.
            builder.Property(x => x.Token).IsRequired().HasMaxLength(64);
            builder.HasIndex(x => x.Token).IsUnique();

            builder.Property(x => x.UserId).IsRequired().HasMaxLength(64);
            builder.Property(x => x.ReplacedByToken).HasMaxLength(64);

            // Deleting a user wipes their refresh tokens.
            builder.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
