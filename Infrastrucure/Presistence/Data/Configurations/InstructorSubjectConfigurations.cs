using System;
using System.Collections.Generic;
using System.Text;

namespace Presistence.Data.Configurations
{
    public class InstructorSubjectConfigurations : IEntityTypeConfiguration<InstructorSubject>
    {
        public void Configure(EntityTypeBuilder<InstructorSubject> builder)
        {
            builder.HasIndex(x => new { x.InstructorId, x.SubjectId }).IsUnique();

            builder.Property(x => x.InstructorId).IsRequired().HasMaxLength(64);

            builder.HasOne(x => x.Subject)
                .WithMany()
                .HasForeignKey(x => x.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
