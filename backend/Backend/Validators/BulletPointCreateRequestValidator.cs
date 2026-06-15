using Backend.DTOs;
using Backend.Models;
using FluentValidation;
using Microsoft.AspNetCore.StaticFiles;

namespace Backend.Validators;

public sealed class BulletPointCreateRequestValidator : AbstractValidator<BulletPointCreateRequest>
{
    private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new();

    public BulletPointCreateRequestValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(BulletPoint.MaxTitleLength)
            .WithMessage($"Title cannot exceed {BulletPoint.MaxTitleLength} characters.");

        RuleFor(x => x.Content)
            .MaximumLength(BulletPoint.MaxContentLength)
            .WithMessage($"Content cannot exceed {BulletPoint.MaxContentLength} characters.");
    }
}