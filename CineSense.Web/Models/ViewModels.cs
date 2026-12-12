using CineSense.Common;
using CineSense.Common.Dtos;

namespace CineSense.Web.Models;

// View'lara gönderilen, birden fazla DTO'yu bir araya getiren modeller

public class HomeViewModel
{
    public List<TitleCardDto> Trending { get; set; } = new();
    public List<TitleCardDto> TopRated { get; set; } = new();
    public List<ActivityDto> Feed { get; set; } = new();
    public List<RecommendationDto> Recommendations { get; set; } = new();
    public List<TitleCardDto> RecentlyViewed { get; set; } = new();
}

public class DiscoverViewModel
{
    public List<TitleCardDto> Trending { get; set; } = new();
    public List<TitleCardDto> TopRated { get; set; } = new();
    public Dictionary<string, List<TitleCardDto>> Showcases { get; set; } = new();
}

public class SearchViewModel
{
    public TitleSearchDto Filter { get; set; } = new();
    public List<TitleCardDto> Results { get; set; } = new();
    public List<GenreDto> Genres { get; set; } = new();
    public bool ImportedFromTmdb { get; set; }
    public List<string> RecentSearches { get; set; } = new();
}

public class TitleDetailViewModel
{
    public TitleDetailDto Title { get; set; } = new();
    public List<ReviewDto> Reviews { get; set; } = new();
    public List<TitleCardDto> Similar { get; set; } = new();
    public string Sort { get; set; } = "likes";
    public int? MyRating { get; set; }
    public bool InWatched { get; set; }
    public bool InWatchlist { get; set; }
    public List<ListSummaryDto> MyLists { get; set; } = new();
}

public class OnboardingViewModel
{
    public List<TitleCardDto> Titles { get; set; } = new();
    public List<GenreDto> Genres { get; set; } = new();
    public List<int> SelectedGenreIds { get; set; } = new();
    public int CurrentRatingCount { get; set; }
}

public class SettingsViewModel
{
    public ProfileEditDto Profile { get; set; } = new();
    public List<GenreDto> Genres { get; set; } = new();
    public string[] PresetAvatars { get; set; } = Array.Empty<string>();
}

// Profil resmi parçasına (_Avatar.cshtml) gönderilen bilgi
public record AvatarModel(string? Url, string Name, int Size = 32);

// Poster parçasına (_Poster.cshtml) gönderilen bilgi
public record PosterModel(string? Url, string Name);
