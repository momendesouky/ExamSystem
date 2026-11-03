using AutoMapper;
using Domain.Contracts;
using Domain.Entities.AttemptModule;
using Domain.Entities.ExamModule;
using Domain.Entities.QuestionModule;
using Domain.Exceptions;
using Microsoft.Extensions.Configuration;
using Services.Abstractions.Contracts;
using Services.Specifications;
using Shared.Dtos;
using System.Linq.Expressions;

namespace Services.Implementations
{
    internal class AttemptService(IUnitOfWork _unitOfWork, IMapper _mapper, IConfiguration _configuration) : IAttemptService
    {
        private int MaxAttempts =>
            int.TryParse(_configuration["ExamSettings:MaxAttempts"], out var v) && v > 0 ? v : 3;

        private int DefaultDurationMinutes =>
            int.TryParse(_configuration["ExamSettings:DefaultDurationMinutes"], out var d) && d > 0 ? d : 30;

        private decimal DefaultPassingScore =>
            decimal.TryParse(_configuration["ExamSettings:DefaultPassingScore"], out var p) && p > 0 ? p : 60;

        private async Task<Exam> LoadExamFullAsync(int examId)
        {
            return await _unitOfWork.GetRepository<Exam, int>().GetByIdAsync(new ExamFullSpecification(examId))
                ?? throw new NotFoundException($"Exam with id {examId} not found.");
        }

        private async Task<Attempt> LoadAttemptAsync(int attemptId, string studentId)
        {
            var attempt = await _unitOfWork.GetRepository<Attempt, int>().GetByIdAsync(new AttemptFullSpecification(attemptId))
                ?? throw new NotFoundException($"Attempt with id {attemptId} not found.");

            if (attempt.StudentId != studentId)
                throw new NotFoundException($"Attempt with id {attemptId} not found."); 

            return attempt;
        }

        private static Dictionary<int, int> BuildOrderMap(string? questionOrder)
        {
            var map = new Dictionary<int, int>();
            if (string.IsNullOrWhiteSpace(questionOrder)) return map;

            var ids = questionOrder.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < ids.Length; i++)
            {
                if (int.TryParse(ids[i], out var id) && !map.ContainsKey(id))
                    map[id] = i;
            }
            return map;
        }

        private static ExamForTakingDto BuildForTaking(Attempt attempt, Exam exam)
        {
            var elapsed = DateTime.UtcNow - attempt.StartedAt;
            var remaining = Math.Max(0, exam.DurationMinutes - (int)elapsed.TotalMinutes);
            
            var orderMap = BuildOrderMap(attempt.QuestionOrder);

            var dto = new ExamForTakingDto
            {
                AttemptId = attempt.Id,
                AttemptNumber = attempt.AttemptNumber,
                ExamId = exam.Id,
                Title = exam.Title ?? string.Empty,
                DurationMinutes = exam.DurationMinutes,
                RemainingMinutes = remaining,
                Questions = exam.ExamQuestions
                    .Select(eq => (ExamQuestion: eq, Question: eq.Question!))
                    .OrderBy(x => orderMap.TryGetValue(x.Question.Id, out var pos) ? pos : int.MaxValue)
                    .ThenBy(x => x.ExamQuestion.Order)
                    .Select(x => new QuestionForStudentDto
                    {
                        Id = x.Question.Id,
                        Text = x.Question.Text ?? string.Empty,
                        Type = x.Question.Type.ToString(),
                        Points = x.Question.Points,
                        Choices = x.Question.Choices
                            .Select(c => new ChoiceForStudentDto { Id = c.Id, Text = c.Text ?? string.Empty })
                            .ToList()  
                    })
                    .ToList()
            };
            return dto;
        }

        public async Task<ExamForTakingDto> StartAttemptAsync(int examId, string studentId, string studentName)
        {
            var exam = await LoadExamFullAsync(examId);
            if (!exam.IsPublished)
                throw new BadRequestException("This exam is not published yet.");

            var previous = (await _unitOfWork.GetRepository<Attempt, int>()
                .GetAllAsync(new StudentAttemptsOfExamSpecification(studentId, examId))).ToList();

            var inProgress = previous.FirstOrDefault(a => a.Status == AttemptStatus.InProgress);
            if (inProgress is not null)
                return BuildForTaking(inProgress, exam); 

            if (previous.Count >= Math.Max(exam.MaxAttempts, 1))
                throw new BadRequestException($"You have used all {exam.MaxAttempts} attempts for this exam.");

            var attempt = new Attempt
            {
                ExamId = examId,
                StudentId = studentId,
                StudentName = studentName,
                AttemptNumber = previous.Count + 1,
                StartedAt = DateTime.UtcNow,
                Status = AttemptStatus.InProgress
            };

            
            var questionIds = exam.ExamQuestions.Select(eq => eq.Question!.Id).ToArray();
            Random.Shared.Shuffle(questionIds);
            attempt.QuestionOrder = string.Join(",", questionIds);

            await _unitOfWork.GetRepository<Attempt, int>().AddAsync(attempt);
            await _unitOfWork.SaveChangesAsync();

            return BuildForTaking(attempt, exam);
        }

        public async Task<ExamForTakingDto> GenerateExamAsync(int subjectId, int questionCount, string studentId, string studentName)
        {
            var subject = await _unitOfWork.GetRepository<Domain.Entities.SubjectModule.Subject, int>().GetByIdAsync(subjectId)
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

            return await StartAttemptAsync(exam.Id, studentId, studentName);
        }

