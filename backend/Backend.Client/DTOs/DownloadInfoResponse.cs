namespace Backend.Client.DTOs;

public sealed record DownloadInfoResponse(bool Exists, string? FileName);
