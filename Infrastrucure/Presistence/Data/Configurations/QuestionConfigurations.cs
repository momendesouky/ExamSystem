using System;
using System.Collections.Generic;
using System.Text;

namespace Presistence.Data.Configurations
{
    public class QuestionConfigurations : IEntityTypeConfiguration<Question>
    {
        public void Configure(EntityTypeBuilder<Question> builder)
        {
            builder.Property(q => q.Text).IsRequired();
            builder.Property(q => q.Points).HasColumnType("decimal(6,2)");

            builder.HasMany(q => q.Choices)
                .WithOne(c => c.Question!)
                .HasForeignKey(c => c.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(q => q.Subject)
                .WithMany()
                .HasForeignKey(q => q.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
