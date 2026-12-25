using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class ImprovementsController(AppDbContext db) : ContentControllerBase<ImprovementRecord, ImprovementForm>(db)
{
    protected override string ItemName => "改進紀錄";
    protected override string PublicPath => "/projects";

    protected override async Task<string?> GetPublicPathAsync(ImprovementRecord entity) =>
        entity.IsPublished ? await ProjectPathAsync(entity.ProjectId) : null;


    protected override Task<List<ContentListItem>> GetListAsync() => Db.ImprovementRecords
        .OrderBy(x => x.Project.Title).ThenBy(x => x.SortOrder).ThenByDescending(x => x.RecordedDate).ThenBy(x => x.Id)
        .Select(x => new ContentListItem(
            x.Id, x.Title, x.Verification == null ? x.Project.Title + "（尚未驗證）" : x.Project.Title, x.SortOrder, x.IsPublished))
        .ToListAsync();

    protected override Task<ImprovementRecord?> FindAsync(int id) => Db.ImprovementRecords.SingleOrDefaultAsync(x => x.Id == id);

    protected override ImprovementRecord NewEntity() => new() { Title = "", Problem = "", Cause = "", Action = "" };

    protected override ImprovementForm ToForm(ImprovementRecord entity) => new()
    {
        ProjectId = entity.ProjectId,
        Title = entity.Title,
        RecordedDate = entity.RecordedDate,
        Problem = entity.Problem,
        Cause = entity.Cause,
        Action = entity.Action,
        Verification = entity.Verification,
        SortOrder = entity.SortOrder,
        IsPublished = entity.IsPublished,
    };

    protected override void Apply(ImprovementForm form, ImprovementRecord entity)
    {
        entity.ProjectId = form.ProjectId!.Value;
        entity.Title = form.Title;
        entity.RecordedDate = form.RecordedDate!.Value;
        entity.Problem = form.Problem;
        entity.Cause = form.Cause;
        entity.Action = form.Action;
        entity.Verification = form.Verification;
        entity.SortOrder = form.SortOrder;
        entity.IsPublished = form.IsPublished;
    }

    protected override async Task LoadOptionsAsync(ImprovementForm form) => form.ProjectOptions = await ProjectOptionsAsync();
}
