using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using idinvidal.Server.Models;

namespace idinvidal.Server.Controllers;

/// <summary>MVC 頁面的共用錯誤頁。API 的錯誤由 ProblemDetails 處理。</summary>
[ApiExplorerSettings(IgnoreApi = true)]
public class ErrorController : Controller
{
    [Route("/error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Index() =>
        View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
