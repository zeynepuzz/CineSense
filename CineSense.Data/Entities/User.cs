using CineSense.Common;

namespace CineSense.Data.Entities;

public class User : BaseEntity
{
    public string UserName { get; set; } = "";
    public string Email { get; set; } = "";
    // Benzersizlik kontrolü için sadeleştirilmiş e-posta: Gmail'de "ayse.yilmaz+film@gmail.com"
    // ile "ayseyilmaz@gmail.com" aynı kutuya gider; ikisi de "ayseyilmaz@gmail.com" olarak saklanır.
    public string NormalizedEmail { get; set; } = "";
    public string PasswordHash { get; set; } = "";     // Şifre asla düz metin saklanmaz (FOG-05)
    public string DisplayName { get; set; } = "";
    public string? AvatarUrl { get; set; }
    public string? Bio { get; set; }
    public string? FavoriteGenres { get; set; }        // Virgülle ayrılmış tür id'leri, örn: "28,18"
    public bool ShowFullName { get; set; }             // false ise başkalarına "Zeynep U." şeklinde görünür
    public UserRole Role { get; set; } = UserRole.Uye;
    public bool IsSuspended { get; set; }

    // İlişkiler (1-N)
    public List<Rating> Ratings { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public List<UserList> Lists { get; set; } = new();
    public List<Follow> Followers { get; set; } = new();   // Beni takip edenler
    public List<Follow> Following { get; set; } = new();   // Benim takip ettiklerim
}
