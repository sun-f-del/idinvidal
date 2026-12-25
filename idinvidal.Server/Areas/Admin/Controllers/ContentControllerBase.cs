using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Publishing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

/// <summary>
/// 內容管理的共用流程：列表、新增、修改、刪除與公開切換。
/// 各內容只需定義欄位對應，並提供 Views/{Controller}/_Fields.cshtml。
/// </summary>
public abstract class ContentControllerBase<TEntity, TForm>(AppDbContext db) : AdminControllerBase
    where TEntity : EntityBase
    where TForm : ContentForm, new()
{
    protected AppDbContext Db { get; } = db;

    /// <summary>畫面上顯示的內容名稱，例如「工作經歷」。</summary>
    protected abstract string ItemName { get; }

    /// <summary>這類內容在前台的頁面。</summary>
    protected abstract string PublicPath { get; }

    /// <summary>單筆內容在前台的頁面，訪客看不到時為 null。</summary>
    protected virtual Task<string?> GetPublicPathAsync(TEntity entity) =>
        Task.FromResult(PublishChecker.IsPublic(entity) ? PublicPath : null);

    /// <summary>專案內容的前台頁面，專案未公開時為 null。</summary>
    protected async Task<string?> ProjectPathAsync(int projectId) =>
        await Db.Projects.Where(x => x.Id == projectId && x.IsPublished).Select(x => x.Slug).SingleOrDefaultAsync() is { } slug
            ? $"/projects/{slug}"
            : null;

    /// <summary>有唯一限制的欄位，重複時錯誤會顯示在該欄位。</summary>
    protected virtual string UniqueField => "";

    protected abstract Task<List<ContentListItem>> GetListAsync();

    /// <summary>載入要編輯的資料，需包含 Apply 會異動的關聯。</summary>
    protected abstract Task<TEntity?> FindAsync(int id);

    protected abstract TEntity NewEntity();
    protected abstract TForm ToForm(TEntity entity);
    protected abstract void Apply(TForm form, TEntity entity);

    /// <summary>填入下拉選單等不由表單送出的資料。</summary>
    protected virtual Task LoadOptionsAsync(TForm form) => Task.CompletedTask;

    /// <summary>儲存前的額外處理，例如檔案。回傳 false 時中止，並需自行寫入 ModelState。</summary>
    protected virtual Task<bool> BeforeSaveAsync(TForm form, TEntity entity) => Task.FromResult(true);

    /// <summary>儲存完成或失敗後的清理。</summary>
    protected virtual void AfterSave(TEntity entity, bool succeeded) { }

    protected virtual void AfterDelete(TEntity entity) { }

    protected Task<List<SelectListItem>> ProjectOptionsAsync() => Db.Projects
        .OrderBy(x => x.SortOrder).ThenBy(x => x.Title)
        .Select(x => new SelectListItem(x.IsPublished ? x.Title : x.Title + "（未公開）", x.Id.ToString()))
        .ToListAsync();

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        ViewData["ItemName"] = ItemName;
        ViewData["EntityType"] = typeof(TEntity).Name;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewData["PublicPath"] = PublicPath;
        return View("List", await GetListAsync());
    }

    [HttpGet]
    public Task<IActionResult> Create() => FormAsync(new TForm());

    [HttpPost]
    public async Task<IActionResult> Create(TForm form)
    {
        if (!ModelState.IsValid)
        {
            return await FormAsync(form);
        }

        var entity = NewEntity();
        Apply(form, entity);
        Db.Add(entity);
        return await SaveAsync(form, entity) ? Done("已新增") : await FormAsync(form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        if (await FindAsync(id) is not { } entity)
        {
            return NotFound();
        }
        var form = ToForm(entity);
        form.RowVersion = entity.RowVersion;
        ViewData["PublicPath"] = await GetPublicPathAsync(entity);
        return await FormAsync(form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, TForm form)
    {
        if (!ModelState.IsValid)
        {
            return await FormAsync(form);
        }
        if (await FindAsync(id) is not { } entity)
        {
            return NotFound();
        }

        Apply(form, entity);
        var entry = Db.Entry(entity);
        entry.Property(x => x.RowVersion).OriginalValue = form.RowVersion ?? [];
        // 即使只改了關聯資料，也要更新主資料，版本檢查才會生效
        entry.Property(x => x.UpdatedAt).IsModified = true;
        return await SaveAsync(form, entity) ? Done("已儲存") : await FormAsync(form);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        if (await FindAsync(id) is { } entity)
        {
            Db.Remove(entity);
            if (!await TrySaveAsync(Db))
            {
                TempData["Error"] = "無法刪除：這筆資料仍被其他資料使用，請先解除關聯。";
                return RedirectToAction(nameof(Index));
            }
            AfterDelete(entity);
        }
        return Done("已刪除");
    }

    [HttpPost]
    public async Task<IActionResult> SetPublished(int id, bool isPublished)
    {
        if (await FindAsync(id) is not IPublishable entity)
        {
            return NotFound();
        }
        entity.IsPublished = isPublished;
        if (isPublished && await FindLeaksAsync((TEntity)entity) is { Count: > 0 } leaks)
        {
            TempData["Error"] = $"尚未公開：{string.Join("；", leaks)}。請修改內容，或勾選「公開」並儲存，再確認可以公開。";
            return RedirectToAction(nameof(Edit), new { id });
        }
        if (!await TrySaveAsync(Db))
        {
            TempData["Error"] = "無法變更：公開前的必填內容尚未完成，請先修改這筆資料。";
            return RedirectToAction(nameof(Index));
        }
        return Done(isPublished ? "已公開" : "已取消公開");
    }

    private async Task<bool> SaveAsync(TForm form, TEntity entity)
    {
        if (!await BeforeSaveAsync(form, entity))
        {
            return false;
        }
        // 在 BeforeSave 之後檢查，才會包含上傳檔的檔名
        var succeeded = await ConfirmPublishAsync(form, entity) && await TrySaveAsync(Db, UniqueField);
        AfterSave(entity, succeeded);
        return succeeded;
    }

    private async Task<IActionResult> FormAsync(TForm form)
    {
        await LoadOptionsAsync(form);
        return View("Form", form);
    }

    private RedirectToActionResult Done(string message)
    {
        TempData["Message"] = message;
        return RedirectToAction(nameof(Index));
    }
}
