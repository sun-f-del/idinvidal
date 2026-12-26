using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class ProjectsController(ProjectService service)
    : ContentControllerBase<Project, ProjectForm>(service)
{
    protected override string ItemName => "專案";
    protected override string PublicPath => "/projects";

    protected override Task<string?> GetPublicPathAsync(Project entity) => ProjectPathAsync(entity.Id);
}
