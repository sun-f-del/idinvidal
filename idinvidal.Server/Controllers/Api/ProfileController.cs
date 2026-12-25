using idinvidal.Server.Dtos;
using idinvidal.Server.Services;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Controllers.Api;

[Route("api/profile")]
public class ProfileController(IPublicContentService content) : PublicApiController
{
    [HttpGet]
    [ProducesResponseType<ProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProfileDto>> Get(CancellationToken cancellationToken) =>
        await content.GetProfileAsync(cancellationToken) is { } profile ? profile : NotFound();
}
