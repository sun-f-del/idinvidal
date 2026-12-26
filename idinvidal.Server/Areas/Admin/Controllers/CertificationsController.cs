using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class CertificationsController(CertificationService service)
    : ContentControllerBase<Certification, CertificationForm>(service)
{
    protected override string ItemName => "證照";
    protected override string PublicPath => "/experience";
}
