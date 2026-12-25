using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Controllers.Api;

/// <summary>供前端確認 API 是否可連線的測試端點。</summary>
[ApiController]
[Route("api/[controller]")]
public class StatusController : ControllerBase
{
    [HttpGet]
    public ActionResult<StatusResponse> Get() => new StatusResponse("ok", DateTimeOffset.UtcNow);
}

public record StatusResponse(string Status, DateTimeOffset ServerTime);
