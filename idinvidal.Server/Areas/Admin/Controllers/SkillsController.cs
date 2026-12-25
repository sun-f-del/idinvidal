using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class SkillsController(AppDbContext db) : ContentControllerBase<Skill, SkillForm>(db)
{
    protected override string ItemName => "技能";
    protected override string PublicPath => "/skills";
    protected override string UniqueField => nameof(SkillForm.Name);

    protected override Task<List<ContentListItem>> GetListAsync() => Db.Skills
        .OrderBy(x => x.Category.SortOrder).ThenBy(x => x.Category.Name).ThenBy(x => x.SortOrder).ThenBy(x => x.Name)
        .Select(x => new ContentListItem(x.Id, x.Name, x.Category.Name, x.SortOrder, x.IsPublished))
        .ToListAsync();

    protected override Task<Skill?> FindAsync(int id) => Db.Skills.SingleOrDefaultAsync(x => x.Id == id);

    protected override Skill NewEntity() => new() { Name = "" };

    protected override SkillForm ToForm(Skill entity) => new()
    {
        Name = entity.Name,
        CategoryId = entity.CategoryId,
        Level = entity.Level,
        StartedYear = entity.StartedYear,
        SortOrder = entity.SortOrder,
        IsPublished = entity.IsPublished,
    };

    protected override void Apply(SkillForm form, Skill entity)
    {
        entity.Name = form.Name;
        entity.CategoryId = form.CategoryId!.Value;
        entity.Level = form.Level;
        entity.StartedYear = form.StartedYear;
        entity.SortOrder = form.SortOrder;
        entity.IsPublished = form.IsPublished;
    }

    protected override async Task LoadOptionsAsync(SkillForm form) =>
        form.CategoryOptions = await Db.SkillCategories
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
            .Select(x => new SelectListItem(x.Name, x.Id.ToString()))
            .ToListAsync();
}
