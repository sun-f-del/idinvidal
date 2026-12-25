using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class HomeController : AdminControllerBase
{
    public IActionResult Index() => View();
}
