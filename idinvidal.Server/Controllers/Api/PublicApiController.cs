using idinvidal.Server.Caching;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace idinvidal.Server.Controllers.Api;

/// <summary>公開內容 API 的基底類別，統一套用快取。</summary>
[ApiController]
[OutputCache(PolicyName = PublicCache.Policy)]
public abstract class PublicApiController : ControllerBase;
