using Domain.Entities.IdentityModule;

namespace Presistence.Data.Configurations
{
    public class RefreshTokenConfigurations : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.Property(x => x.Token).IsRequired().HasMaxLength(64);
            builder.HasIndex(x => x.Token).IsUnique();

            builder.Property(x => x.UserId).IsRequired().HasMaxLength(450);
            builder.Property(x => x.ReplacedByToken).HasMaxLength(64);

            builder.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
