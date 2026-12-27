using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Services;

public class JobLinkService(AppDbContext db, ContentSaver saver) : ContentService<JobLink, JobLinkForm>(db, saver)
{
    protected override string UniqueField => nameof(JobLinkForm.Slug);

    public override Task<List<ContentListItem>> GetListAsync() => Db.JobLinks.AsNoTracking()
        .OrderBy(x => x.Label)
        .Select(x => new ContentListItem(x.Id, x.Label, "/for/" + x.Slug, 0, null))
        .ToListAsync();

    public override Task<JobLink?> FindAsync(int id) =>
        Db.JobLinks.Include(x => x.Projects).SingleOrDefaultAsync(x => x.Id == id);

    protected override JobLink NewEntity() => new() { Slug = "", Label = "" };

    protected override JobLinkForm ToForm(JobLink entity) => new()
    {
        Slug = entity.Slug,
        Label = entity.Label,
        HeadlineOverride = entity.HeadlineOverride,
        Projects = [.. entity.Projects.Select(x => new JobLinkProjectInput
        {
            ProjectId = x.ProjectId, Selected = true, SortOrder = x.SortOrder,
        })],
    };

    protected override void Apply(JobLinkForm form, JobLink entity)
    {
        entity.Slug = form.Slug;
        entity.Label = form.Label;
        entity.HeadlineOverride = form.HeadlineOverride;
        entity.SetProjects(form.Projects.Where(x => x.Selected).OrderBy(x => x.SortOrder).Select(x => x.ProjectId));
    }

    public override async Task LoadOptionsAsync(JobLinkForm form)
    {
        // 列出所有專案，並保留表單目前的勾選與順序
        var current = form.Projects.DistinctBy(x => x.ProjectId).ToDictionary(x => x.ProjectId);
        var projects = await Db.Projects.AsNoTracking()
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Title)
            .Select(x => new { x.Id, x.Title, x.IsPublished })
            .ToListAsync();
        form.Projects = projects.ConvertAll(x =>
        {
            var input = current.GetValueOrDefault(x.Id) ?? new JobLinkProjectInput { ProjectId = x.Id };
            input.Name = x.IsPublished ? x.Title : x.Title + "（未公開）";
            return input;
        });
    }
}
