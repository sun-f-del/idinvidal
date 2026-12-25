using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class CertificationsController(AppDbContext db) : ContentControllerBase<Certification, CertificationForm>(db)
{
    protected override string ItemName => "證照";
    protected override string PublicPath => "/experience";

    protected override Task<List<ContentListItem>> GetListAsync() => Db.Certifications
        .OrderBy(x => x.SortOrder).ThenByDescending(x => x.IssuedDate).ThenBy(x => x.Id)
        .Select(x => new ContentListItem(x.Id, x.Name, x.Issuer, x.SortOrder, x.IsPublished))
        .ToListAsync();

    protected override Task<Certification?> FindAsync(int id) => Db.Certifications.SingleOrDefaultAsync(x => x.Id == id);

    protected override Certification NewEntity() => new() { Name = "", Issuer = "" };

    protected override CertificationForm ToForm(Certification entity) => new()
    {
        Name = entity.Name,
        Issuer = entity.Issuer,
        IssuedDate = entity.IssuedDate,
        ExpiryDate = entity.ExpiryDate,
        CredentialUrl = entity.CredentialUrl,
        SortOrder = entity.SortOrder,
        IsPublished = entity.IsPublished,
    };

    protected override void Apply(CertificationForm form, Certification entity)
    {
        entity.Name = form.Name;
        entity.Issuer = form.Issuer;
        entity.IssuedDate = form.IssuedDate!.Value;
        entity.ExpiryDate = form.ExpiryDate;
        entity.CredentialUrl = form.CredentialUrl;
        entity.SortOrder = form.SortOrder;
        entity.IsPublished = form.IsPublished;
    }
}