        public async Task<ExamForTakingDto> GetAttemptForTakingAsync(int attemptId, string studentId)
        {
            var attempt = await LoadAttemptAsync(attemptId, studentId);
            if (attempt.Status != AttemptStatus.InProgress)
                throw new BadRequestException("This attempt is already submitted.");

            var exam = await LoadExamFullAsync(attempt.ExamId);
            return BuildForTaking(attempt, exam);
        }

        public async Task<SubmitResultDto> SubmitAttemptAsync(int attemptId, string studentId, SubmitAttemptDto dto)
        {
            var attempt = await LoadAttemptAsync(attemptId, studentId);
            if (attempt.Status != AttemptStatus.InProgress)
                throw new BadRequestException("This attempt was already submitted.");

            var exam = await LoadExamFullAsync(attempt.ExamId);
            var questionsById = exam.ExamQuestions.Select(eq => eq.Question!).ToDictionary(q => q.Id);

            int objectiveCount = 0, essayCount = 0;
            decimal autoScore = 0, totalObjectivePoints = 0;
            var answersRepo = _unitOfWork.GetRepository<AttemptAnswer, int>();

            foreach (var input in dto.Answers)
            {
                if (!questionsById.TryGetValue(input.QuestionId, out var question))
                    throw new BadRequestException($"Question {input.QuestionId} is not part of this exam.");

                decimal points = question.Points;
                if (question.Type == QuestionType.Essay)
                {
                    essayCount++;
                    if (string.IsNullOrWhiteSpace(input.EssayText))
                        throw new BadRequestException($"Essay question {input.QuestionId} needs an answer.");

                    answersRepo.AddAsync(new AttemptAnswer
                    {
                        AttemptId = attempt.Id,
                        QuestionId = question.Id,
                        EssayText = input.EssayText
                    });
                }
                else
                {
                    if (question.Type == QuestionType.MCQ || question.Type == QuestionType.TrueFalse)
                    {
                        totalObjectivePoints += points;
                        objectiveCount++;
                    }

                    if (input.ChoiceId is null)
                        throw new BadRequestException($"Question {input.QuestionId} needs a selected choice.");

                    var choice = question.Choices.FirstOrDefault(c => c.Id == input.ChoiceId)
                        ?? throw new BadRequestException($"Choice {input.ChoiceId} is not an option of question {input.QuestionId}.");

                    var answer = new AttemptAnswer
                    {
                        AttemptId = attempt.Id,
                        QuestionId = question.Id,
                        ChoiceId = choice.Id,
                        IsCorrect = choice.IsCorrect
                    };
                    if (choice.IsCorrect)
                        autoScore += points;

                    answersRepo.AddAsync(answer);
                }
            }

            
            var examHasEssays = exam.ExamQuestions.Any(eq => eq.Question!.Type == QuestionType.Essay);

            if (examHasEssays)
            {
                attempt.Status = AttemptStatus.Submitted;
                attempt.SubmittedAt = DateTime.UtcNow;
                attempt.AutoScore = autoScore;

                await _unitOfWork.SaveChangesAsync();

                var message = essayCount > 0
                    ? $"Submitted. Your instant score for the {objectiveCount} objective question(s) is {autoScore}/{totalObjectivePoints}. Essay part ({essayCount}) waits for the instructor's review."
                    : $"Submitted. Your score is {autoScore}/{totalObjectivePoints}.";

                return new SubmitResultDto
                {
                    AttemptId = attempt.Id,
                    AttemptNumber = attempt.AttemptNumber,
                    Status = attempt.Status.ToString(),
                    AutoScore = autoScore,
                    TotalObjectivePoints = totalObjectivePoints,
                    SubmittedAt = attempt.SubmittedAt!.Value,
                    Message = message
                };
            }

            
            attempt.Status = AttemptStatus.Graded;
            attempt.SubmittedAt = DateTime.UtcNow;
            attempt.AutoScore = autoScore;
            attempt.FinalScore = autoScore;
            attempt.Passed = autoScore >= exam.PassingScore;

            await _unitOfWork.SaveChangesAsync();

            var examTotalPoints = exam.ExamQuestions.Sum(eq => eq.Question!.Points);
            return new SubmitResultDto
            {
                AttemptId = attempt.Id,
                AttemptNumber = attempt.AttemptNumber,
                Status = attempt.Status.ToString(),
                AutoScore = autoScore,
                TotalObjectivePoints = examTotalPoints,
                SubmittedAt = attempt.SubmittedAt!.Value,
                Message = attempt.Passed == true
                    ? $"Graded instantly: {autoScore}/{examTotalPoints} — you passed this exam. "
                    : $"Graded instantly: {autoScore}/{examTotalPoints} — you did not reach the passing score ({exam.PassingScore}).",
                FinalScore = autoScore,
                Passed = attempt.Passed
            };
        }

        public async Task<IEnumerable<AttemptDto>> GetMyAttemptsAsync(string studentId)
        {
            var attempts = await _unitOfWork.GetRepository<Attempt, int>()
                .GetAllAsync(new AttemptsOfStudentSpecification(studentId));
            return _mapper.Map<IEnumerable<AttemptDto>>(attempts);
        }
    }
}
