using EventManagement.Application.DTOs.Bookings;
using EventManagement.Application.DTOs.Events;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Domain.Constants;
using FluentValidation;

namespace EventManagement.Application.Validators.Events;

public sealed class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequestDto>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Slug)
            .NotEmpty()
            .MaximumLength(80)
            .Matches("^[a-z0-9-]+$").WithMessage("Slug must contain only lowercase letters, numbers, and hyphens.");
        RuleFor(x => x.Description).MaximumLength(400);
    }
}

public sealed class CreateEventRequestValidator : AbstractValidator<CreateEventRequestDto>
{
    public CreateEventRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Capacity).GreaterThan(0).LessThanOrEqualTo(50000);
        RuleFor(x => x.CategoryId).GreaterThan(0);
        RuleFor(x => x.StartDateUtc)
            .GreaterThan(DateTime.UtcNow.AddMinutes(-5))
            .WithMessage("Event start date must be in the future.");
        RuleFor(x => x.EndDateUtc)
            .GreaterThan(x => x.StartDateUtc)
            .WithMessage("Event end date must be after start date.");
    }
}

public sealed class UpdateEventRequestValidator : AbstractValidator<UpdateEventRequestDto>
{
    public UpdateEventRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Location).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Capacity).GreaterThan(0).LessThanOrEqualTo(50000);
        RuleFor(x => x.CategoryId).GreaterThan(0);
        RuleFor(x => x.EndDateUtc)
            .GreaterThan(x => x.StartDateUtc)
            .WithMessage("Event end date must be after start date.");
    }
}

public sealed class CreateBookingRequestValidator : AbstractValidator<CreateBookingRequestDto>
{
    public CreateBookingRequestValidator()
    {
        RuleFor(x => x.EventId).GreaterThan(0);
    }
}

public sealed class CancelBookingRequestValidator : AbstractValidator<CancelBookingRequestDto>
{
    public CancelBookingRequestValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class UpdateUserRoleRequestValidator : AbstractValidator<UpdateUserRoleRequestDto>
{
    public UpdateUserRoleRequestValidator()
    {
        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(role => AppRoles.All.Contains(role))
            .WithMessage($"Role must be one of: {string.Join(", ", AppRoles.All)}.");
    }
}
