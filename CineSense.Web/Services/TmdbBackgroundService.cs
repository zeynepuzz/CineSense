using CineSense.Business.Services;

namespace CineSense.Web.Services;

// Arka plan servisi: Açılışta ve sonra günde bir kez TMDB'den popüler içerikleri ve posterleri günceller (FG-06)
public class TmdbBackgroundService : BackgroundService
{
    private readonly IServiceProvider _services;

    public TmdbBackgroundService(IServiceProvider services) => _services = services;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Uygulama açıldıktan 5 saniye sonra ilk senkronizasyon yapılır: eksik posterler
        // kimsenin bir şeye basmasına gerek kalmadan otomatik gelir. Sonra günde bir kez tekrarlanır.
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            using (var scope = _services.CreateScope())
            {
                var sync = scope.ServiceProvider.GetRequiredService<ITmdbSyncService>();
                if (sync.IsConfigured) await sync.SyncAsync();
            }
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}
