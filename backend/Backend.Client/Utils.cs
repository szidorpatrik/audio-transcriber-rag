using Backend.Client.Models;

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
}
