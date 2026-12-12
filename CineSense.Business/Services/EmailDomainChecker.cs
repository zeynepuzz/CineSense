using System.Net;
using System.Net.Sockets;

namespace CineSense.Business.Services;

// E-postanın alan adı (gmail.com gibi) internette gerçekten var mı? (FG-01)
// SOLID - Dependency Inversion: UserService bu interface'i bilir; testlerde internete
// çıkmayan sahte bir sınıf verilir, uygulamada DNS'e soran gerçek sınıf.
public interface IEmailDomainChecker
{
    bool DomainExists(string domain);
}

// RFC 5321 5.1: E-posta gönderen sunucu önce alan adının MX kaydına, yoksa A/AAAA kaydına bakar.
// Burada .NET'in hazır DNS sorgusunu (A/AAAA kaydı) kullanıyoruz: alan adı DNS'te hiç yoksa
// o adrese e-posta gidemez. (Kesin doğrulama ancak adrese onay e-postası gönderilerek yapılabilir.)
public class DnsEmailDomainChecker : IEmailDomainChecker
{
    public bool DomainExists(string domain)
    {
        try
        {
            var lookup = Dns.GetHostAddressesAsync(domain);
            if (!lookup.Wait(TimeSpan.FromSeconds(3))) return true;   // DNS geç cevap verdi: kullanıcıyı engelleme
            return lookup.Result.Length > 0;
        }
        catch (AggregateException ex) when (ex.InnerException is SocketException socketEx)
        {
            // Alan adı bulunamadı -> geçersiz. İnternet yoksa vb. -> kullanıcıyı engelleme
            return socketEx.SocketErrorCode != SocketError.HostNotFound
                && socketEx.SocketErrorCode != SocketError.NoData;
        }
        catch
        {
            return true;
        }
    }
}
