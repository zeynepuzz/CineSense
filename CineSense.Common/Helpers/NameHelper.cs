namespace CineSense.Common.Helpers;

// Kullanıcı adının başkalarına nasıl gösterileceğini belirler (gizlilik).
// "Adımı tam göster" kapalıysa: "Zeynep Uz" -> "Zeynep U."
public static class NameHelper
{
    public static string Format(string displayName, bool showFullName)
    {
        if (showFullName || string.IsNullOrWhiteSpace(displayName)) return displayName;

        var parts = displayName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return displayName;   // Tek kelimeyse olduğu gibi

        string lastName = parts[^1];
        string firstNames = string.Join(" ", parts.Take(parts.Length - 1));
        return $"{firstNames} {char.ToUpper(lastName[0])}.";
    }
}
