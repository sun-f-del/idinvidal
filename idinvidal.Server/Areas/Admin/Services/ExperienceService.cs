using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Services;

public class ExperienceService(AppDbContext db, ContentSaver saver) : ContentService<Experience, ExperienceForm>(db, saver)
{
    public override Task<List<ContentListItem>> GetListAsync() => Db.Experiences
        .OrderBy(x => x.SortOrder).ThenByDescending(x => x.StartDate).ThenBy(x => x.Id)
        .Select(x => new ContentListItem(x.Id, x.CompanyName, x.JobTitle, x.SortOrder, x.IsPublished))
        .ToListAsync();

    public override Task<Experience?> FindAsync(int id) =>
        Db.Experiences.Include(x => x.Achievements).SingleOrDefaultAsync(x => x.Id == id);

    protected override Experience NewEntity() =>
        new() { CompanyName = "", DisplayName = "", JobTitle = "", Summary = "" };

    protected override ExperienceForm ToForm(Experience entity) => new()
    {
        CompanyName = entity.CompanyName,
        DisplayName = entity.DisplayName,
        JobTitle = entity.JobTitle,
        StartDate = entity.StartDate,
        EndDate = entity.EndDate,
        Summary = entity.Summary,
        Achievements = string.Join('\n', entity.OrderedAchievements().Select(x => x.Description)),
        SortOrder = entity.SortOrder,
        IsPublished = entity.IsPublished,
    };

    protected override void Apply(ExperienceForm form, Experience entity)
    {
        entity.CompanyName = form.CompanyName;
        entity.DisplayName = form.DisplayName;
        entity.JobTitle = form.JobTitle;
        entity.StartDate = form.StartDate!.Value;
        entity.EndDate = form.EndDate;
        entity.Summary = form.Summary;
        entity.SortOrder = form.SortOrder;
        entity.ReplaceAchievements(form.AchievementLines());
    }
}
