using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class ExperiencesController(AppDbContext db) : ContentControllerBase<Experience, ExperienceForm>(db)
{
    protected override string ItemName => "工作經歷";
    protected override string PublicPath => "/experience";

    protected override Task<List<ContentListItem>> GetListAsync() => Db.Experiences
        .OrderBy(x => x.SortOrder).ThenByDescending(x => x.StartDate).ThenBy(x => x.Id)
        .Select(x => new ContentListItem(x.Id, x.CompanyName, x.JobTitle, x.SortOrder, x.IsPublished))
        .ToListAsync();

    protected override Task<Experience?> FindAsync(int id) =>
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
        Achievements = string.Join('\n', Ordered(entity).Select(x => x.Description)),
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
        entity.IsPublished = form.IsPublished;

        // 依行的順序更新既有項目，再補上新增或移除多出的項目
        var lines = form.AchievementLines();
        var existing = Ordered(entity).ToList();
        for (var i = 0; i < lines.Length; i++)
        {
            if (i < existing.Count)
            {
                existing[i].Description = lines[i];
                existing[i].SortOrder = i;
            }
            else
            {
                entity.Achievements.Add(new ExperienceAchievement { Description = lines[i], SortOrder = i });
            }
        }
        foreach (var extra in existing.Skip(lines.Length))
        {
            entity.Achievements.Remove(extra);
        }
    }

    private static IEnumerable<ExperienceAchievement> Ordered(Experience entity) =>
        entity.Achievements.OrderBy(x => x.SortOrder).ThenBy(x => x.Id);
}
