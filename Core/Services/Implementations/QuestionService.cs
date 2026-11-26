using AutoMapper;
using Domain.Contracts;
using Domain.Entities.IdentityModule;
using Domain.Entities.QuestionModule;
using Domain.Entities.SubjectModule;
using Domain.Exceptions;
using Services.Abstractions.Contracts;
using Services.Specifications;
using Shared.Dtos;
using System.Linq.Expressions;

namespace Services.Implementations
{
    internal class QuestionService(IUnitOfWork _unitOfWork, IMapper _mapper) : IQuestionService
    {
        private async Task<List<int>> GetInstructorSubjectsIdsAsync(string instructorId)
        {
            var relations = await _unitOfWork.GetRepository<InstructorSubject, int>()
                .GetAllAsync(new InstructorSubjectsSpecification(instructorId));
            return relations.Select(r => r.SubjectId).ToList();
        }

        public async Task<IEnumerable<QuestionDto>> GetBankForInstructorAsync(string instructorId)
        {
            var subjectIds = await GetInstructorSubjectsIdsAsync(instructorId);
            if (subjectIds.Count == 0)
                return [];
            Expression<Func<Question, bool>> criteria =
                q => subjectIds.Contains(q.SubjectId) && q.IsBank && q.Type != QuestionType.Essay;
            var questions = await _unitOfWork.GetRepository<Question, int>()
                .GetAllAsync(new QuestionWithChoicesSpecification(criteria));
            return _mapper.Map<IEnumerable<QuestionDto>>(questions);
        }

        public async Task<QuestionDto> AddQuestionToBankAsync(string instructorId, CreateQuestionDto dto)
        {
            var subjectIds = await GetInstructorSubjectsIdsAsync(instructorId);
            var subject = await _unitOfWork.GetRepository<Subject, int>().GetByIdAsync(dto.SubjectId)
                ?? throw new NotFoundException($"Subject with id {dto.SubjectId} not found.");
            if (!subjectIds.Contains(dto.SubjectId))
                throw new BadRequestException($"You are not an instructor in subject '{subject.Name}', so you can't add questions for it.");

            if (!Enum.TryParse<QuestionType>(dto.Type, ignoreCase: true, out var type))
                throw new BadRequestException("Invalid question type. Allowed values: MCQ, TrueFalse.");

            if (type == QuestionType.Essay)
                throw new BadRequestException("Essay questions are not kept in the bank: the instructor writes them himself inside the exam (send them in the exam payload).");

            var question = new Question
            {
                Text = dto.Text,
                Type = type,
                Points = dto.Points,
                SubjectId = dto.SubjectId
            };

            if (type == QuestionType.MCQ)
            {
                if (dto.Choices.Count < 2)
                    throw new BadRequestException("An MCQ question needs at least two choices.");
                if (dto.Choices.Count(c => c.IsCorrect) != 1)
                    throw new BadRequestException("An MCQ question needs exactly one correct choice.");

                question.Choices = dto.Choices.Select(c => new Choice { Text = c.Text, IsCorrect = c.IsCorrect }).ToList();
            }
            else if (type == QuestionType.TrueFalse)
            {
                
                var marked = dto.Choices.FirstOrDefault(c => c.IsCorrect);
                if (marked is null || (marked.Text != "True" && marked.Text != "False"))
                    throw new BadRequestException("For a TrueFalse question send choices 'True' and 'False' and mark the correct one.");
                question.Choices =
                [
                    new Choice { Text = "True", IsCorrect = marked.Text == "True" },
                    new Choice { Text = "False", IsCorrect = marked.Text == "False" }
                ];
            }
            

            await _unitOfWork.GetRepository<Question, int>().AddAsync(question);
            await _unitOfWork.SaveChangesAsync();

            return _mapper.Map<QuestionDto>(question);
        }

        public async Task<QuestionDto> UpdateQuestionAsync(int questionId, string instructorId, CreateQuestionDto dto)
        {
            var repository = _unitOfWork.GetRepository<Question, int>();
            var question = await repository.GetByIdAsync(new QuestionWithChoicesSpecification(q => q.Id == questionId))
                ?? throw new NotFoundException($"Question with id {questionId} not found.");
            var subjects = await GetInstructorSubjectsIdsAsync(instructorId);
            if (!subjects.Contains(question.SubjectId))
                throw new BadRequestException("You can only edit questions in your subjects.");
            if (string.IsNullOrWhiteSpace(dto.Text) || dto.Points <= 0 || dto.SubjectId != question.SubjectId)
                throw new BadRequestException("Question text, positive points, and its existing subject are required.");
            if (!Enum.TryParse<QuestionType>(dto.Type, true, out var type) || type == QuestionType.Essay)
                throw new BadRequestException("Only MCQ and TrueFalse questions can be stored in the bank.");
            if (type == QuestionType.MCQ && (dto.Choices.Count < 2 || dto.Choices.Count(c => c.IsCorrect) != 1))
                throw new BadRequestException("An MCQ needs at least two choices and exactly one correct choice.");
            if (type == QuestionType.TrueFalse && (dto.Choices.Count(c => c.IsCorrect) != 1 || dto.Choices.Select(c => c.Text).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 2 || dto.Choices.Any(c => c.Text is not ("True" or "False"))))
                throw new BadRequestException("A TrueFalse question needs True and False choices, with exactly one correct.");

            question.Text = dto.Text.Trim();
            question.Points = dto.Points;
            question.Type = type;
            question.Choices = type == QuestionType.TrueFalse
                ? [new Choice { Text = "True", IsCorrect = string.Equals(dto.Choices.Single(c => c.IsCorrect).Text, "True", StringComparison.OrdinalIgnoreCase) }, new Choice { Text = "False", IsCorrect = string.Equals(dto.Choices.Single(c => c.IsCorrect).Text, "False", StringComparison.OrdinalIgnoreCase) }]
                : dto.Choices.Select(c => new Choice { Text = c.Text.Trim(), IsCorrect = c.IsCorrect }).ToList();
            repository.Update(question);
            await _unitOfWork.SaveChangesAsync();
            return _mapper.Map<QuestionDto>(question);
        }
        public async Task DeleteQuestionAsync(int questionId, string instructorId)
        {
            var repository = _unitOfWork.GetRepository<Question, int>();
            var question = await repository.GetByIdAsync(questionId)
                ?? throw new NotFoundException($"Question with id {questionId} not found.");
            var subjects = await GetInstructorSubjectsIdsAsync(instructorId);
            if (!subjects.Contains(question.SubjectId))
                throw new BadRequestException("You can only delete questions in your subjects.");
            repository.Delete(question);
            await _unitOfWork.SaveChangesAsync();
        }
    }
}
