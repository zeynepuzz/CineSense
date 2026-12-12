using CineSense.Common;
using CineSense.Common.Dtos;
using CineSense.Data.Entities;
using CineSense.DataAccess.Interfaces;

namespace CineSense.Business.Services;

// Liste işlemleri - FG-19, FG-20, FG-21
public interface IListService
{
    void CreateSystemLists(int userId);
    List<ListSummaryDto> GetUserLists(int userId, bool includePrivate);
    ListDetailDto? GetDetail(int listId, int? currentUserId);
    Result Create(int userId, string name, string? description, bool isPublic, out int listId);
    Result Update(int userId, int listId, string name, string? description, bool isPublic);
    Result Delete(int userId, int listId);
    Result AddItem(int userId, int listId, int titleId);
    Result RemoveItem(int userId, int listId, int titleId);
    bool ToggleSystemList(int userId, int titleId, ListType type);
    void EnsureInWatched(int userId, int titleId);
    bool IsInSystemList(int userId, int titleId, ListType type);
    Result ToggleLike(int userId, int listId);
    bool IsLiked(int userId, int listId);
    Result Copy(int userId, int listId, out int newListId);
}

public class ListService : IListService
{
    private readonly IUserListRepository _lists;
    private readonly IUserListItemRepository _items;
    private readonly IListLikeRepository _likes;
    private readonly ITitleRepository _titles;
    private readonly IActivityService _activity;
    private readonly INotificationService _notifications;

    public ListService(IUserListRepository lists, IUserListItemRepository items, IListLikeRepository likes,
        ITitleRepository titles, IActivityService activity, INotificationService notifications)
    {
        _lists = lists;
        _items = items;
        _likes = likes;
        _titles = titles;
        _activity = activity;
        _notifications = notifications;
    }

    // Kayıt sırasında otomatik açılan iki liste (FG-19)
    public void CreateSystemLists(int userId)
    {
        _lists.Add(new UserList { UserId = userId, Name = "İzlediklerim", ListType = ListType.Izlediklerim, IsPublic = true });
        _lists.Add(new UserList { UserId = userId, Name = "İzleyeceklerim", ListType = ListType.Izleyeceklerim, IsPublic = true });
        _lists.Save();
    }

    public List<ListSummaryDto> GetUserLists(int userId, bool includePrivate) =>
        _lists.Query()
            .Where(l => l.UserId == userId && (includePrivate || l.IsPublic))
            .OrderBy(l => l.ListType)
            .Select(l => new ListSummaryDto
            {
                Id = l.Id, Name = l.Name, Description = l.Description, IsPublic = l.IsPublic,
                ListType = l.ListType, ItemCount = l.Items.Count, LikeCount = l.LikeCount,
                OwnerUserName = l.User.UserName
            })
            .ToList();

    public ListDetailDto? GetDetail(int listId, int? currentUserId)
    {
        var list = _lists.GetWithItems(listId);
        if (list == null) return null;
        bool isMine = currentUserId == list.UserId;
        if (!list.IsPublic && !isMine) return null;   // Gizli liste sadece sahibine görünür

        return new ListDetailDto
        {
            Id = list.Id, Name = list.Name, Description = list.Description, IsPublic = list.IsPublic,
            ListType = list.ListType, LikeCount = list.LikeCount, OwnerId = list.UserId,
            OwnerUserName = list.User.UserName, IsMine = isMine,
            ItemCount = list.Items.Count,
            Items = list.Items.OrderBy(i => i.Order).Select(i => TitleService.ToCard(i.Title)).ToList()
        };
    }

    public Result Create(int userId, string name, string? description, bool isPublic, out int listId)
    {
        listId = 0;
        if (string.IsNullOrWhiteSpace(name)) return Result.Fail("Liste adı boş olamaz.");
        var list = new UserList
        {
            UserId = userId, Name = name.Trim(), Description = description?.Trim(),
            IsPublic = isPublic, ListType = ListType.Ozel
        };
        _lists.Add(list);
        _lists.Save();
        listId = list.Id;
        return Result.Ok();
    }

    public Result Update(int userId, int listId, string name, string? description, bool isPublic)
    {
        var list = _lists.GetById(listId);
        if (list == null || list.UserId != userId) return Result.Fail("Liste bulunamadı.");
        if (string.IsNullOrWhiteSpace(name)) return Result.Fail("Liste adı boş olamaz.");
        if (list.ListType == ListType.Ozel) list.Name = name.Trim();   // Sistem listelerinin adı değişmez
        list.Description = description?.Trim();
        list.IsPublic = isPublic;
        _lists.Update(list);
        _lists.Save();
        return Result.Ok();
    }

