using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Services;

public class QualityCheckService(AppDbContext db, ContentSaver saver) : ContentService<QualityCheck, QualityCheckForm>(db, saver)
{
    public override async Task<List<ContentListItem>> GetListAsync()
    {
        var items = await Db.QualityChecks
            .OrderByDescending(x => x.RanOn).ThenByDescending(x => x.Id)
            .Select(x => new { x.Id, x.Category, x.Status, x.Summary, x.RanOn })
            .ToListAsync();
        return items.ConvertAll(x => new ContentListItem(
            x.Id, $"{x.Category}｜{x.Status}", $"{x.RanOn:yyyy-MM-dd}｜{x.Summary}", 0, null));
    }

    public override Task<QualityCheck?> FindAsync(int id) => Db.QualityChecks.SingleOrDefaultAsync(x => x.Id == id);

    protected override QualityCheck NewEntity() => new() { Summary = "" };

    protected override QualityCheckForm ToForm(QualityCheck entity) => new()
    {
        Category = entity.Category,
        Status = entity.Status,
        Summary = entity.Summary,
        DetailUrl = entity.DetailUrl,
        RanOn = entity.RanOn,
    };

    protected override void Apply(QualityCheckForm form, QualityCheck entity)
    {
        entity.Category = form.Category;
        entity.Status = form.Status;
        entity.Summary = form.Summary;
        entity.DetailUrl = form.DetailUrl;
        entity.RanOn = form.RanOn!.Value;
    }
}
