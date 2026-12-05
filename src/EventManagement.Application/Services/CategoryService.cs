using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.DTOs.Events;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;

namespace EventManagement.Application.Services;

public sealed class CategoryService(IUnitOfWork unitOfWork) : ICategoryService
{
    public async Task<IReadOnlyList<EventCategoryDto>> GetAllAsync(
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var categories = await unitOfWork.Categories.FindAsync(
            c => includeInactive || c.IsActive,
            cancellationToken);

        return categories
            .OrderBy(c => c.Name)
            .Select(c => new EventCategoryDto(c.Id, c.Name, c.Slug, c.Description, c.IsActive))
            .ToList();
    }

    public async Task<EventCategoryDto> CreateAsync(
        CreateCategoryRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await unitOfWork.Categories.ExistsAsync(c => c.Slug == slug, cancellationToken))
        {
            throw new ConflictException($"A category with slug '{slug}' already exists.");
        }

        var category = new EventCategory
        {
            Name = request.Name.Trim(),
            Slug = slug,
            Description = request.Description?.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        await unitOfWork.Categories.AddAsync(category, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new EventCategoryDto(category.Id, category.Name, category.Slug, category.Description, category.IsActive);
    }
}
