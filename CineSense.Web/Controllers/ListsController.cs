using CineSense.Business.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CineSense.Web.Controllers;

// Listeler - FG-19, FG-20, FG-21
public class ListsController : BaseController
{
    private readonly IListService _lists;

    public ListsController(IListService lists) => _lists = lists;

    [Authorize]
    public IActionResult Index() => View(_lists.GetUserLists(UserId, includePrivate: true));

    [Authorize, HttpPost]
    public IActionResult Create(string name, string? description, bool isPublic)
    {
        var result = _lists.Create(UserId, name, description, isPublic, out int listId);
        ShowResult(result, "Liste oluşturuldu.");
        return result.Success ? RedirectToAction(nameof(Detail), new { id = listId }) : RedirectToAction(nameof(Index));
    }

    public IActionResult Detail(int id)
    {
        var list = _lists.GetDetail(id, CurrentUserId);
        if (list == null) return NotFound();
        ViewBag.LikedByMe = CurrentUserId != null && _lists.IsLiked(UserId, id);
        return View(list);
    }

    [Authorize, HttpGet]
    public IActionResult Edit(int id)
    {
        var list = _lists.GetDetail(id, UserId);
        if (list == null || !list.IsMine) return NotFound();
        return View(list);
    }

    [Authorize, HttpPost]
    public IActionResult Edit(int id, string name, string? description, bool isPublic)
    {
        ShowResult(_lists.Update(UserId, id, name, description, isPublic), "Liste güncellendi.");
        return RedirectToAction(nameof(Detail), new { id });
    }

    [Authorize, HttpPost]
    public IActionResult Delete(int id)
    {
        ShowResult(_lists.Delete(UserId, id), "Liste silindi.");
        return RedirectToAction(nameof(Index));
    }

    [Authorize, HttpPost]
    public IActionResult RemoveItem(int listId, int titleId)
    {
        ShowResult(_lists.RemoveItem(UserId, listId, titleId), "İçerik listeden çıkarıldı.");
        return RedirectToAction(nameof(Detail), new { id = listId });
    }

    [Authorize, HttpPost]
    public IActionResult Like(int id)
    {
        ShowResult(_lists.ToggleLike(UserId, id));
        return RedirectToAction(nameof(Detail), new { id });
    }

    [Authorize, HttpPost]
    public IActionResult Copy(int id)
    {
        var result = _lists.Copy(UserId, id, out int newId);
        ShowResult(result, "Liste kopyalandı.");
        return result.Success ? RedirectToAction(nameof(Detail), new { id = newId }) : RedirectToAction(nameof(Detail), new { id });
    }
}
