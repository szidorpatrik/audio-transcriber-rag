using Backend.Client.Models;
using Backend.DTOs;
using FluentValidation;

namespace Backend.Validators;

public sealed class BulletPointUpdateRequestValidator : AbstractValidator<BulletPointUpdateRequest>
{
    public BulletPointUpdateRequestValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(BulletPoint.MaxTitleLength)
            .WithMessage($"Title cannot exceed {BulletPoint.MaxTitleLength} characters.");

        RuleFor(x => x.Content)
            .MaximumLength(BulletPoint.MaxContentLength)
            .WithMessage($"Content cannot exceed {BulletPoint.MaxContentLength} characters.");
    }
}