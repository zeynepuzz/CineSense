# CineSense – Film & Dizi İnceleme Platformu

C# / ASP.NET Core MVC (.NET 10) ile geliştirilmiş, katmanlı mimariye sahip film ve dizi inceleme sitesi.

## Çalıştırma

Gerekenler: .NET 10 SDK, VS Code + C# Dev Kit.

```bash
cd CineSense            # bu klasör
dotnet build            # tüm projeleri derler (ilk seferde paketleri indirir)
dotnet run --project CineSense.Web
```

Tarayıcıda **https://localhost:7080** adresini açın (IL-01: HTTPS). HTTPS sertifikası kurulu değilse `dotnet run --project CineSense.Web --launch-profile http` ile çalıştırıp **http://localhost:5080** adresini açın.

- İlk seferde geliştirme sertifikasına güvenmek için bir kez `dotnet dev-certs https --trust` çalıştırın (Mac şifrenizi sorar).
- İlk açılışta veritabanı (`CineSense.Web/cinesense.db`) otomatik oluşur ve örnek verilerle dolar.
- Veritabanını sıfırlamak için uygulamayı kapatıp `CineSense.Web/cinesense.db` dosyasını silin.

### Demo hesapları

Girişte kullanıcı adı veya e-posta yazılabilir.

| Rol | Kullanıcı adı | E-posta | Şifre |
|---|---|---|---|
| Yönetici | admin | admin@example.com | Yonetici.2026 |
| Örnek kullanıcılar (54 adet) | ayse, mehmet, zeynep_k, zeynep_34… | kullaniciadi@example.com | Ornek.Sifre1 |

Demo hesap bilgileri güvenlik nedeniyle giriş sayfasında gösterilmez. `example.com`, RFC 2606'ya göre örnek kullanım için ayrılmış bir alan adıdır.

Kişisel üye hesabı uygulamadaki **Kayıt Ol** sayfasından, gerçek bir e-posta adresiyle açılır.

### Kayıt kuralları (FG-01, FOG-05)

- **E-posta:** RFC 5321/5322'ye uygun biçim (yerel kısım ≤ 64, toplam ≤ 254 karakter, geçerli alan adı ve uzantı) + alan adının DNS'te var olup olmadığı kontrolü (`DnsEmailDomainChecker`). Telefon numarası, boşluk, Türkçe karakter kabul edilmez. Popüler sağlayıcılara benzeyen yazım hataları (gmeal.com, hotmial.com, gmail.co) Levenshtein mesafesiyle, geçici e-posta servisleri listeyle reddedilir.
- **Kullanıcı adı:** 3–20 karakter, harfle başlar, harf/rakam/_; sistem adları (admin vb.) alınamaz.
- **Şifre:** en az 8 karakter; büyük harf, küçük harf, rakam ve özel karakter zorunlu; kullanıcı adını/e-postayı içeremez; şifre değiştirirken eskisiyle aynı olamaz.
- **Benzersizlik:** Kullanıcı adı ve e-posta büyük/küçük harf farkı gözetmeden tektir. Her e-posta yalnızca bir kez kullanılabilir: aynı kutuya giden yazımlar (`ay.se@gmail.com`, `ayse+film@gmail.com`) de aynı adres sayılır (`AccountRules.NormalizeEmail`, `NormalizedEmail` sütunu ve unique index).
- Kurallar `Common/Helpers/AccountRules.cs` dosyasındadır.

### Testler

```bash
dotnet test
```

### TMDB API anahtarı (isteğe bağlı)

Uygulama anahtar olmadan örnek verilerle çalışır. Poster ve güncel veriler için:

```bash
cd CineSense.Web
dotnet user-secrets set "Tmdb:ApiKey" "BURAYA_API_ANAHTARI"
```

Uygulama açıldıktan birkaç saniye sonra posterler ve bilgiler otomatik olarak çekilir; sonra günde bir kez güncellenir. Yönetici panelindeki **TMDB'den senkronize et** butonuyla elle de çalıştırılabilir. Anahtar kodda değil, User Secrets'ta saklanır (FOG-09).

### Veritabanı SQL betiği

Tabloları oluşturan SQL kodunu dosyaya çıkarmak için:

```bash
dotnet ef dbcontext script -p CineSense.Data -s CineSense.Web -o Database/CineSense.sql
```

## Mimari

| Proje | Katman | İçerik |
|---|---|---|
| CineSense.Common | Common | DTO'lar, enum'lar, sabitler, `Logging/` (log servisi), `Security/` (şifre hash ve kimlik yardımcıları), `Helpers/` (kayıt kuralları, ad gizliliği) |
| CineSense.Data | Data | Veritabanı bağlantı bilgisi, `Entities/` (BaseEntity + 17 entity), EF Core `CineSenseContext.cs`, örnek veri |
| CineSense.DataAccess | DataAccess | `Interfaces/` (IRepository&lt;T&gt; + her entity için interface), `Repositories/`, `Tmdb/` istemcisi |
| CineSense.Business | Business | `Services/` (iş kuralları), `Algorithms/` (Matrix Factorization, Naive Bayes, Jaccard), `Seed/` |
| CineSense.Web | Presentation | MVC Controller'lar, Razor View'lar, SignalR hub'ı |
| CineSense.Tests | Test | xUnit birim testleri |

