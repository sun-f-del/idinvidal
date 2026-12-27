using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class JobLinksController(JobLinkService service) : ContentControllerBase<JobLink, JobLinkForm>(service)
{
    protected override string ItemName => "職缺連結";

    // 沒有單一對應頁面，每筆各自的連結見 GetPublicPathAsync
    protected override string PublicPath => "/";

    protected override Task<string?> GetPublicPathAsync(JobLink entity) => Task.FromResult<string?>($"/for/{entity.Slug}");
}
