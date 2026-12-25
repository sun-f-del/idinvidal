using idinvidal.Server.Dtos;
using idinvidal.Server.Services;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Controllers.Api;

[Route("api/skills")]
public class SkillsController(IPublicContentService content) : PublicApiController
{
    [HttpGet]
    public Task<IReadOnlyList<SkillCategoryDto>> GetAll(CancellationToken cancellationToken) =>
        content.GetSkillsAsync(cancellationToken);
}
