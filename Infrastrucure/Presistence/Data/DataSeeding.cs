using System.Text.Json;
using System.Text.Json.Serialization;
using Domain.Contracts;
using Domain.Entities.IdentityModule;
using Domain.Entities.QuestionModule;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace Presistence.Data
{
    public class DataSeeding(
        ExamDbContext _context,
        UserManager<AppUser> _userManager,
        RoleManager<IdentityRole> _roleManager,
        IConfiguration _configuration) : IDataSeeding
    {
        
        private record InstructorSeed(string UserName, string Email, string DisplayName, string Password, string Role, List<int> SubjectIds);
        private record StudentSeed(string UserName, string Email, string DisplayName, string Password);
        private record AdminSeed(string UserName, string Email, string DisplayName, string Password);
        private record ChoiceSeed(string Text, bool IsCorrect);
        private record QuestionSeed(string Text, QuestionType Type, decimal Points, int SubjectId, List<QuestionSeedChoice> Choices);
        
        private record QuestionSeedChoice(string Text, bool IsCorrect);
        private record ExamSeed(string Title, int SubjectId, string InstructorUserName, int DurationMinutes, decimal PassingScore, List<int> QuestionIds, bool IsPublished);

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            Converters = { new JsonStringEnumConverter() },
            PropertyNameCaseInsensitive = true
        };

        public async Task SeedDataAsync()
        {
            try
            {
                var pendingmigrations = await _context.Database.GetPendingMigrationsAsync();
                if (pendingmigrations.Any())
                {
                    await _context.Database.MigrateAsync();
                }
                await SeedRolesAsync();
                await SeedAdminsAsync();
                await SeedSubjectsAsync();
                await SeedInstructorsAsync();
                await SeedStudentsAsync();
                await SeedQuestionsAsync();
                await SeedExamsAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred while seeding the database: {ex.Message}");
            }
        }

        private async Task SeedRolesAsync()
        {
            foreach (var roleName in new[] { "Student", "Instructor", "Admin" })
            {
                if (!await _roleManager.RoleExistsAsync(roleName))
                    await _roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        private async Task SeedAdminsAsync()
        {
            var adminsData = File.OpenRead("../Infrastrucure/Presistence/Data/DataSeed/admin.json");
            var admins = await JsonSerializer.DeserializeAsync<List<AdminSeed>>(adminsData, _jsonOptions);
            if (admins == null) return;
            foreach (var admin in admins)
            {
                var user = await _userManager.FindByEmailAsync(admin.Email);
                if (user is null)
                {
                    user = new AppUser
                    {
                        UserName = admin.UserName,
                        Email = admin.Email,
                        DisplayName = admin.DisplayName
                    };
                    var result = await _userManager.CreateAsync(user, admin.Password);
                    if (!result.Succeeded)
                    {
                        Console.WriteLine($"Could not seed admin {admin.Email}: {string.Join(" | ", result.Errors.Select(e => e.Description))}");
                        continue;
                    }
                }
                if (!await _userManager.IsInRoleAsync(user, "Admin"))
                    await _userManager.AddToRoleAsync(user, "Admin");
            }
        }

        private async Task SeedSubjectsAsync()
        {
            if (!_context.Subjects.Any())
            {
                var subjectsData = File.OpenRead("../Infrastrucure/Presistence/Data/DataSeed/subjects.json");
                var subjects = await JsonSerializer.DeserializeAsync<List<Subject>>(subjectsData, _jsonOptions);
                if (subjects != null && subjects.Count > 0)
                    await _context.Subjects.AddRangeAsync(subjects);
                await _context.SaveChangesAsync();
            }
        }

        private async Task SeedInstructorsAsync()
        {
            if (_userManager.Users.Any(u => u.Email!.EndsWith("@exam.com") && u.UserName!.StartsWith("instructor")))
                return;

            var instructorsData = File.OpenRead("../Infrastrucure/Presistence/Data/DataSeed/instructors.json");
            var instructors = await JsonSerializer.DeserializeAsync<List<InstructorSeed>>(instructorsData, _jsonOptions);
            if (instructors == null) return;

            int.TryParse(_configuration["ExamSettings:MaxAttempts"], out var maxAttempts);
            if (maxAttempts <= 0) maxAttempts = 3;

            foreach (var instructor in instructors)
            {
                var user = new AppUser
                {
                    UserName = instructor.UserName,
                    Email = instructor.Email,
                    DisplayName = instructor.DisplayName
                };
                var result = await _userManager.CreateAsync(user, instructor.Password);
                if (!result.Succeeded) continue;
                await _userManager.AddToRoleAsync(user, instructor.Role);
                foreach (var subjectId in instructor.SubjectIds)
                {
                    await _context.InstructorSubjects.AddAsync(new InstructorSubject
                    {
                        InstructorId = user.Id,
                        SubjectId = subjectId
                    });
                }
                await _context.SaveChangesAsync();
            }
        }
        private async Task SeedStudentsAsync()
        {
            var studentsData = File.OpenRead("../Infrastrucure/Presistence/Data/DataSeed/students.json");
            var students = await JsonSerializer.DeserializeAsync<List<StudentSeed>>(studentsData, _jsonOptions);
            if (students == null) return;
            foreach (var student in students)
            {
                if (await _userManager.FindByEmailAsync(student.Email) is not null)
                    continue;
                var user = new AppUser
                {
                    UserName = student.UserName,
                    Email = student.Email,
                    DisplayName = student.DisplayName
                };
                var result = await _userManager.CreateAsync(user, student.Password);
                if (result.Succeeded)
                    await _userManager.AddToRoleAsync(user, "Student");
            }
            await _context.SaveChangesAsync();
        }
        private async Task SeedQuestionsAsync()
        {
            if (!_context.Questions.Any())
            {
                var questionsData = File.OpenRead("../Infrastrucure/Presistence/Data/DataSeed/questions.json");
                var questions = await JsonSerializer.DeserializeAsync<List<QuestionSeed>>(questionsData, _jsonOptions);
                if (questions != null && questions.Count > 0)
                {
                    foreach (var question in questions)
                    {
                        await _context.Questions.AddAsync(new Question
                        {
                            Text = question.Text,
                            Type = question.Type,
                            Points = question.Points,
                            SubjectId = question.SubjectId,
                            
                            IsBank = question.Type != QuestionType.Essay,
                            Choices = question.Choices.Select(c => new Choice
                            {
                                Text = c.Text,
                                IsCorrect = c.IsCorrect
                            }).ToList()
                        });
                    }
                    await _context.SaveChangesAsync();
                }
            }
        }

        private async Task SeedExamsAsync()
        {
            if (_context.Exams.Any()) return;
            var examsData = File.OpenRead("../Infrastrucure/Presistence/Data/DataSeed/exams.json");
            var exams = await JsonSerializer.DeserializeAsync<List<ExamSeed>>(examsData, _jsonOptions);
            if (exams == null) return;

            int.TryParse(_configuration["ExamSettings:MaxAttempts"], out var maxAttempts);
            if (maxAttempts <= 0) maxAttempts = 3;
            foreach (var examSeed in exams)
            {
                var instructor = await _userManager.FindByNameAsync(examSeed.InstructorUserName);
                if (instructor is null) continue;
                await _context.Exams.AddAsync(new Exam
                {
                    Title = examSeed.Title,
                    SubjectId = examSeed.SubjectId,
                    InstructorId = instructor.Id,
                    InstructorName = instructor.DisplayName ?? instructor.UserName,
                    DurationMinutes = examSeed.DurationMinutes,
                    PassingScore = examSeed.PassingScore,
                    MaxAttempts = maxAttempts,
                    IsPublished = examSeed.IsPublished,
                    ExamQuestions = examSeed.QuestionIds
                        .Select((questionId, index) => new ExamQuestion
                        {
                            QuestionId = questionId,
                            Order = index + 1
                        })
                        .ToList()
                });
            }
            await _context.SaveChangesAsync();
        }
    }
}
