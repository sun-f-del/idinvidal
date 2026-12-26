using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class ImprovementsController(ImprovementService service)
    : ContentControllerBase<ImprovementRecord, ImprovementForm>(service)
{
    protected override string ItemName => "改進紀錄";
    protected override string PublicPath => "/projects";

    protected override async Task<string?> GetPublicPathAsync(ImprovementRecord entity) =>
        entity.IsPublished ? await ProjectPathAsync(entity.ProjectId) : null;
}
