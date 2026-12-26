using idinvidal.Server.Data;
using idinvidal.Server.Files;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Controllers.Api;

/// <summary>提供已公開的工程文件。不使用輸出快取，取消公開後立即失效。</summary>
[ApiController]
[Route("api/documents")]
public class DocumentsController(PublicDbContext db, UploadStore files, ILogger<DocumentsController> logger) : ControllerBase
{
    /// <param name="width">圖片的寬度，可用 800 或 1280。沒有這個尺寸時傳回原圖。</param>
    [HttpGet("{id:int}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Get(int id, int? width, CancellationToken cancellationToken)
    {
        if (await db.ProjectDocuments.SingleOrDefaultAsync(x => x.Id == id, cancellationToken) is not { } document)
        {
            return NotFound();
        }
        if (files.Find(document.StoredName) is not { } path)
        {
            logger.LogError("文件 {DocumentId} 的檔案遺失", id);
            return NotFound();
        }

        // 在瀏覽器內顯示，另存時使用原始檔名
        var disposition = new Microsoft.Net.Http.Headers.ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(document.FileName);
        Response.Headers.ContentDisposition = disposition.ToString();
        return width is { } requested && files.FindSmaller(document.StoredName, requested) is { } smaller
            ? PhysicalFile(smaller, FileKind.WebP.ContentType)
            : PhysicalFile(path, document.ContentType, enableRangeProcessing: true);
    }
}
