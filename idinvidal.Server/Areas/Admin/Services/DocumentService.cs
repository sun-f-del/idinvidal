using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Files;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Services;

public class DocumentService(AppDbContext db, ContentSaver saver, UploadStore files) : ContentService<ProjectDocument, DocumentForm>(db, saver)
{
    private string? _newFile;
    private string? _replacedFile;

    public override Task<List<ContentListItem>> GetListAsync() => Db.ProjectDocuments
        .OrderBy(x => x.Project.Title).ThenBy(x => x.SortOrder).ThenBy(x => x.Id)
        .Select(x => new ContentListItem(x.Id, x.Title, x.Project.Title + "｜" + x.FileName, x.SortOrder, x.IsPublished))
        .ToListAsync();

    public override Task<ProjectDocument?> FindAsync(int id) => Db.ProjectDocuments.SingleOrDefaultAsync(x => x.Id == id);

    protected override ProjectDocument NewEntity() => new() { Title = "" };

    protected override DocumentForm ToForm(ProjectDocument entity) => new()
    {
        ProjectId = entity.ProjectId,
        Title = entity.Title,
        Description = entity.Description,
        Kind = entity.Kind,
        CurrentFileName = entity.FileName,
        SortOrder = entity.SortOrder,
        IsPublished = entity.IsPublished,
    };

    protected override void Apply(DocumentForm form, ProjectDocument entity)
    {
        entity.ProjectId = form.ProjectId!.Value;
        entity.Title = form.Title;
        entity.Description = form.Description;
        entity.Kind = form.Kind;
        entity.SortOrder = form.SortOrder;
        form.CurrentFileName = entity.FileName;
    }

    protected override async Task<SaveResult> BeforeSaveAsync(DocumentForm form, ProjectDocument entity)
    {
        _newFile = _replacedFile = null;
        if (form.File is null)
        {
            return entity.HasFile ? CheckKind(entity, entity.ContentType) : Reject("請選擇檔案");
        }

        if (form.File.Length > UploadStore.MaxBytes || await UploadStore.DetectAsync(form.File) is not { } kind)
        {
            return Reject($"只接受 {UploadStore.AllowedDescription}");
        }
        if (CheckKind(entity, kind.ContentType) is { Succeeded: false } rejected)
        {
            return rejected;
        }

        long size;
        if (kind.IsImage)
        {
            await using var source = form.File.OpenReadStream();
            if (ImageProcessor.Process(source) is not { } image)
            {
                return Reject(ImageProcessor.RejectedMessage);
            }
            _newFile = await files.SaveAsync(image);
            (kind, size) = (FileKind.WebP, image.Full.Length);
        }
        else
        {
            _newFile = await files.SaveAsync(form.File, kind);
            size = form.File.Length;
        }
        _replacedFile = entity.HasFile ? entity.StoredName : null;
        // 副檔名以儲存的格式為準
        var name = Path.GetFileNameWithoutExtension(Path.GetFileName(form.File.FileName));
        entity.AttachFile((name.Length > 150 ? name[..150] : name) + kind.Extension, _newFile, kind.ContentType, size);
        return SaveResult.Success;
    }

    private static SaveResult CheckKind(ProjectDocument entity, string contentType) =>
        entity.Accepts(contentType) ? SaveResult.Success : Reject("系統畫面必須是圖片（PNG、JPEG 或 WebP）");

    private static SaveResult Reject(string message) => SaveResult.Fail(nameof(DocumentForm.File), message);

    protected override void AfterSave(ProjectDocument entity, bool succeeded)
    {
        // 成功時清掉被取代的舊檔，失敗時清掉剛存的新檔
        if ((succeeded ? _replacedFile : _newFile) is { } unused)
        {
            files.Delete(unused);
        }
    }

    protected override void AfterDelete(ProjectDocument entity) => files.Delete(entity.StoredName);

    public override async Task LoadOptionsAsync(DocumentForm form) => form.ProjectOptions = await ProjectOptionsAsync();
}
