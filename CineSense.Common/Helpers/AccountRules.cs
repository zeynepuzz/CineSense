using System.Text.RegularExpressions;

namespace CineSense.Common.Helpers;

// Kayıt ve şifre kuralları (FG-01, FOG-05).
// Her metot hata varsa Türkçe hata mesajını, yoksa null döndürür.
public static class AccountRules
{
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 64;

    // Sistemin kendi kullandığı adlar; üyeler alamaz
    private static readonly string[] ReservedUserNames = { "admin", "yonetici", "cinesense", "destek", "sistem" };

    // ---------- E-posta (RFC 5321 / RFC 5322) ----------
    // E-posta iki parçadır: yerel kısım @ alan adı   (örn. zeynep.uz @ gmail.com)
    //  - Yerel kısım: harf, rakam ve . _ % + - karakterleri; en fazla 64 karakter (RFC 5321 4.5.3.1.1)
    //    Nokta başta/sonda olamaz, iki nokta yan yana gelemez.
    //  - Alan adı: noktayla ayrılmış etiketler (gmail . com); her etiket en fazla 63 karakter,
    //    harf/rakam/tire, tireyle başlayıp bitemez; son etiket (com, net, tr) sadece harf ve en az 2 harf.
    //  - Toplam uzunluk en fazla 254 karakter.
    private static readonly Regex LocalPartRegex =
        new(@"^[A-Za-z0-9_%+\-]+(\.[A-Za-z0-9_%+\-]+)*$");
    private static readonly Regex DomainRegex =
        new(@"^([A-Za-z0-9]([A-Za-z0-9\-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,63}$");

    public static string? ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return "E-posta adresi boş olamaz.";
        if (email.Length > 254) return "E-posta adresi en fazla 254 karakter olabilir.";

        var parts = email.Split('@');
        if (parts.Length != 2) return "Geçerli bir e-posta adresi girin (örnek: ad.soyad@gmail.com).";

