using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class EducationsController(AppDbContext db) : ContentControllerBase<Education, EducationForm>(db)
{
    protected override string ItemName => "學歷";
    protected override string PublicPath => "/experience";

    protected override Task<List<ContentListItem>> GetListAsync() => Db.Educations
        .OrderBy(x => x.SortOrder).ThenByDescending(x => x.StartDate).ThenBy(x => x.Id)
        .Select(x => new ContentListItem(x.Id, x.School, x.Major, x.SortOrder, x.IsPublished))
        .ToListAsync();

    protected override Task<Education?> FindAsync(int id) => Db.Educations.SingleOrDefaultAsync(x => x.Id == id);

    protected override Education NewEntity() => new() { School = "", Major = "" };

    protected override EducationForm ToForm(Education entity) => new()
    {
        School = entity.School,
        Major = entity.Major,
        Degree = entity.Degree,
        StartDate = entity.StartDate,
        EndDate = entity.EndDate,
        SortOrder = entity.SortOrder,
        IsPublished = entity.IsPublished,
    };

    protected override void Apply(EducationForm form, Education entity)
    {
        entity.School = form.School;
        entity.Major = form.Major;
        entity.Degree = form.Degree;
        entity.StartDate = form.StartDate!.Value;
        entity.EndDate = form.EndDate;
        entity.SortOrder = form.SortOrder;
        entity.IsPublished = form.IsPublished;
    }
}
