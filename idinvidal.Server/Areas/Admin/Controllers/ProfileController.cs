using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class ProfileController(ProfileService profile) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await profile.OpenFormAsync());

    [HttpPost]
    public async Task<IActionResult> Index(ProfileForm form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }
        var result = await profile.SaveAsync(form);
        if (!result.Succeeded)
        {
            ShowErrors(result, form);
            return View(form);
        }
        TempData["Message"] = "已儲存";
        return RedirectToAction(nameof(Index));
    }
}
