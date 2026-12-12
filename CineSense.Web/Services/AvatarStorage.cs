namespace CineSense.Web.Services;

// Profil resmi dosyalarını kaydeder (FG-03).
// SOLID - Single Responsibility: Dosya kaydetme işi controller'dan ayrı bir sınıfta.
public class AvatarStorage
{
    public const long MaxBytes = 2 * 1024 * 1024;   // 2 MB
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    // Hazır (anonim) avatarlar: wwwroot/img/avatars
    public static readonly string[] Presets =
        Enumerable.Range(1, 8).Select(i => $"/img/avatars/avatar{i}.svg").ToArray();

    private readonly IWebHostEnvironment _env;

    public AvatarStorage(IWebHostEnvironment env) => _env = env;

    // Dosyayı doğrular ve kaydeder. Başarılıysa resmin adresini, değilse hata mesajını döndürür.
    public async Task<(string? Url, string? Error)> SaveAsync(int userId, IFormFile? file)
    {
        if (file == null || file.Length == 0) return (null, "Lütfen bir resim dosyası seçin.");
        if (file.Length > MaxBytes) return (null, "Resim en fazla 2 MB olabilir.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension) || !file.ContentType.StartsWith("image/"))
            return (null, "Sadece JPG, PNG veya WEBP resim yükleyebilirsiniz.");

        // Güvenlik: Dosyanın ilk baytlarına bakarak gerçekten resim olup olmadığını kontrol et
        using (var stream = file.OpenReadStream())
        {
            var header = new byte[12];
            int read = await stream.ReadAsync(header);
            if (!IsImage(header, read)) return (null, "Dosya geçerli bir resim değil.");
        }

        // Dosya adı kullanıcıdan alınmaz; benzersiz yeni bir ad verilir
        var folder = Path.Combine(_env.WebRootPath, "uploads", "avatars");
        Directory.CreateDirectory(folder);
        var fileName = $"{userId}_{Guid.NewGuid():N}{extension}";
        using (var output = File.Create(Path.Combine(folder, fileName)))
        {
            await file.CopyToAsync(output);
        }
        return ($"/uploads/avatars/{fileName}", null);
    }

    // JPEG (FF D8 FF), PNG (89 50 4E 47), WEBP ("RIFF....WEBP") imzaları
    private static bool IsImage(byte[] h, int length)
    {
        if (length < 4) return false;
        bool jpeg = h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;
        bool png = h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47;
        bool webp = length >= 12 && h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F'
                    && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P';
        return jpeg || png || webp;
    }
}
