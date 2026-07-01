using Backend.Client.Models;
using MudBlazor;

namespace Backend.Client;

public static class Utils
{
    public static string GetLanguage(Language language)
    {
        return language switch
        {
            Language.Auto => "Auto",
            Language.Hu => "Hungarian",
            Language.En => "English",
            Language.De => "German",
            Language.Ru => "Russian",
            Language.Ja => "Japanese",
            _ => language.ToString()
        };
    }

    public static Color GetStatusColor(TranscriptStatus status) => status switch
    {
        TranscriptStatus.Pending => Color.Default,
        TranscriptStatus.Processing => Color.Warning,
        TranscriptStatus.Completed => Color.Success,
        TranscriptStatus.Failed => Color.Error,
        _ => Color.Default
    };

    public static string GetStatusIcon(TranscriptStatus status) => status switch
    {
        TranscriptStatus.Pending => Icons.Material.Filled.HourglassEmpty,
        TranscriptStatus.Processing => Icons.Material.Filled.Autorenew,
        TranscriptStatus.Completed => Icons.Material.Filled.CheckCircle,
        TranscriptStatus.Failed => Icons.Material.Filled.ErrorOutline,
        _ => string.Empty
    };
}
