using AutoMapper;
using Domain.Contracts;
using Domain.Entities.SubjectModule;
using Services.Abstractions.Contracts;
using Shared.Dtos;

namespace Services.Implementations
{
    internal class SubjectService(IUnitOfWork _unitOfWork, IMapper _mapper) : ISubjectService
    {
        public async Task<IEnumerable<SubjectDto>> GetAllSubjectsAsync()
        {
            var subjects = await _unitOfWork.GetRepository<Subject, int>().GetAllAsync(AsNoTracking: true);
            return _mapper.Map<IEnumerable<SubjectDto>>(subjects);
        }
    }
}
