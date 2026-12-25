using idinvidal.Server.Dtos;
using idinvidal.Server.Services;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Controllers.Api;

[Route("api/experiences")]
public class ExperiencesController(IPublicContentService content) : PublicApiController
{
    [HttpGet]
    public Task<IReadOnlyList<ExperienceDto>> GetAll(CancellationToken cancellationToken) =>
        content.GetExperiencesAsync(cancellationToken);
}
