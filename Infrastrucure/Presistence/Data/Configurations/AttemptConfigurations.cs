using System;
using System.Collections.Generic;
using System.Text;

namespace Presistence.Data.Configurations
{
    public class AttemptConfigurations : IEntityTypeConfiguration<Attempt>
    {
        public void Configure(EntityTypeBuilder<Attempt> builder)
        {
            builder.Property(a => a.AutoScore).HasColumnType("decimal(6,2)");
            builder.Property(a => a.FinalScore).HasColumnType("decimal(6,2)");
            builder.Property(a => a.StudentId).IsRequired().HasMaxLength(64);
            builder.Property(a => a.StudentName).IsRequired().HasMaxLength(150);
            builder.HasIndex(a => new { a.ExamId, a.StudentId, a.AttemptNumber }).IsUnique();

            builder.HasOne(a => a.Exam)
                .WithMany()
                .HasForeignKey(a => a.ExamId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(a => a.Answers)
                .WithOne(aa => aa.Attempt!)
                .HasForeignKey(aa => aa.AttemptId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
