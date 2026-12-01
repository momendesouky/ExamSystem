using AutoMapper;
using Domain.Contracts;
using Domain.Entities.ExamModule;
using Domain.Entities.IdentityModule;
using Domain.Entities.QuestionModule;
using Domain.Entities.SubjectModule;
using Domain.Exceptions;
using Services.Abstractions.Contracts;
using Services.Specifications;
using Microsoft.Extensions.Configuration;
using Shared.Dtos;
using System.Linq.Expressions;
namespace Services.Implementations
{
    internal class ExamService(IUnitOfWork _unitOfWork, IMapper _mapper, IConfiguration _configuration) : IExamService
    {
        private int DefaultDurationMinutes =>
            int.TryParse(_configuration["ExamSettings:DefaultDurationMinutes"], out var d) && d > 0 ? d : 30;

        private decimal DefaultPassingScore =>
            decimal.TryParse(_configuration["ExamSettings:DefaultPassingScore"], out var p) && p > 0 ? p : 60;

        private int MaxAttempts =>
            int.TryParse(_configuration["ExamSettings:MaxAttempts"], out var v) && v > 0 ? v : 3;

        // PassingScore is a percentage of the exam's total points (see ScoreHelper).
        private decimal ResolvePassingScore(decimal? requested)
        {
            var score = requested ?? DefaultPassingScore;
            if (score <= 0 || score > 100)
                throw new BadRequestException("Passing score is a percentage and must be between 1 and 100.");
            return score;
        }

        private static void ValidateDuration(int durationMinutes)
        {
            if (durationMinutes <= 0)
                throw new BadRequestException("Duration must be a positive number of minutes.");
        }

