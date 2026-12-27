using idinvidal.Server.Dtos;
using idinvidal.Server.Services;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Controllers.Api;

[Route("api/job-links")]
public class JobLinksController(IPublicContentService content) : PublicApiController
{
    [HttpGet("{slug}")]
    [ProducesResponseType<JobLinkDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JobLinkDto>> Get(string slug, CancellationToken cancellationToken) =>
        await content.GetJobLinkAsync(slug, cancellationToken) is { } link ? link : NotFound();
}
