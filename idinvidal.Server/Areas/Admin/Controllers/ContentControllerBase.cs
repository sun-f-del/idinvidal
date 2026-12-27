using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Publishing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace idinvidal.Server.Areas.Admin.Controllers;

/// <summary>
/// 內容管理的共用畫面：列表、新增、修改、刪除與公開切換。資料處理由 ContentService 負責。
/// 各內容需提供 Views/{Controller}/_Fields.cshtml。
/// </summary>
public abstract class ContentControllerBase<TEntity, TForm>(ContentService<TEntity, TForm> service) : AdminControllerBase
    where TEntity : EntityBase
    where TForm : ContentForm, new()
{
    protected ContentService<TEntity, TForm> Service { get; } = service;

    /// <summary>畫面上顯示的內容名稱，例如「工作經歷」。</summary>
    protected abstract string ItemName { get; }

    /// <summary>這類內容在前台的頁面。</summary>
    protected abstract string PublicPath { get; }

    /// <summary>單筆內容在前台的頁面，訪客看不到時為 null。</summary>
    protected virtual Task<string?> GetPublicPathAsync(TEntity entity) =>
        Task.FromResult(PublishChecker.IsPublic(entity) ? PublicPath : null);

    /// <summary>專案內容的前台頁面，專案未公開時為 null。</summary>
    protected async Task<string?> ProjectPathAsync(int projectId) =>
        await Service.FindPublicSlugAsync(projectId) is { } slug ? $"/projects/{slug}" : null;

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        ViewData["ItemName"] = ItemName;
        ViewData["EntityType"] = typeof(TEntity).Name;
    }

    [HttpGet]
    public virtual async Task<IActionResult> Index()
    {
        ViewData["PublicPath"] = PublicPath;
        return View("List", await Service.GetListAsync());
    }

    [HttpGet]
    public Task<IActionResult> Create() => FormAsync(new TForm());

    [HttpPost]
    public async Task<IActionResult> Create(TForm form) =>
        ModelState.IsValid ? await ShowResultAsync(await Service.CreateAsync(form), form, "已新增") : await FormAsync(form);

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        if (await Service.FindAsync(id) is not { } entity)
        {
            return NotFound();
        }
        ViewData["PublicPath"] = await GetPublicPathAsync(entity);
        return await FormAsync(Service.OpenForm(entity));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, TForm form)
    {
        if (!ModelState.IsValid)
        {
            return await FormAsync(form);
        }
        return await Service.UpdateAsync(id, form) is { } result ? await ShowResultAsync(result, form, "已儲存") : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        if (!(await Service.DeleteAsync(id)).Succeeded)
        {
            TempData["Error"] = "無法刪除：這筆資料仍被其他資料使用，請先解除關聯。";
            return RedirectToAction(nameof(Index));
        }
        return Done("已刪除");
    }

    [HttpPost]
    public async Task<IActionResult> SetPublished(int id, bool isPublished)
    {
        if (await Service.SetPublishedAsync(id, isPublished) is not { } result)
        {
            return NotFound();
        }
        if (result.Succeeded)
        {
            return Done(isPublished ? "已公開" : "已取消公開");
        }
        var reasons = string.Join("；", result.Errors.Select(x => x.Message.TrimEnd('。')));
        TempData["Error"] = result.NeedsConfirm
            ? $"尚未公開：{reasons}。請修改內容，或勾選「公開」並儲存，再確認可以公開。"
            : $"無法變更：{reasons}。";
        return RedirectToAction(nameof(Edit), new { id });
    }

    private async Task<IActionResult> ShowResultAsync(SaveResult result, TForm form, string message)
    {
        if (result.Succeeded)
        {
            return Done(message);
        }
        ShowErrors(result, form);
        return await FormAsync(form);
    }

    private async Task<IActionResult> FormAsync(TForm form)
    {
        await Service.LoadOptionsAsync(form);
        return View("Form", form);
    }

    private RedirectToActionResult Done(string message)
    {
        TempData["Message"] = message;
        return RedirectToAction(nameof(Index));
    }
}
