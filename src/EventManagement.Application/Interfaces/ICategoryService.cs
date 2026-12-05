using EventManagement.Application.DTOs.Events;

namespace EventManagement.Application.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<EventCategoryDto>> GetAllAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<EventCategoryDto> CreateAsync(CreateCategoryRequestDto request, CancellationToken cancellationToken = default);
}
