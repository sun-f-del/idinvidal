using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class HighlightsController(AppDbContext db) : ContentControllerBase<ProfileHighlight, HighlightForm>(db)
{
    protected override string ItemName => "適合度與優點";

    protected override async Task<List<ContentListItem>> GetListAsync()
    {
        var names = new Dictionary<HighlightType, string>
        {
            [HighlightType.SuitableRole] = "適合的職位",
            [HighlightType.Value] = "能帶來的價值",
            [HighlightType.Strength] = "優點",
        };
        var items = await Db.ProfileHighlights.AsNoTracking()
            .OrderBy(x => x.Type).ThenBy(x => x.SortOrder).ThenBy(x => x.Id)
            .ToListAsync();
        return items.ConvertAll(x => new ContentListItem(x.Id, x.Title, names[x.Type], x.SortOrder, x.IsPublished));
    }

    protected override Task<ProfileHighlight?> FindAsync(int id) =>
        Db.ProfileHighlights.SingleOrDefaultAsync(x => x.Id == id);

    protected override ProfileHighlight NewEntity() => new() { Title = "", Description = "" };

    protected override HighlightForm ToForm(ProfileHighlight entity) => new()
    {
        Type = entity.Type,
        Title = entity.Title,
        Description = entity.Description,
        ProjectId = entity.ProjectId,
        SortOrder = entity.SortOrder,
        IsPublished = entity.IsPublished,
    };

    protected override void Apply(HighlightForm form, ProfileHighlight entity)
    {
        entity.Type = form.Type;
        entity.Title = form.Title;
        entity.Description = form.Description;
        entity.ProjectId = form.ProjectId;
        entity.SortOrder = form.SortOrder;
        entity.IsPublished = form.IsPublished;
    }

    protected override async Task LoadOptionsAsync(HighlightForm form) =>
        form.ProjectOptions = await Db.Projects
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Title)
            .Select(x => new SelectListItem(x.IsPublished ? x.Title : x.Title + "（未公開）", x.Id.ToString()))
            .ToListAsync();
}