    public Result Delete(int userId, int listId)
    {
        var list = _lists.GetById(listId);
        if (list == null || list.UserId != userId) return Result.Fail("Liste bulunamadı.");
        if (list.ListType != ListType.Ozel) return Result.Fail("Sistem listeleri silinemez.");
        _lists.Delete(list);
        _lists.Save();
        return Result.Ok();
    }

    public Result AddItem(int userId, int listId, int titleId)
    {
        var list = _lists.GetWithItems(listId);
        if (list == null || list.UserId != userId) return Result.Fail("Liste bulunamadı.");
        var title = _titles.GetById(titleId);
        if (title == null) return Result.Fail("İçerik bulunamadı.");
        if (list.Items.Any(i => i.TitleId == titleId)) return Result.Fail("Bu içerik zaten listede.");

        _items.Add(new UserListItem { ListId = listId, TitleId = titleId, Order = list.Items.Count + 1 });
        _items.Save();
        _activity.Add(userId, ActivityType.ListeyeEkledi, titleId, listId, list.Name);
        return Result.Ok();
    }

    public Result RemoveItem(int userId, int listId, int titleId)
    {
        var list = _lists.GetById(listId);
        if (list == null || list.UserId != userId) return Result.Fail("Liste bulunamadı.");
        var item = _items.Query().FirstOrDefault(i => i.ListId == listId && i.TitleId == titleId);
        if (item == null) return Result.Fail("İçerik listede yok.");
        _items.Remove(item);   // Ara tablo kaydı kalıcı silinir
        _items.Save();
        return Result.Ok();
    }

    // "İzledim" / "İzleyeceğim" butonları: listede yoksa ekler, varsa çıkarır. Eklendiyse true döner.
    public bool ToggleSystemList(int userId, int titleId, ListType type)
    {
        var list = _lists.GetSystemList(userId, type);
        if (list == null) return false;
        var existing = list.Items.FirstOrDefault(i => i.TitleId == titleId);
        if (existing != null)
        {
            RemoveItem(userId, list.Id, titleId);
            return false;
        }
        AddItem(userId, list.Id, titleId);
        return true;
    }

    // Puan verilen içerik otomatik olarak İzlediklerim listesine eklenir (puanladıysa izlemiştir).
    // Aktivite akışına ayrıca "listeye ekledi" yazılmaz; "puan verdi" zaten yazılıyor.
    public void EnsureInWatched(int userId, int titleId)
    {
        var list = _lists.GetSystemList(userId, ListType.Izlediklerim);
        if (list == null || list.Items.Any(i => i.TitleId == titleId)) return;
        _items.Add(new UserListItem { ListId = list.Id, TitleId = titleId, Order = list.Items.Count + 1 });
        _items.Save();
    }

    public bool IsInSystemList(int userId, int titleId, ListType type)
    {
        var list = _lists.GetSystemList(userId, type);
        return list != null && list.Items.Any(i => i.TitleId == titleId);
    }

    // Liste beğen / beğeniyi geri al (FG-21)
    public Result ToggleLike(int userId, int listId)
    {
        var list = _lists.GetById(listId);
        if (list == null || !list.IsPublic) return Result.Fail("Liste bulunamadı.");
        if (list.UserId == userId) return Result.Fail("Kendi listenizi beğenemezsiniz.");

        var like = _likes.Query().FirstOrDefault(l => l.UserId == userId && l.ListId == listId);
        if (like != null)
        {
            _likes.Remove(like);
            list.LikeCount = Math.Max(0, list.LikeCount - 1);
        }
        else
        {
            _likes.Add(new ListLike { UserId = userId, ListId = listId });
            list.LikeCount++;
            _notifications.Notify(list.UserId, userId, NotificationType.ListeBegeni,
                $"\"{list.Name}\" listeniz beğenildi.", $"/Lists/Detail/{list.Id}");
        }
        _lists.Update(list);
        _lists.Save();
        return Result.Ok();
    }

    public bool IsLiked(int userId, int listId) =>
        _likes.Query().Any(l => l.UserId == userId && l.ListId == listId);

    // Başkasının herkese açık listesini kendi listelerine kopyalar (FG-21)
    public Result Copy(int userId, int listId, out int newListId)
    {
        newListId = 0;
        var source = _lists.GetWithItems(listId);
        if (source == null || !source.IsPublic) return Result.Fail("Liste bulunamadı.");

        var copy = new UserList
        {
            UserId = userId,
            Name = source.Name + " (kopya)",
            Description = source.Description,
            IsPublic = true,
            ListType = ListType.Ozel
        };
        _lists.Add(copy);
        _lists.Save();

        foreach (var item in source.Items.OrderBy(i => i.Order))
            _items.Add(new UserListItem { ListId = copy.Id, TitleId = item.TitleId, Order = item.Order });
        _items.Save();

        newListId = copy.Id;
        return Result.Ok();
    }
}