Akış: **View → Controller → Service (Business) → Repository (DataAccess) → DbContext (Data) → SQLite**

Katmanlar birbirine interface'ler üzerinden bağlanır; eşlemeler `CineSense.Web/Program.cs` dosyasında yapılır (bağımlılık enjeksiyonu).

## REST Web API

Aynı Business servisleri JSON olarak da sunulur (`Controllers/Api/TitlesApiController.cs`). Tarayıcıda denenebilir:

| İstek | Açıklama |
|---|---|
| `GET /api/titles?Query=matrix` | Arama (filtreler: GenreId, Type, YearFrom, YearTo, MinRating, MaxRating, Sort) |
| `GET /api/titles/{id}` | Tek içerik detayı (yoksa 404) |
| `GET /api/titles/{id}/similar` | Benzer içerikler |
| `GET /api/titles/trending` | Bu hafta trend |

## Ders konuları – projedeki karşılıkları

| Konu | Nerede | Kısaca |
|---|---|---|
| Class, nesne, constructor | Tüm servisler, ör. `RatingService` | Bağımlılıklar constructor'dan alınır, `private readonly` alanlarda saklanır |
| Erişim belirleyiciler | `Repository.cs` (`protected`), `MatrixFactorization` (`private`, `private set`), `RecommendationStrategy` (`protected static`) | public / private / protected kullanımı |
| Destructor | `Program.cs` ve `TmdbBackgroundService` içindeki `using (var scope ...)` | C#'ta bellek Garbage Collector ile temizlenir; kaynaklar `using` bloğu sonunda (Dispose) bırakılır, bu yüzden ~Destructor gerekmedi |
| Abstraction | `BaseEntity`, `BaseController`, `RecommendationStrategy` (abstract) | Ortak yapı tanımlanır, ayrıntı alt sınıflara bırakılır |
| Encapsulation | `MatrixFactorization`, `NaiveBayesClassifier`, `HistoryService` | İç veriler private, erişim public metotlarla |
| Inheritance | 17 entity `: BaseEntity`, repository'ler `: Repository<T>`, controller'lar `: BaseController` | Kod tekrarı olmadan ortak davranış |
| Polymorphism | `HybridStrategy` / `ColdStartStrategy` (`override Score`), `INotificationSender` uygulamaları | Aynı metot çağrısı, nesneye göre farklı davranış |
| Stack | `HistoryService` – son bakılan içerikler | LIFO: en son bakılan en üstte (ana sayfa "Son Baktıkların") |
| Queue | `TmdbSyncService.SyncAsync` | FIFO: TMDB'den gelen içerikler sırayla işlenir |
| Linked List | `HistoryService` – son aramalar | Tekrar edeni aradan sil, başa ekle, en eskiyi sondan sil |
| Veritabanı, MVC | `CineSense.Data`, `Controllers/` + `Views/` | EF Core Code First, Model-View-Controller |
| Frontend / Backend, REST Web API | `Views/` + `wwwroot/` (frontend), `Controllers/Api/` (REST) | JSON döndüren API; SOAP'taki XML zarf yerine düz HTTP + JSON |
| Single Responsibility | Her servis tek iş: `RatingService`, `ReviewService`, `ListService` ... | |
| Interface Segregation | `IReadRepository<T>` + `IWriteRepository<T>` → `IRepository<T>`; her tablo için ayrı küçük interface | |
| Open/Closed | `RecommendationStrategy` (yeni yöntem = yeni sınıf), `INotificationSender` | Mevcut kod değişmeden genişler |
| Liskov Substitution | `HybridStrategy` ↔ `ColdStartStrategy`, `SignalRNotificationSender` ↔ `NullNotificationSender` (testlerde) | Alt sınıf, üst sınıfın yerine sorunsuz kullanılır |
| Dependency Inversion | Servisler `IRatingRepository` gibi soyutlamalara bağlı; `INotificationSender`, `IEmailDomainChecker` (testlerde sahte sınıf) | Üst katman alt katmanın somut sınıfını bilmez |
| Dependency Injection | `Program.cs` (`AddScoped`, `AddSingleton`) | Nesneleri framework oluşturup constructor'a verir |

## Gereksinim – kod eşlemesi (SRS)

