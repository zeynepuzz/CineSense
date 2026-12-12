using System.Security.Claims;
using CineSense.Common.Dtos;

namespace CineSense.Common.Security;

// Kimlik doğrulama ve yetkilendirme yardımcıları
public static class AuthHelper
{
    // Giriş yapan kullanıcı için cookie'ye yazılacak kimlik bilgilerini (claim) oluşturur
    public static ClaimsPrincipal CreatePrincipal(LoggedInUserDto user, string authenticationScheme)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim("DisplayName", user.DisplayName),
            // Rol bilgisi: [Authorize(Roles = "Admin")] bu claim'e bakar (FOG-10)
            new Claim(ClaimTypes.Role, user.Role == UserRole.Admin ? Constants.AdminRole : "Uye")
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationScheme));
    }

    // Giriş yapmış kullanıcının id'sini döndürür (giriş yoksa null)
    public static int? GetUserId(ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out int id) ? id : null;
    }
}
