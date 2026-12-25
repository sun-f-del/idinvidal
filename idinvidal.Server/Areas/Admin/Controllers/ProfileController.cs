using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

/// <summary>個人資料只有一筆，第一次儲存時建立。</summary>
public class ProfileController(AppDbContext db) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var profile = await db.Profiles.SingleOrDefaultAsync();
        return View(profile is null ? new ProfileForm() : new ProfileForm
        {
            FullName = profile.FullName,
            Headline = profile.Headline,
            Summary = profile.Summary,
            Location = profile.Location,
            GitHubUrl = profile.GitHubUrl,
            LinkedInUrl = profile.LinkedInUrl,
            Email = profile.Email,
            Phone = profile.Phone,
            RowVersion = profile.RowVersion,
        });
    }

    [HttpPost]
    public async Task<IActionResult> Index(ProfileForm form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var profile = await db.Profiles.SingleOrDefaultAsync();
        if (profile is null)
        {
            profile = new Profile { Id = Profile.SingletonId, FullName = "", Headline = "", Summary = "" };
            db.Add(profile);
        }
        else
        {
            var entry = db.Entry(profile);
            entry.Property(x => x.RowVersion).OriginalValue = form.RowVersion ?? [];
            entry.Property(x => x.UpdatedAt).IsModified = true;
        }

        profile.FullName = form.FullName;
        profile.Headline = form.Headline;
        profile.Summary = form.Summary;
        profile.Location = form.Location;
        profile.GitHubUrl = form.GitHubUrl;
        profile.LinkedInUrl = form.LinkedInUrl;
        profile.Email = form.Email;
        profile.Phone = form.Phone;

        if (!await ConfirmPublishAsync(form, profile) || !await TrySaveAsync(db))
        {
            return View(form);
        }
        TempData["Message"] = "已儲存";
        return RedirectToAction(nameof(Index));
    }
}
