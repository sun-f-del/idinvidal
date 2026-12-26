using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Services;

public class SkillCategoryService(AppDbContext db, ContentSaver saver) : ContentService<SkillCategory, SkillCategoryForm>(db, saver)
{
    protected override string UniqueField => nameof(SkillCategoryForm.Name);

    public override Task<List<ContentListItem>> GetListAsync() => Db.SkillCategories
        .OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
        .Select(x => new ContentListItem(x.Id, x.Name, x.Skills.Count + " 項技能", x.SortOrder, null))
        .ToListAsync();

    public override Task<SkillCategory?> FindAsync(int id) =>
        Db.SkillCategories.SingleOrDefaultAsync(x => x.Id == id);

    protected override SkillCategory NewEntity() => new() { Name = "" };

    protected override SkillCategoryForm ToForm(SkillCategory entity) =>
        new() { Name = entity.Name, SortOrder = entity.SortOrder };

    protected override void Apply(SkillCategoryForm form, SkillCategory entity)
    {
        entity.Name = form.Name;
        entity.SortOrder = form.SortOrder;
    }
}
