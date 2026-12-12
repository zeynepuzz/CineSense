using Microsoft.AspNetCore.Identity;

namespace CineSense.Common.Security;

// Şifre hash'leme yardımcısı - FOG-05
// ASP.NET Core Identity'nin PasswordHasher sınıfını kullanır: şifre tuzlanır (salt) ve
// PBKDF2 algoritmasıyla binlerce kez hash'lenir. Veritabanına sadece bu hash yazılır.
public static class PasswordHelper
{
    private static readonly PasswordHasher<object> Hasher = new();
    private static readonly object Dummy = new();

    public static string Hash(string password) => Hasher.HashPassword(Dummy, password);

    public static bool Verify(string hash, string password) =>
        Hasher.VerifyHashedPassword(Dummy, hash, password) != PasswordVerificationResult.Failed;
}
