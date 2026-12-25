using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Pdf;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Areas.Admin.Controllers;

/// <summary>完整版 PDF 含有不公開的聯絡資料，因此只能在後台下載。訪客版見 Api/CvController。</summary>
public class PdfController(CvPdfService pdf) : AdminControllerBase
{
    [HttpGet]
    public IActionResult Index() => View(new PdfForm());

    [HttpGet]
    public async Task<IActionResult> Download(PdfForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(nameof(Index), form);
        }

        var options = new CvPdfOptions(form.IncludePhone, form.UseRealCompanyNames, form.ProjectCount);
        if (await pdf.GenerateAsync(options, cancellationToken) is not { } file)
        {
            TempData["Error"] = "請先填寫個人資料。";
            return RedirectToAction(nameof(Index));
        }
        return File(file.Content, "application/pdf", file.FileName);
    }
}