        private async Task<List<int>> GetInstructorSubjectsIdsAsync(string instructorId)
        {
            var relations = await _unitOfWork.GetRepository<InstructorSubject, int>()
                .GetAllAsync(new InstructorSubjectsSpecification(instructorId));
            return relations.Select(r => r.SubjectId).ToList();
        }
        public async Task<IEnumerable<ExamDto>> GetInstructorExamsAsync(string instructorId)
        {
            var exams = await _unitOfWork.GetRepository<Exam, int>()
                .GetAllAsync(new InstructorExamsSpecification(instructorId));
            return _mapper.Map<IEnumerable<ExamDto>>(exams);
        }
        public async Task<ExamDto> CreateExamAsync(string instructorId, string instructorName, CreateExamDto dto)
        {   
            if (dto.QuestionIds.Count == 0 && dto.Essays.Count == 0)
                throw new BadRequestException("An exam needs at least one question: pick MCQ/TrueFalse ids from the bank and/or write essay questions in 'essays'.");
            ValidateDuration(dto.DurationMinutes);
            var passingScore = ResolvePassingScore(dto.PassingScore);
            var subjectIds = await GetInstructorSubjectsIdsAsync(instructorId);
            var subject = await _unitOfWork.GetRepository<Domain.Entities.SubjectModule.Subject, int>().GetByIdAsync(dto.SubjectId)
                ?? throw new NotFoundException($"Subject with id {dto.SubjectId} not found.");

            if (!subjectIds.Contains(dto.SubjectId))
                throw new BadRequestException($"You are not an instructor in subject '{subject.Name}', so you can't create exams for it.");

            if (dto.Essays.Any(e => string.IsNullOrWhiteSpace(e.Text) || e.Points <= 0))
                throw new BadRequestException("Every essay question needs a text and a positive points value.");
            Expression<Func<Question, bool>> criteria = q => dto.QuestionIds.Contains(q.Id);
            var questions = (await _unitOfWork.GetRepository<Question, int>()
                .GetAllAsync(new QuestionWithChoicesSpecification(criteria))).ToList();
            var missingIds = dto.QuestionIds.Except(questions.Select(q => q.Id)).ToList();
            if (missingIds.Count > 0)
                throw new BadRequestException($"These questions do not exist in the bank: {string.Join(", ", missingIds)}");
            var wrongSubject = questions.Where(q => q.SubjectId != dto.SubjectId).Select(q => q.Id).ToList();
            if (wrongSubject.Count > 0)
                throw new BadRequestException($"An exam can mix question types but must stay in one subject: question(s) {string.Join(", ", wrongSubject)} belong to another subject.");

            var bankEssays = questions.Where(q => q.Type == QuestionType.Essay).Select(q => q.Id).ToList();
            if (bankEssays.Count > 0)
                throw new BadRequestException($"Question(s) {string.Join(", ", bankEssays)} are essays: essays are not chosen from the bank, the instructor writes them himself inside the exam (send them in 'essays').");
            var exam = new Exam
            {
                Title = dto.Title,
                SubjectId = dto.SubjectId,
                InstructorId = instructorId,
                InstructorName = instructorName,
                DurationMinutes = dto.DurationMinutes,
                PassingScore = passingScore,
                MaxAttempts = MaxAttempts,
                IsPublished = false
            };
            var examQuestions = new List<ExamQuestion>();
            int order = 1;
            foreach (var question in questions.Where(q => dto.QuestionIds.Contains(q.Id)).OrderBy(q => dto.QuestionIds.IndexOf(q.Id)))
                examQuestions.Add(new ExamQuestion { QuestionId = question.Id, Order = order++ });
            foreach (var essay in dto.Essays)
            {
                var question = new Question
                {
                    Text = essay.Text,
                    Type = QuestionType.Essay,
                    Points = essay.Points,
                    SubjectId = dto.SubjectId,
                    IsBank = false
                };
                await _unitOfWork.GetRepository<Question, int>().AddAsync(question);
                examQuestions.Add(new ExamQuestion { Question = question, Order = order++ });
            }
            exam.ExamQuestions = examQuestions;
            await _unitOfWork.GetRepository<Exam, int>().AddAsync(exam);
            await _unitOfWork.SaveChangesAsync();

            return _mapper.Map<ExamDto>(exam);
        }
        public async Task<ExamDto> GenerateExamAsync(int subjectId, int questionCount, string studentId, string studentName)
        {
            var subject = await _unitOfWork.GetRepository<Subject, int>().GetByIdAsync(subjectId)
                ?? throw new NotFoundException($"Subject with id {subjectId} not found.");
            if (questionCount <= 0) questionCount = 10;   
            Expression<Func<Question, bool>> criteria =
                q => q.SubjectId == subjectId && q.IsBank && q.Type != QuestionType.Essay;
            var bank = (await _unitOfWork.GetRepository<Question, int>()
                .GetAllAsync(new QuestionWithChoicesSpecification(criteria))).ToList();
            if (bank.Count == 0)
                throw new BadRequestException($"There are no MCQ/TrueFalse questions in the bank for subject '{subject.Name}' yet, so an exam can't be generated.");
            if (questionCount > bank.Count)
                questionCount = bank.Count; 
            var pickedAsArray = bank.ToArray();
            Random.Shared.Shuffle(pickedAsArray);
            var picked = pickedAsArray.Take(questionCount).ToList();
            var exam = new Exam
            {
                Title = $"Generated practice – {subject.Name}",
                SubjectId = subjectId,
                InstructorId = Exam.SystemInstructorId,
                InstructorName = "System Generated",
                DurationMinutes = DefaultDurationMinutes,
                PassingScore = DefaultPassingScore,
                MaxAttempts = MaxAttempts,
                IsPublished = true,   
                IsGenerated = true,
                ExamQuestions = picked
                    .Select((question, index) => new ExamQuestion { QuestionId = question.Id, Order = index + 1 })
                    .ToList()
            };
            await _unitOfWork.GetRepository<Exam, int>().AddAsync(exam);
            await _unitOfWork.SaveChangesAsync();
            return _mapper.Map<ExamDto>(exam);
        }
        public async Task<ExamDto> PublishExamAsync(int examId, string instructorId)
        {
            var exam = await _unitOfWork.GetRepository<Exam, int>().GetByIdAsync(new ExamFullSpecification(examId))
                ?? throw new NotFoundException($"Exam with id {examId} not found.");

            if (exam.InstructorId != instructorId)
                throw new BadRequestException("You can only publish your own exams.");

            if (exam.ExamQuestions.Count == 0)
                throw new BadRequestException("Add at least one question to the exam before publishing it.");
            exam.IsPublished = true;
            _unitOfWork.GetRepository<Exam, int>().Update(exam);
            await _unitOfWork.SaveChangesAsync();
            return _mapper.Map<ExamDto>(exam);
        }
        public async Task<IEnumerable<ExamDto>> GetAvailableExamsAsync()
        {
            var exams = await _unitOfWork.GetRepository<Exam, int>()
                .GetAllAsync(new AvailableExamsSpecification());
            return _mapper.Map<IEnumerable<ExamDto>>(exams);
        }
        public async Task<ExamDto> UpdateExamAsync(int examId, string instructorId, CreateExamDto dto, bool isAdmin = false)
        {
            var exam = await _unitOfWork.GetRepository<Exam, int>().GetByIdAsync(new ExamFullSpecification(examId))
                ?? throw new NotFoundException($"Exam with id {examId} not found.");
            if (!isAdmin && exam.InstructorId != instructorId)
                throw new BadRequestException("You can only update your own exams.");
            if (exam.IsPublished)
                throw new BadRequestException("Cannot update a published exam.");
            ValidateDuration(dto.DurationMinutes);
            var passingScore = ResolvePassingScore(dto.PassingScore);
            var subjectIds = await GetInstructorSubjectsIdsAsync(instructorId);
            var subject = await _unitOfWork.GetRepository<Domain.Entities.SubjectModule.Subject, int>().GetByIdAsync(dto.SubjectId)
                ?? throw new NotFoundException($"Subject with id {dto.SubjectId} not found.");
            if (!isAdmin && !subjectIds.Contains(dto.SubjectId))
                throw new BadRequestException($"You are not an instructor in subject '{subject.Name}'.");
            exam.Title = dto.Title;
            exam.SubjectId = dto.SubjectId;
            exam.Subject = subject;
            exam.DurationMinutes = dto.DurationMinutes;
            exam.PassingScore = passingScore;
            _unitOfWork.GetRepository<Exam, int>().Update(exam);
            await _unitOfWork.SaveChangesAsync();
            return _mapper.Map<ExamDto>(exam);
        }
        public async Task DeleteExamAsync(int examId, string instructorId, bool isAdmin = false)
        {
            var exam = await _unitOfWork.GetRepository<Exam, int>().GetByIdAsync(examId)
                ?? throw new NotFoundException($"Exam with id {examId} not found.");
            if (!isAdmin && exam.InstructorId != instructorId)
                throw new BadRequestException("You can only delete your own exams.");
            if (exam.IsPublished)
                throw new BadRequestException("Cannot delete a published exam.");
            _unitOfWork.GetRepository<Exam, int>().Delete(exam);
            await _unitOfWork.SaveChangesAsync();
        }
    }
}