        string local = parts[0], domain = parts[1];
        if (local.Length == 0 || local.Length > 64) return "E-postada @ işaretinden önceki kısım 1–64 karakter olmalıdır.";
        if (!LocalPartRegex.IsMatch(local)) return "E-postada @ işaretinden önceki kısımda geçersiz karakter var (Türkçe karakter ve boşluk kullanılamaz).";
        if (domain.Length > 253 || !DomainRegex.IsMatch(domain)) return "E-postanın alan adı geçersiz (örnek: gmail.com, hotmail.com, ogrenci.edu.tr).";
        return ValidateEmailProvider(domain.ToLowerInvariant());
    }

    // ---------- Sahte / hatalı e-posta sağlayıcısı ----------
    // Çok kullanılan e-posta sağlayıcıları
    private static readonly string[] PopularProviders =
    {
        "gmail.com", "googlemail.com", "hotmail.com", "hotmail.com.tr", "outlook.com", "outlook.com.tr",
        "yahoo.com", "icloud.com", "yandex.com", "yandex.com.tr", "live.com", "protonmail.com"
    };

    // Tek kullanımlık (geçici) e-posta servisleri: kayıt için kabul edilmez
    private static readonly string[] DisposableProviders =
    {
        "mailinator.com", "10minutemail.com", "guerrillamail.com", "tempmail.com", "temp-mail.org",
        "yopmail.com", "trashmail.com", "sharklasers.com", "getnada.com", "dispostable.com",
        "maildrop.cc", "throwawaymail.com", "fakeinbox.com", "mohmal.com", "emailondeck.com"
    };

    // "gmeal.com", "gmial.com", "hotmial.com", "gmail.co" gibi yazım hatalarını yakalar.
    // Bu alan adlarının bazıları internette gerçekten kayıtlı olduğu için DNS kontrolü tek başına yetmez.
    public static string? ValidateEmailProvider(string domain)
    {
        if (DisposableProviders.Contains(domain))
            return "Geçici (tek kullanımlık) e-posta adresleri kabul edilmez.";
        if (PopularProviders.Contains(domain)) return null;

        // Gmail'in tek adresi gmail.com'dur: gmail.net, gmail.com.tr gibi adresler yoktur
        if (domain.StartsWith("gmail."))
            return "Bunu mu demek istediniz: gmail.com?";

        // Popüler bir sağlayıcıya 1–2 harf farkla benziyorsa büyük ihtimalle yazım hatasıdır
        foreach (var provider in PopularProviders)
        {
            if (EditDistance(domain, provider) <= 2)
                return $"Bunu mu demek istediniz: {provider}?";
        }
        return null;
    }

    // Levenshtein mesafesi: Bir kelimeyi diğerine çevirmek için kaç harf eklemek/silmek/değiştirmek gerekir.
    // Örnek: "gmai.com" -> "gmail.com" = 1 (l harfi eklenir), "gmeal.com" -> "gmail.com" = 2
    public static int EditDistance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;
        for (int i = 1; i <= a.Length; i++)
        {
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1,      // silme
                                            d[i, j - 1] + 1),     // ekleme
                                            d[i - 1, j - 1] + cost); // değiştirme
            }
        }
        return d[a.Length, b.Length];
    }

    // ---------- Her e-posta bir kez ----------
    // Aynı posta kutusuna giden farklı yazımları tek biçime indirir:
    //  - Büyük/küçük harf önemsiz:            Ayse@Gmail.com      -> ayse@gmail.com
    //  - "+" sonrası etiket aynı kutuya gider: ayse+film@gmail.com -> ayse@gmail.com
    //  - Gmail noktaları dikkate almaz:        ay.se@gmail.com     -> ayse@gmail.com
    public static string NormalizeEmail(string email)
    {
        var parts = email.Trim().ToLowerInvariant().Split('@');
        if (parts.Length != 2) return email.Trim().ToLowerInvariant();

        string local = parts[0], domain = parts[1];
        int plus = local.IndexOf('+');
        if (plus > 0) local = local.Substring(0, plus);
        if (domain == "googlemail.com") domain = "gmail.com";
        if (domain == "gmail.com") local = local.Replace(".", "");
        return $"{local}@{domain}";
    }

    // ---------- Kullanıcı adı ----------
    public static string? ValidateUserName(string userName)
    {
        if (userName.Length < 3 || userName.Length > 20) return "Kullanıcı adı 3–20 karakter olmalıdır.";
        if (!char.IsLetter(userName[0])) return "Kullanıcı adı harfle başlamalıdır.";
        if (!userName.All(c => char.IsLetterOrDigit(c) || c == '_'))
            return "Kullanıcı adında sadece harf, rakam ve _ kullanılabilir.";
        string lower = userName.ToLowerInvariant();
        if (ReservedUserNames.Contains(lower) || lower.StartsWith("silinmis_"))
            return "Bu kullanıcı adı sistem tarafından kullanılıyor, başka bir ad seç.";
        return null;
    }

    // ---------- Şifre ----------
    // En az 8 karakter; en az 1 büyük harf, 1 küçük harf, 1 rakam ve 1 özel karakter (. ! ? * - _ @ # gibi).
    // Boşluk içeremez; kullanıcı adını veya e-postanın @ öncesini içeremez (tahmin edilmesi kolay olur).
    public static string? ValidatePassword(string password, string? userName = null, string? email = null)
    {
        if (string.IsNullOrEmpty(password) || password.Length < PasswordMinLength)
            return $"Şifre en az {PasswordMinLength} karakter olmalıdır.";
        if (password.Length > PasswordMaxLength) return $"Şifre en fazla {PasswordMaxLength} karakter olabilir.";
        if (password.Any(char.IsWhiteSpace)) return "Şifre boşluk içeremez.";
        if (!password.Any(char.IsUpper)) return "Şifrede en az 1 büyük harf olmalıdır.";
        if (!password.Any(char.IsLower)) return "Şifrede en az 1 küçük harf olmalıdır.";
        if (!password.Any(char.IsDigit)) return "Şifrede en az 1 rakam olmalıdır.";
        if (password.All(char.IsLetterOrDigit)) return "Şifrede en az 1 özel karakter olmalıdır (. ! ? * - _ @ # gibi).";

        string lower = password.ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(userName) && userName.Length >= 3 && lower.Contains(userName.ToLowerInvariant()))
            return "Şifre kullanıcı adını içeremez.";
        string emailName = (email ?? "").Split('@')[0];
        if (emailName.Length >= 3 && lower.Contains(emailName.ToLowerInvariant()))
            return "Şifre e-posta adresini içeremez.";
        return null;
    }
}
