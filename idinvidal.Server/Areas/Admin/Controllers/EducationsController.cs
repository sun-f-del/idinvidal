using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class EducationsController(EducationService service)
    : ContentControllerBase<Education, EducationForm>(service)
{
    protected override string ItemName => "學歷";
    protected override string PublicPath => "/experience";
}
