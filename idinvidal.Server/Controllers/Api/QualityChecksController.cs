using idinvidal.Server.Dtos;
using idinvidal.Server.Services;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Controllers.Api;

[Route("api/quality-checks")]
public class QualityChecksController(IPublicContentService content) : PublicApiController
{
    [HttpGet]
    public Task<IReadOnlyList<QualityCheckDto>> GetAll(CancellationToken cancellationToken) =>
        content.GetQualityChecksAsync(cancellationToken);
}
