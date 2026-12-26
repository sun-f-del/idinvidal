using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class LanguagesController(LanguageService service)
    : ContentControllerBase<LanguageSkill, LanguageForm>(service)
{
    protected override string ItemName => "語言能力";
    protected override string PublicPath => "/experience";
}
