using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Services;

/// <summary>
/// 一種履歷內容的查詢、欄位對應與儲存，不依賴網頁，因此匯入或排程也能使用。
/// 各內容只需定義查詢與欄位對應。
/// </summary>
public abstract class ContentService<TEntity, TForm>(AppDbContext db, ContentSaver saver)
    where TEntity : EntityBase
    where TForm : ContentForm, new()
{
    protected AppDbContext Db { get; } = db;

    /// <summary>有唯一限制的欄位，重複時錯誤會顯示在該欄位。</summary>
    protected virtual string UniqueField => "";

    public abstract Task<List<ContentListItem>> GetListAsync();

    /// <summary>載入要編輯的資料，需包含 Apply 會異動的關聯。</summary>
    public abstract Task<TEntity?> FindAsync(int id);

    protected abstract TEntity NewEntity();
    protected abstract TForm ToForm(TEntity entity);

    /// <summary>將表單寫入實體。是否公開由 SaveAsync 處理。</summary>
    protected abstract void Apply(TForm form, TEntity entity);

    /// <summary>填入下拉選單等不由表單送出的資料。</summary>
    public virtual Task LoadOptionsAsync(TForm form) => Task.CompletedTask;

    /// <summary>儲存前的額外處理，例如檔案。</summary>
    protected virtual Task<SaveResult> BeforeSaveAsync(TForm form, TEntity entity) => Task.FromResult(SaveResult.Success);

    /// <summary>儲存完成或失敗後的清理。</summary>
    protected virtual void AfterSave(TEntity entity, bool succeeded) { }

    protected virtual void AfterDelete(TEntity entity) { }

    public TForm OpenForm(TEntity entity)
    {
        var form = ToForm(entity);
        form.RowVersion = entity.RowVersion;
        return form;
    }

    public async Task<SaveResult> CreateAsync(TForm form)
    {
        var entity = NewEntity();
        Apply(form, entity);
        Db.Add(entity);
        return await SaveAsync(form, entity);
    }

    /// <returns>找不到資料時為 null。</returns>
    public async Task<SaveResult?> UpdateAsync(int id, TForm form)
    {
        if (await FindAsync(id) is not { } entity)
        {
            return null;
        }
        Apply(form, entity);
        var entry = Db.Entry(entity);
        entry.Property(x => x.RowVersion).OriginalValue = form.RowVersion ?? [];
        // 即使只改了關聯資料，也要更新主資料，版本檢查才會生效
        entry.Property(x => x.UpdatedAt).IsModified = true;
        return await SaveAsync(form, entity);
    }

    /// <summary>已不存在的資料視為刪除成功。</summary>
    public async Task<SaveResult> DeleteAsync(int id)
    {
        if (await FindAsync(id) is not { } entity)
        {
            return SaveResult.Success;
        }
        Db.Remove(entity);
        var result = await saver.CommitAsync();
        if (result.Succeeded)
        {
            AfterDelete(entity);
        }
        return result;
    }

    /// <returns>找不到資料，或這類內容沒有公開開關時為 null。</returns>
    public async Task<SaveResult?> SetPublishedAsync(int id, bool isPublished)
    {
        if (await FindAsync(id) is not PublishableEntity entity)
        {
            return null;
        }
        if (isPublished && await saver.FindLeaksAsync(entity) is { Succeeded: false } leaks)
        {
            return leaks;
        }
        var changed = ChangePublished(entity, isPublished);
        return changed.Succeeded ? await saver.CommitAsync() : changed;
    }

    /// <summary>已公開專案的網址代稱，未公開時為 null。</summary>
    public Task<string?> FindPublicSlugAsync(int projectId) =>
        Db.Projects.Where(x => x.Id == projectId && x.IsPublished).Select(x => (string?)x.Slug).SingleOrDefaultAsync();

    protected Task<List<SelectListItem>> ProjectOptionsAsync() => Db.Projects
        .OrderBy(x => x.SortOrder).ThenBy(x => x.Title)
        .Select(x => new SelectListItem(x.IsPublished ? x.Title : x.Title + "（未公開）", x.Id.ToString()))
        .ToListAsync();

    private async Task<SaveResult> SaveAsync(TForm form, TEntity entity)
    {
        if (form is PublishableForm { IsPublished: var isPublished } && entity is PublishableEntity publishable
            && ChangePublished(publishable, isPublished) is { Succeeded: false } blocked)
        {
            return blocked;
        }
        if (await BeforeSaveAsync(form, entity) is { Succeeded: false } rejected)
        {
            return rejected;
        }
        // 在 BeforeSave 之後檢查，才會包含上傳檔的檔名
        var result = await saver.SaveAsync(entity, form.ConfirmPublish, UniqueField);
        AfterSave(entity, result.Succeeded);
        return result;
    }

    private static SaveResult ChangePublished(PublishableEntity entity, bool isPublished)
    {
        if (!isPublished)
        {
            entity.Unpublish();
            return SaveResult.Success;
        }
        if (entity.FindPublishBlocker() is { } blocker)
        {
            return SaveResult.Fail(blocker.Field, blocker.Message);
        }
        entity.Publish();
        return SaveResult.Success;
    }
}
