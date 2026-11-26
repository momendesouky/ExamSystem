using AutoMapper;
using Domain.Contracts;
using Domain.Entities.SubjectModule;
using Domain.Exceptions;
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

        public async Task<SubjectDto> CreateSubjectAsync(SubjectDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                throw new BadRequestException("Subject name is required.");
            var subject = new Subject { Name = dto.Name.Trim() };
            await _unitOfWork.GetRepository<Subject, int>().AddAsync(subject);
            await _unitOfWork.SaveChangesAsync();
            return _mapper.Map<SubjectDto>(subject);
        }

        public async Task<SubjectDto> UpdateSubjectAsync(int subjectId, SubjectDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                throw new BadRequestException("Subject name is required.");
            var repository = _unitOfWork.GetRepository<Subject, int>();
            var subject = await repository.GetByIdAsync(subjectId)
                ?? throw new NotFoundException($"Subject with id {subjectId} not found.");
            subject.Name = dto.Name.Trim();
            repository.Update(subject);
            await _unitOfWork.SaveChangesAsync();
            return _mapper.Map<SubjectDto>(subject);
        }

        public async Task DeleteSubjectAsync(int subjectId)
        {
            var repository = _unitOfWork.GetRepository<Subject, int>();
            var subject = await repository.GetByIdAsync(subjectId)
                ?? throw new NotFoundException($"Subject with id {subjectId} not found.");
            repository.Delete(subject);
            await _unitOfWork.SaveChangesAsync();
        }
    }
}
