using CineSense.Business.Services;
using CineSense.Common.Dtos;
using CineSense.Common.Helpers;

namespace CineSense.Tests;

// Kayıt kuralları: e-posta biçimi, şifre zorunlulukları, benzersizlik (FG-01, FOG-05)
public class AccountRuleTests
{
    [Theory]
    [InlineData("zeynep.uz@gmail.com")]
    [InlineData("ad_soyad+film@hotmail.com")]
    [InlineData("ogrenci@ogr.uni.edu.tr")]
    public void ValidEmails_AreAccepted(string email) => Assert.Null(AccountRules.ValidateEmail(email));

    [Theory]
    [InlineData("05551234567")]            // Telefon numarası
    [InlineData("zeynep")]                 // @ yok
    [InlineData("zeynep@gmail")]           // Uzantı (.com) yok
    [InlineData("zeynep@@gmail.com")]      // İki @
    [InlineData("zey..nep@gmail.com")]     // Yan yana iki nokta
    [InlineData(".zeynep@gmail.com")]      // Noktayla başlıyor
    [InlineData("zeynep uz@gmail.com")]    // Boşluk
    [InlineData("şeyma@gmail.com")]        // Türkçe karakter
    [InlineData("zeynep@-gmail.com")]      // Alan adı tireyle başlıyor
    [InlineData("zeynep@gmail.c")]         // Uzantı tek harf
    public void InvalidEmails_AreRejected(string email) => Assert.NotNull(AccountRules.ValidateEmail(email));

    [Theory]
    [InlineData("Kisa.1")]                 // 8 karakterden kısa
    [InlineData("sifre.123")]              // Büyük harf yok
    [InlineData("SIFRE.123")]              // Küçük harf yok
    [InlineData("Sifre.abc")]              // Rakam yok
    [InlineData("Sifre1234")]              // Özel karakter yok
    [InlineData("Sifre .123")]             // Boşluk var
    public void WeakPasswords_AreRejected(string password) => Assert.NotNull(AccountRules.ValidatePassword(password));

    [Fact]
    public void StrongPassword_IsAccepted() => Assert.Null(AccountRules.ValidatePassword("Film.Sever26"));

    [Fact]
    public void Password_ContainingUserName_IsRejected() =>
        Assert.NotNull(AccountRules.ValidatePassword("Zeynep.2026", "zeynep", "zeynep@gmail.com"));

    [Fact]
    public void Register_EmailDomainNotFound_Fails()
    {
        var h = new TestHelper();
        var result = h.Get<IUserService>().Register(
            new RegisterDto { UserName = "ayse", Email = "ayse@olmayan-alan-adi.com", Password = "Sifre.123" }, out _);
        Assert.False(result.Success);
        Assert.Equal("Email", result.Field);
    }

    [Fact]
    public void Register_SameEmailDifferentCase_Fails()
    {
        var h = new TestHelper();
        h.CreateUser("ayse");   // ayse@test.com
        var result = h.Get<IUserService>().Register(
            new RegisterDto { UserName = "baska", Email = "AYSE@Test.com", Password = "Sifre.123" }, out _);
        Assert.False(result.Success);
        Assert.Equal("Email", result.Field);
    }

    [Fact]
    public void Register_SameUserNameDifferentCase_Fails()
    {
        var h = new TestHelper();
        h.CreateUser("ayse");
        var result = h.Get<IUserService>().Register(
            new RegisterDto { UserName = "AYSE", Email = "baska@test.com", Password = "Sifre.123" }, out _);
        Assert.False(result.Success);
        Assert.Equal("UserName", result.Field);
    }

    [Fact]
    public void Register_ReservedUserName_Fails()
    {
        var h = new TestHelper();
        var result = h.Get<IUserService>().Register(
            new RegisterDto { UserName = "admin", Email = "admin@test.com", Password = "Sifre.123" }, out _);
        Assert.False(result.Success);
    }

    [Fact]
    public void ChangePassword_SameAsOld_Fails()
    {
        var h = new TestHelper();
        int userId = h.CreateUser("ayse", "Sifre.123");
        var users = h.Get<IUserService>();
        Assert.False(users.ChangePassword(userId, "Sifre.123", "Sifre.123").Success);
        Assert.True(users.ChangePassword(userId, "Sifre.123", "Yeni.Sifre9").Success);
    }

    [Fact]
    public void Login_WithUserNameOrEmail_BothWork()
    {
        var h = new TestHelper();
        h.CreateUser("ayse", "Sifre.123");   // e-posta: ayse@test.com
        var users = h.Get<IUserService>();
        Assert.NotNull(users.Login("ayse", "Sifre.123", out _));            // Kullanıcı adıyla
        Assert.NotNull(users.Login("AYSE@test.com", "Sifre.123", out _));   // E-postayla (harf farkı önemsiz)
        Assert.Null(users.Login("ayse", "Yanlis.123", out _));              // Yanlış şifre
    }

    [Theory]
    [InlineData("zeynep@gmeal.com")]       // gmail yazım hatası
    [InlineData("zeynep@gmial.com")]
    [InlineData("zeynep@gmail.co")]        // .com eksik
    [InlineData("zeynep@gmail.net")]       // gmail'in .net adresi yok
    [InlineData("zeynep@hotmial.com")]
    [InlineData("zeynep@outlok.com")]
    [InlineData("zeynep@mailinator.com")]  // Geçici e-posta servisi
    public void TypoOrDisposableEmails_AreRejected(string email) => Assert.NotNull(AccountRules.ValidateEmail(email));

    [Fact]
    public void EditDistance_CountsLetterChanges()
    {
        Assert.Equal(0, AccountRules.EditDistance("gmail.com", "gmail.com"));
        Assert.Equal(1, AccountRules.EditDistance("gmai.com", "gmail.com"));    // 1 harf eksik
        Assert.Equal(2, AccountRules.EditDistance("gmeal.com", "gmail.com"));   // e->a, a->i
        Assert.Equal(2, AccountRules.EditDistance("gmial.com", "gmail.com"));
    }

    [Theory]
    [InlineData("Ayse@Gmail.com", "ayse@gmail.com")]
    [InlineData("ay.se@gmail.com", "ayse@gmail.com")]
    [InlineData("ayse+film@gmail.com", "ayse@gmail.com")]
    [InlineData("ay.se@hotmail.com", "ay.se@hotmail.com")]   // Nokta kuralı sadece Gmail'de
    public void NormalizeEmail_SameInbox_SameResult(string email, string expected) =>
        Assert.Equal(expected, AccountRules.NormalizeEmail(email));

    [Fact]
    public void Register_SameGmailWithDotsOrPlus_Fails()
    {
        var h = new TestHelper();
        var users = h.Get<IUserService>();
        Assert.True(users.Register(new RegisterDto { UserName = "ayse", Email = "ayseyilmaz@gmail.com", Password = "Sifre.123" }, out _).Success);

        // Aynı Gmail kutusu, farklı yazım: kabul edilmez
        var result = users.Register(new RegisterDto { UserName = "ayse2", Email = "ayse.yilmaz+film@gmail.com", Password = "Sifre.123" }, out _);
        Assert.False(result.Success);
        Assert.Equal("Email", result.Field);
    }
}
