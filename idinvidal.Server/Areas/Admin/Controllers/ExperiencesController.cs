using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class ExperiencesController(ExperienceService service)
    : ContentControllerBase<Experience, ExperienceForm>(service)
{
    protected override string ItemName => "工作經歷";
    protected override string PublicPath => "/experience";
}
