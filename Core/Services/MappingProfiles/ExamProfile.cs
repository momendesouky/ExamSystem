using AutoMapper;
using Domain.Entities.AttemptModule;
using Domain.Entities.ExamModule;
using Domain.Entities.IdentityModule;
using Domain.Entities.QuestionModule;
using Domain.Entities.SubjectModule;
using Shared.Dtos;

namespace Services.MappingProfiles
{
    internal class ExamProfile : Profile
    {
        public ExamProfile()
        {
            
            CreateMap<Subject, SubjectDto>();

            
            CreateMap<Choice, ChoiceDto>();
            CreateMap<Question, QuestionDto>()
                .ForMember(d => d.Type, opt => opt.MapFrom(s => s.Type.ToString()))
                .ForMember(d => d.SubjectName, opt => opt.MapFrom(s => s.Subject!.Name));

            
            CreateMap<Exam, ExamDto>()
                .ForMember(d => d.SubjectName, opt => opt.MapFrom(s => s.Subject!.Name))
                .ForMember(d => d.QuestionsCount, opt => opt.MapFrom(s => s.ExamQuestions.Count));

            
            CreateMap<Attempt, AttemptDto>()
                .ForMember(d => d.ExamTitle, opt => opt.MapFrom(s => s.Exam!.Title))
                .ForMember(d => d.Status, opt => opt.MapFrom(s => s.Status.ToString()));

            
            CreateMap<Attempt, ReviewAttemptDto>()
                .ForMember(d => d.AttemptId, opt => opt.MapFrom(s => s.Id))
                .ForMember(d => d.ExamTitle, opt => opt.MapFrom(s => s.Exam!.Title))
                .ForMember(d => d.Status, opt => opt.MapFrom(s => s.Status.ToString()))
                .ForMember(d => d.Answers, opt => opt.Ignore());
        }
    }
}
