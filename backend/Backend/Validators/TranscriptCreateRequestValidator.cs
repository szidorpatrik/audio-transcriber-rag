using Backend.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.StaticFiles;

namespace Backend.Validators;

public sealed class TranscriptCreateRequestValidator : AbstractValidator<TranscriptCreateRequest>
{
    private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new();

    public TranscriptCreateRequestValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(200).WithMessage("Title cannot exceed 200 characters.");

        RuleFor(x => x.Language)
            .IsInEnum().WithMessage("The selected language is not supported.");
        
        RuleFor(x => x.File)
            .NotNull().WithMessage("File is required.")
            .Must(file => file is null || file.Length > 0).WithMessage("File cannot be empty.")
            .Must(file => file is null || IsAudioOrVideo(file)).WithMessage("Must be an audio or video file.");
    }
    
    private static bool IsAudioOrVideo(IFormFile file)
    {
        // 1. Check the client-submitted content type header (e.g., "audio/mpeg", "video/mp4")
        if (file.ContentType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) ||
            file.ContentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // 2. Fallback: generic type header like "application/octet-stream"
        if (ContentTypeProvider.TryGetContentType(file.FileName, out var mappedMimeType))
        {
            return mappedMimeType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) ||
                   mappedMimeType.StartsWith("video/", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }
}