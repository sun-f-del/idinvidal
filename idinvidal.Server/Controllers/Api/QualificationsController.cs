using idinvidal.Server.Dtos;
using idinvidal.Server.Services;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Controllers.Api;

/// <summary>學歷、證照與語言能力。</summary>
[Route("api/qualifications")]
public class QualificationsController(IPublicContentService content) : PublicApiController
{
    [HttpGet]
    public Task<QualificationsDto> Get(CancellationToken cancellationToken) =>
        content.GetQualificationsAsync(cancellationToken);
}
