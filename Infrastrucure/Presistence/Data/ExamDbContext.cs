using System.Reflection;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Presistence.Data
{
    public class ExamDbContext(DbContextOptions<ExamDbContext> options)
        : IdentityDbContext<AppUser>(options)
    {

        public DbSet<Subject> Subjects { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<Exam> Exams { get; set; }
        public DbSet<ExamQuestion> ExamQuestions { get; set; }
        public DbSet<Attempt> Attempts { get; set; }
        public DbSet<AttemptAnswer> AttemptAnswers { get; set; }
        public DbSet<InstructorSubject> InstructorSubjects { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AssemblyRefrence).Assembly);
            base.OnModelCreating(modelBuilder);
        }
    }
}
