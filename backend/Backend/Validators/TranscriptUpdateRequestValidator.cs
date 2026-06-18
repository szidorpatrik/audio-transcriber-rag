using Backend.Client.Models;
using Backend.DTOs;
using FluentValidation;

namespace Backend.Validators;

public sealed class TranscriptUpdateRequestValidator : AbstractValidator<TranscriptUpdateRequest>
{
    public TranscriptUpdateRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(Transcript.MaxTitleLength)
            .WithMessage($"Title cannot exceed {Transcript.MaxTitleLength} characters.");

        RuleFor(x => x.Language)
            .IsInEnum().WithMessage("The selected language is not supported.");

        RuleFor(x => x.Description)
            .MaximumLength(Transcript.MaxDescriptionLength)
            .WithMessage($"Description cannot exceed {Transcript.MaxDescriptionLength} characters.");

        RuleFor(x => x.Content)
            .MaximumLength(Transcript.MaxContentLength)
            .WithMessage("Content exceeds allowable system limits.");

        RuleFor(x => x.ContentRaw)
            .MaximumLength(Transcript.MaxContentLength)
            .WithMessage("Raw content exceeds allowable system limits.");

        RuleFor(x => x.Summary)
            .MaximumLength(Transcript.MaxSummaryLength)
            .WithMessage($"Summary cannot exceed {Transcript.MaxSummaryLength} characters.");
    }
}
