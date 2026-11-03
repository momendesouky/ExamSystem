using System;
using System.Collections.Generic;
using System.Text;

namespace Presistence.Data.Configurations
{
    public class AttemptAnswerConfigurations : IEntityTypeConfiguration<AttemptAnswer>
    {
        public void Configure(EntityTypeBuilder<AttemptAnswer> builder)
        {
            builder.Property(a => a.EssayScore).HasColumnType("decimal(6,2)");

            
            builder.HasOne(aa => aa.Question)
                .WithMany()
                .HasForeignKey(aa => aa.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(aa => aa.Choice)
                .WithMany()
                .HasForeignKey(aa => aa.ChoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
