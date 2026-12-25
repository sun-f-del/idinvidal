using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class LanguagesController(AppDbContext db) : ContentControllerBase<LanguageSkill, LanguageForm>(db)
{
    protected override string ItemName => "語言能力";
    protected override string PublicPath => "/experience";
    protected override string UniqueField => nameof(LanguageForm.Name);

    protected override Task<List<ContentListItem>> GetListAsync() => Db.LanguageSkills
        .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
        .Select(x => new ContentListItem(x.Id, x.Name, x.Level, x.SortOrder, x.IsPublished))
        .ToListAsync();

    protected override Task<LanguageSkill?> FindAsync(int id) => Db.LanguageSkills.SingleOrDefaultAsync(x => x.Id == id);

    protected override LanguageSkill NewEntity() => new() { Name = "", Level = "" };

    protected override LanguageForm ToForm(LanguageSkill entity) => new()
    {
        Name = entity.Name,
        Level = entity.Level,
        SortOrder = entity.SortOrder,
        IsPublished = entity.IsPublished,
    };

    protected override void Apply(LanguageForm form, LanguageSkill entity)
    {
        entity.Name = form.Name;
        entity.Level = form.Level;
        entity.SortOrder = form.SortOrder;
        entity.IsPublished = form.IsPublished;
    }
}