| Gereksinim | Nerede |
|---|---|
| FG-01, FG-02 Kayıt / giriş | `UserService.Register/Login` (giriş kullanıcı adı veya e-posta ile), `AccountController`, kurallar `Common/Helpers/AccountRules`, alan adı kontrolü `Business/Services/EmailDomainChecker` |
| FG-03 Profil güncelleme | `UserService.UpdateProfile/ChangePassword/SetAvatar`, `Web/Services/AvatarStorage` (hazır avatar veya JPG/PNG/WEBP ≤2 MB yükleme), `Views/Account/Settings` |
| Ad gizliliği | `Common/Helpers/NameHelper` — "Adımı tam göster" kapalıyken "Zeynep U." görünür |
| FG-04 Profil sayfası | `UserService.GetProfile`, `Views/Users/Profile` |
| FG-05 TMDB'den veri çekme | `TmdbClient`, `TmdbSyncService.ImportAsync` |
| FG-06 Günlük otomatik güncelleme | `Web/Services/TmdbBackgroundService` (açılıştan 5 sn sonra, sonra her 24 saatte) |
| FG-07 Bulunamayan içeriği TMDB'den çekme | `TitlesController.Search`, `TmdbSyncService.SearchAndImportAsync` |
| FG-08 Detay sayfası | `TitleService.GetDetail`, `Views/Titles/Detail` |
| FG-09, FG-10 Arama, filtre, sıralama | `TitleService.Search`, `Views/Titles/Search` |
| FG-11 Keşfet | `TitleService.GetTrending/GetTopRated/GetGenreShowcases` |
| FG-12 Puan verme / değiştirme | `RatingService.Rate` |
| FG-13 Bayesian ağırlıklı puan | `RatingService.CalculateWeightedRating` |
| FG-14 Yorum yaz / düzenle / sil | `ReviewService.Create/Update/Delete` |
| FG-15 Spoiler tespiti | `NaiveBayesClassifier`, `ClassifierService`, `ReviewService.ApplyContent` |
| FG-16 Yorum beğenme ve sıralama | `ReviewService.ToggleLike/GetForTitle` |
| FG-17 Duygu analizi | `ClassifierService.GetSentiment`, `TitleService.GetDetail` (olumlu oranı) |
| FG-18 Raporlama | `ReviewService.Report` |
| FG-19 İzlediklerim / İzleyeceklerim | `ListService.CreateSystemLists/ToggleSystemList` |
| FG-20 Özel listeler | `ListService.Create/Update/AddItem/RemoveItem` |
| FG-21 Liste beğenme / kopyalama | `ListService.ToggleLike/Copy` |
| FG-22 Takip | `SocialService.Follow/Unfollow` |
| FG-23 Aktivite akışı | `SocialService.GetFeed`, `ActivityService` |
| FG-24 Anlık bildirim | `NotificationService.Notify`, `Web/Hubs/NotificationHub`, `wwwroot/js/site.js` |
| FG-25 Bildirim kaydı, okundu bilgisi | `Notification` entity, `NotificationService.MarkAllRead` |
| FG-26 Kişisel öneri (hibrit) | `MatrixFactorization`, `RecommendationService.GetRecommendations` |
| FG-27 Buna benzerler | `Similarity.Jaccard`, `RecommendationService.GetSimilar` |
| FG-28 Başlangıç ekranı | `AccountController.Onboarding` (kayıttan sonra ve 5'ten az puanı olan üye girişte yönlendirilir), soğuk başlangıç `RecommendationService` |
| FG-29 İstatistikler | `StatsService` — yalnızca **İzlediklerim** listesinden hesaplanır; puan verilen içerik otomatik olarak bu listeye eklenir (`ListService.EnsureInWatched`) |
| FG-30 Yönetici paneli | `AdminService`, `AdminController` |
| FOG-02 Önbellek | `TitleService` (IMemoryCache, 10 dk): ana sayfa listeleri + içerik detayı; puan/yorum değişince detay önbelleği temizlenir |
| FOG-05 Şifre hash | `Common/Security/PasswordHelper` (ASP.NET Core Identity `PasswordHasher`) |
| FOG-06 CSRF | `Program.cs` (`AutoValidateAntiforgeryToken`) |
| FOG-07 XSS / SQL injection | Razor otomatik HTML kodlama, EF Core parametreli sorgular |
| FOG-08 İstek sınırı | `Program.cs` (`AddRateLimiter`, dakikada 20) |
| FOG-09 API anahtarı | User Secrets (`Tmdb:ApiKey`) |
| FOG-10 Admin yetkisi | `[Authorize(Roles = "Admin")]` |
| FOG-11 TMDB hatasında devam | `TmdbSyncService` try/catch |
| FOG-12, VG-04 Soft delete | `BaseEntity.IsDeleted`, `CineSenseContext` query filter, hesap silme `UserService.SoftDeleteUser` (Ayarlar + Yönetici paneli) |
| FOG-16 Birim testleri | `CineSense.Tests` (90 test, KK-06 örnek veri testi dahil) |
| FOG-18 Loglama | `Common/Logging/LogService`, `LogRepository`, `Log` entity, Yönetici panelinde "Son Loglar" |
| UI-05 Alan altında hata | `Result.Field` + `Views/Shared/_FieldError` (kayıt, giriş, ayarlar, şifre, yorum, liste formları) |
| FOG-15 DI | `Program.cs` (interface → sınıf eşlemeleri) |

Not: Liste beğenilerini kişi bazında tutmak için (aynı kişinin iki kez beğenmesini engellemek) SRS'teki 16 tabloya ek olarak `ListLike` tablosu eklenmiştir.
