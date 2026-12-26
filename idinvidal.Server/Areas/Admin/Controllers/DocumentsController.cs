using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Files;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class DocumentsController(DocumentService service, UploadStore files)
    : ContentControllerBase<ProjectDocument, DocumentForm>(service)
{
    protected override string ItemName => "工程文件";
    protected override string PublicPath => "/projects";

    protected override async Task<string?> GetPublicPathAsync(ProjectDocument entity) =>
        entity.IsPublished ? await ProjectPathAsync(entity.ProjectId) : null;

    /// <summary>預覽檔案，包含未公開的文件。</summary>
    [HttpGet]
    public async Task<IActionResult> Preview(int id) =>
        await Service.FindAsync(id) is { } entity && files.Find(entity.StoredName) is { } path
            ? PhysicalFile(path, entity.ContentType)
            : NotFound();
}
