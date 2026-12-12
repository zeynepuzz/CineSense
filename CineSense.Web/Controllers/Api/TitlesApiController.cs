using CineSense.Business.Services;
using CineSense.Common.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.Controllers.Api;

// REST Web API: Aynı Business servislerini kullanır ama HTML sayfası yerine JSON döndürür.
// MVC controller'ları tarayıcıya sayfa (View) gönderir; API controller'ları ise başka uygulamalara
// (mobil uygulama, JavaScript, Postman ...) veri gönderir.
//
// REST kuralları: Adres bir kaynağı gösterir (/api/titles/5), işlem HTTP metoduyla belirtilir (GET = oku).
// SOAP'tan farkı: XML zarf (envelope) yok, düz JSON ve standart HTTP metotları kullanılır.
//
// Örnek istekler (tarayıcıda açılabilir):
//   GET /api/titles?Query=matrix         -> arama
//   GET /api/titles/5                    -> tek içerik detayı
//   GET /api/titles/5/similar            -> benzer içerikler
//   GET /api/titles/trending             -> bu hafta trend
[ApiController]
[Route("api/titles")]
public class TitlesApiController : ControllerBase
{
    private readonly ITitleService _titles;
    private readonly IRecommendationService _recommendations;

    public TitlesApiController(ITitleService titles, IRecommendationService recommendations)
    {
        _titles = titles;
        _recommendations = recommendations;
    }

    [HttpGet]
    public ActionResult<List<TitleCardDto>> Search([FromQuery] TitleSearchDto filter) =>
        _titles.Search(filter);

    [HttpGet("trending")]
    public ActionResult<List<TitleCardDto>> Trending() => _titles.GetTrending(12);

    [HttpGet("{id:int}")]
    public ActionResult<TitleDetailDto> Get(int id)
    {
        var title = _titles.GetDetail(id);
        if (title == null) return NotFound();   // HTTP 404
        return title;                           // HTTP 200 + JSON
    }

    [HttpGet("{id:int}/similar")]
    public ActionResult<List<TitleCardDto>> Similar(int id) => _recommendations.GetSimilar(id, 6);
}
