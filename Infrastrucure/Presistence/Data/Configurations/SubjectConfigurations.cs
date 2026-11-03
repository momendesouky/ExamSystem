using System;
using System.Collections.Generic;
using System.Text;

namespace Presistence.Data.Configurations
{
    public class SubjectConfigurations : IEntityTypeConfiguration<Subject>
    {
        public void Configure(EntityTypeBuilder<Subject> builder)
        {
            builder.Property(s => s.Name).IsRequired().HasMaxLength(100);
        }
    }
}
