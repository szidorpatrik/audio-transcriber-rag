using Backend.DTOs;
using Backend.Models;
using FluentValidation;
using Microsoft.AspNetCore.StaticFiles;

namespace Backend.Validators;

public sealed class TranscriptCreateRequestValidator : AbstractValidator<TranscriptCreateRequest>
{
    private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new();

    public TranscriptCreateRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(Transcript.MaxTitleLength)
            .WithMessage($"Title cannot exceed {Transcript.MaxTitleLength} characters.");

        RuleFor(x => x.Language)
            .IsInEnum()
            .WithMessage("The selected language is not supported.");
        
        RuleFor(x => x.File)
            .NotNull().WithMessage("File is required.")
            .Must(file => file is null || file.Length > 0).WithMessage("File cannot be empty.")
            .Must(file => file is null || IsAudioOrVideo(file)).WithMessage("Must be an audio or video file.");
    }
    
    private static bool IsAudioOrVideo(IFormFile file)
    {
        if (file.ContentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) ||
            file.ContentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (ContentTypeProvider.TryGetContentType(file.FileName, out var mappedMimeType))
        {
            return mappedMimeType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) ||
                   mappedMimeType.StartsWith("video/", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }
}