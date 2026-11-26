using AutoMapper;
using Domain.Contracts;
using Domain.Entities.IdentityModule;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Services.Abstractions.Contracts;

namespace Services.Implementations
{
    public class ServiceManager(
        IUnitOfWork _unitOfWork,
        IMapper _mapper,
        UserManager<AppUser> _userManager,
        IConfiguration _configuration,
        IHttpContextAccessor _httpContextAccessor) : IServiceManager
    {
        private readonly Lazy<IAuthService> _authService = new(() => new AuthService(_userManager, _configuration, _unitOfWork, _httpContextAccessor));
        private readonly Lazy<ISubjectService> _subjectService = new(() => new SubjectService(_unitOfWork, _mapper));
        private readonly Lazy<IQuestionService> _questionService = new(() => new QuestionService(_unitOfWork, _mapper));
        private readonly Lazy<IExamService> _examService = new(() => new ExamService(_unitOfWork, _mapper, _configuration));
        private readonly Lazy<IAttemptService> _attemptService = new(() => new AttemptService(_unitOfWork, _mapper, _configuration));
        private readonly Lazy<IReviewService> _reviewService = new(() => new ReviewService(_unitOfWork, _mapper));

        public IAuthService AuthService => _authService.Value;
        public ISubjectService SubjectService => _subjectService.Value;
        public IQuestionService QuestionService => _questionService.Value;
        public IExamService ExamService => _examService.Value;
        public IAttemptService AttemptService => _attemptService.Value;
        public IReviewService ReviewService => _reviewService.Value;
    }
}
