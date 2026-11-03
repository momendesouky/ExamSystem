using System;
using System.Collections.Generic;
using System.Text;

namespace Presistence.Data.Configurations
{
    public class ExamConfigurations : IEntityTypeConfiguration<Exam>
    {
        public void Configure(EntityTypeBuilder<Exam> builder)
        {
            builder.Property(e => e.Title).IsRequired().HasMaxLength(200);
            builder.Property(e => e.InstructorId).IsRequired().HasMaxLength(64);
            builder.Property(e => e.InstructorName).IsRequired().HasMaxLength(150);
            builder.Property(e => e.PassingScore).HasColumnType("decimal(6,2)");

            builder.HasOne(e => e.Subject)
                .WithMany()
                .HasForeignKey(e => e.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            
            builder.HasMany(e => e.ExamQuestions)
                .WithOne(eq => eq.Exam!)
                .HasForeignKey(eq => eq.ExamId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
