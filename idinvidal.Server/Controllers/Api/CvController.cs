using idinvidal.Server.Caching;
using idinvidal.Server.Pdf;
using idinvidal.Server.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;

namespace idinvidal.Server.Controllers.Api;

/// <summary>訪客下載的 PDF 履歷，不含 Email、電話與公司真名。</summary>
[ApiController]
[Route("api/cv.pdf")]
public class CvController(PublicCvPdfService pdf) : ControllerBase
{
    // 產生 PDF 較耗資源，因此快取並限流
    [HttpGet]
    [OutputCache(PolicyName = PublicCache.PdfPolicy)]
    [EnableRateLimiting(AdminSecurity.PdfRateLimit)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        await pdf.GenerateAsync(cancellationToken) is { } file
            ? File(file.Content, "application/pdf", file.FileName)
            : NotFound();
}
