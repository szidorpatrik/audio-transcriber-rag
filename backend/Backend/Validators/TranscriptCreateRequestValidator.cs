using Backend.Client.Models;
using Backend.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.StaticFiles;

namespace Backend.Validators;

public sealed class TranscriptCreateRequestValidator : AbstractValidator<TranscriptCreateRequest>
{
    private static readonly FileExtensionContentTypeProvider ContentTypeProvider = InitializeContentTypeProvider();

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

    private static FileExtensionContentTypeProvider InitializeContentTypeProvider()
    {
        var provider = new FileExtensionContentTypeProvider
        {
            Mappings =
            {
                // --- Video Containers ---
                [".mp4"] = "video/mp4",
                [".mkv"] = "video/x-matroska",
                [".webm"] = "video/webm",
                [".mov"] = "video/quicktime",
                [".avi"] = "video/x-msvideo",
                [".wmv"] = "video/x-ms-wmv",
                [".m4v"] = "video/x-m4v",
                [".flv"] = "video/x-flv",
                [".3gp"] = "video/3gpp",
                // --- Audio Containers ---
                [".opus"] = "audio/opus",
                [".mp3"] = "audio/mpeg",
                [".wav"] = "audio/wav",
                [".m4a"] = "audio/mp4",
                [".flac"] = "audio/flac",
                [".ogg"] = "audio/ogg",
                [".aac"] = "audio/aac",
                [".wma"] = "audio/x-ms-wma",
                [".amr"] = "audio/amr"
            }
        };

        return provider;
    }
}
