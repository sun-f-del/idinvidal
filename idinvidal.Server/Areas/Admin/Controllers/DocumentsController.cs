using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Files;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class DocumentsController(AppDbContext db, UploadStore files)
    : ContentControllerBase<ProjectDocument, DocumentForm>(db)
{
    private string? _newFile;
    private string? _replacedFile;

    protected override string ItemName => "工程文件";
    protected override string PublicPath => "/projects";

    protected override async Task<string?> GetPublicPathAsync(ProjectDocument entity) =>
        entity.IsPublished ? await ProjectPathAsync(entity.ProjectId) : null;


    /// <summary>預覽檔案，包含未公開的文件。</summary>
    [HttpGet]
    public async Task<IActionResult> Preview(int id) =>
        await FindAsync(id) is { } entity && files.Find(entity.StoredName) is { } path
            ? PhysicalFile(path, entity.ContentType)
            : NotFound();

    protected override Task<List<ContentListItem>> GetListAsync() => Db.ProjectDocuments
        .OrderBy(x => x.Project.Title).ThenBy(x => x.SortOrder).ThenBy(x => x.Id)
        .Select(x => new ContentListItem(x.Id, x.Title, x.Project.Title + "｜" + x.FileName, x.SortOrder, x.IsPublished))
        .ToListAsync();

    protected override Task<ProjectDocument?> FindAsync(int id) => Db.ProjectDocuments.SingleOrDefaultAsync(x => x.Id == id);

    protected override ProjectDocument NewEntity() => new() { Title = "", FileName = "", StoredName = "", ContentType = "" };

    protected override DocumentForm ToForm(ProjectDocument entity) => new()
    {
        ProjectId = entity.ProjectId,
        Title = entity.Title,
        Kind = entity.Kind,
        CurrentFileName = entity.FileName,
        SortOrder = entity.SortOrder,
        IsPublished = entity.IsPublished,
    };

    protected override void Apply(DocumentForm form, ProjectDocument entity)
    {
        entity.ProjectId = form.ProjectId!.Value;
        entity.Title = form.Title;
        entity.Kind = form.Kind;
        entity.SortOrder = form.SortOrder;
        entity.IsPublished = form.IsPublished;
        form.CurrentFileName = entity.FileName;
    }

    protected override async Task<bool> BeforeSaveAsync(DocumentForm form, ProjectDocument entity)
    {
        if (form.File is null)
        {
            if (entity.StoredName == "")
            {
                ModelState.AddModelError(nameof(form.File), "請選擇檔案");
                return false;
            }
            return true;
        }

        if (form.File.Length > UploadStore.MaxBytes || await UploadStore.DetectAsync(form.File) is not { } kind)
        {
            ModelState.AddModelError(nameof(form.File), $"只接受 {UploadStore.AllowedDescription}");
            return false;
        }

        _replacedFile = entity.StoredName == "" ? null : entity.StoredName;
        _newFile = await files.SaveAsync(form.File, kind);
        entity.StoredName = _newFile;
        entity.ContentType = kind.ContentType;
        entity.SizeBytes = form.File.Length;
        // 副檔名以實際內容為準
        var name = Path.GetFileNameWithoutExtension(Path.GetFileName(form.File.FileName));
        entity.FileName = (name.Length > 150 ? name[..150] : name) + kind.Extension;
        return true;
    }

    protected override void AfterSave(ProjectDocument entity, bool succeeded)
    {
        // 成功時清掉被取代的舊檔，失敗時清掉剛存的新檔
        if ((succeeded ? _replacedFile : _newFile) is { } unused)
        {
            files.Delete(unused);
        }
    }

    protected override void AfterDelete(ProjectDocument entity) => files.Delete(entity.StoredName);

    protected override async Task LoadOptionsAsync(DocumentForm form) => form.ProjectOptions = await ProjectOptionsAsync();
}
