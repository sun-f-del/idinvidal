using idinvidal.Server.Dtos;
using idinvidal.Server.Services;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Controllers.Api;

[Route("api/projects")]
public class ProjectsController(IPublicContentService content) : PublicApiController
{
    [HttpGet]
    public Task<IReadOnlyList<ProjectSummaryDto>> GetAll(CancellationToken cancellationToken) =>
        content.GetProjectsAsync(cancellationToken);

    [HttpGet("{slug}")]
    [ProducesResponseType<ProjectDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDetailDto>> Get(string slug, CancellationToken cancellationToken) =>
        await content.GetProjectAsync(slug, cancellationToken) is { } project ? project : NotFound();
}
