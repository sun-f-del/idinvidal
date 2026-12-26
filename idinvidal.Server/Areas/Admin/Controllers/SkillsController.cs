using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class SkillsController(SkillService service)
    : ContentControllerBase<Skill, SkillForm>(service)
{
    protected override string ItemName => "技能";
    protected override string PublicPath => "/skills";
}
