using AutoMapper;
using Domain.Contracts;
using Domain.Entities.AttemptModule;
using Domain.Entities.ExamModule;
using Domain.Entities.QuestionModule;
using Domain.Exceptions;
using Services.Abstractions.Contracts;
using Services.Helpers;
using Services.Specifications;
using Shared.Dtos;

namespace Services.Implementations
{
    internal class ReviewService(IUnitOfWork _unitOfWork, IMapper _mapper) : IReviewService
    {
        private async Task<Attempt> LoadAttemptOwnedAsync(int attemptId, string instructorId)
        {
            var attempt = await _unitOfWork.GetRepository<Attempt, int>().GetByIdAsync(new AttemptFullSpecification(attemptId))
                ?? throw new NotFoundException($"Attempt with id {attemptId} not found.");
            if (attempt.Exam!.InstructorId != instructorId)
                throw new BadRequestException("This attempt belongs to an exam that is not yours.");
            return attempt;
        }
        public async Task<IEnumerable<ReviewAttemptDto>> GetAttemptsToReviewAsync(int examId, string instructorId)
        {
            
            var exam = await _unitOfWork.GetRepository<Exam, int>().GetByIdAsync(examId)
                ?? throw new NotFoundException($"Exam with id {examId} not found.");

            if (exam.InstructorId != instructorId)
                throw new BadRequestException("You can only review attempts of your own exams.");

            var attempts = await _unitOfWork.GetRepository<Attempt, int>()
                .GetAllAsync(new AttemptsToReviewSpecification(examId));

            return _mapper.Map<IEnumerable<ReviewAttemptDto>>(attempts);
        }

        public async Task<ReviewAttemptDto> GetAttemptForReviewAsync(int attemptId, string instructorId)
        {
            var attempt = await LoadAttemptOwnedAsync(attemptId, instructorId);
            var orderMap = BuildOrderMap(attempt.QuestionOrder);

            var dto = new ReviewAttemptDto
            {
                AttemptId = attempt.Id,
                ExamId = attempt.ExamId,
                ExamTitle = attempt.Exam!.Title ?? string.Empty,
                StudentName = attempt.StudentName,
                AttemptNumber = attempt.AttemptNumber,
                Status = attempt.Status.ToString(),
                AutoScore = attempt.AutoScore,
                FinalScore = attempt.FinalScore,
                Passed = attempt.Passed,
                Answers = attempt.Answers
                    .Select(a => (Answer: a, Question: a.Question!))
                    .OrderBy(x => orderMap.TryGetValue(x.Question.Id, out var pos) ? pos : int.MaxValue)
                    .Select(x => new ReviewAnswerDto
                    {
                        AnswerId = x.Answer.Id,
                        QuestionId = x.Question.Id,
                        QuestionText = x.Question.Text ?? string.Empty,
                        Type = x.Question.Type.ToString(),
                        Points = x.Question.Points,
                        Choices = x.Question.Type == QuestionType.Essay
                            ? []
                            : x.Question.Choices.Select(c => new ChoiceDto
                            {
                                Id = c.Id,
                                Text = c.Text ?? string.Empty,
                                IsCorrect = c.IsCorrect
                            }).ToList(),
                        StudentChoiceText = x.Answer.Choice?.Text,
                        IsCorrect = x.Answer.IsCorrect,
                        EssayText = x.Answer.EssayText,
                        EssayScore = x.Answer.EssayScore
                    }).ToList()
            };
            return dto;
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

        public async Task GradeEssayAnswersAsync(int attemptId, string instructorId, List<GradeEssayDto> grades)
        {
            if (grades.Count == 0)
                throw new BadRequestException("Send at least one essay grade.");

            var attempt = await LoadAttemptOwnedAsync(attemptId, instructorId);
            if (attempt.Status != AttemptStatus.Submitted)
                throw new BadRequestException("Only submitted attempts can be graded.");

            var answersById = attempt.Answers.ToDictionary(a => a.Id);
            var answersRepo = _unitOfWork.GetRepository<AttemptAnswer, int>();

            foreach (var grade in grades)
            {
                if (!answersById.TryGetValue(grade.AnswerId, out var answer))
                    throw new BadRequestException($"Answer {grade.AnswerId} does not belong to attempt {attemptId}.");

                if (answer.Question!.Type != QuestionType.Essay)
                    throw new BadRequestException($"Answer {grade.AnswerId} is for an objective question and is scored automatically.");

                if (grade.Score < 0 || grade.Score > answer.Question!.Points)
                    throw new BadRequestException($"Score for answer {grade.AnswerId} must be between 0 and {answer.Question!.Points} (question points).");

                answer.EssayScore = grade.Score;
                answersRepo.Update(answer);
            }

            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<AttemptDto> FinalizeAttemptAsync(int attemptId, string instructorId)
        {
            var attempt = await LoadAttemptOwnedAsync(attemptId, instructorId);
            if (attempt.Status != AttemptStatus.Submitted)
                throw new BadRequestException("Only submitted attempts can be finalized.");

            var unansweredEssays = attempt.Answers.Count(a => a.Question!.Type == QuestionType.Essay && a.EssayScore is null);
            if (unansweredEssays > 0)
                throw new BadRequestException($"{unansweredEssays} essay answer(s) are not graded yet. Grade them before finalizing.");

            var finalScore = attempt.AutoScore + attempt.Answers.Sum(a => a.EssayScore ?? 0);
            var examTotalPoints = attempt.Exam!.ExamQuestions.Sum(eq => eq.Question!.Points);
            attempt.FinalScore = finalScore;
            attempt.Passed = ScoreHelper.IsPassing(finalScore, examTotalPoints, attempt.Exam.PassingScore);
            attempt.Status = AttemptStatus.Graded;

            _unitOfWork.GetRepository<Attempt, int>().Update(attempt);
            await _unitOfWork.SaveChangesAsync();

            return _mapper.Map<AttemptDto>(attempt);
        }
    }
}
