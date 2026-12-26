using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class HighlightsController(HighlightService service)
    : ContentControllerBase<ProfileHighlight, HighlightForm>(service)
{
    protected override string ItemName => "適合度與優點";
    protected override string PublicPath => "/";
}
