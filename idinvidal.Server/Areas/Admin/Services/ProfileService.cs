using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Services;

/// <summary>個人資料只有一筆，第一次儲存時建立。</summary>
public class ProfileService(AppDbContext db, ContentSaver saver)
{
    public async Task<ProfileForm> OpenFormAsync()
    {
        var profile = await db.Profiles.SingleOrDefaultAsync();
        return profile is null ? new ProfileForm() : new ProfileForm
        {
            FullName = profile.FullName,
            Headline = profile.Headline,
            Summary = profile.Summary,
            Story = profile.Story,
            Keywords = profile.Keywords,
            Location = profile.Location,
            GitHubUrl = profile.GitHubUrl,
            LinkedInUrl = profile.LinkedInUrl,
            Email = profile.Email,
            Phone = profile.Phone,
            RowVersion = profile.RowVersion,
        };
    }

    public async Task<SaveResult> SaveAsync(ProfileForm form)
    {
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
        profile.Story = form.Story;
        profile.Keywords = form.Keywords;
        profile.Location = form.Location;
        profile.GitHubUrl = form.GitHubUrl;
        profile.LinkedInUrl = form.LinkedInUrl;
        profile.Email = form.Email;
        profile.Phone = form.Phone;

        return await saver.SaveAsync(profile, form.ConfirmPublish);
    }
}
