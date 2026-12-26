using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class SkillCategoriesController(SkillCategoryService service)
    : ContentControllerBase<SkillCategory, SkillCategoryForm>(service)
{
    protected override string ItemName => "技能分類";
    protected override string PublicPath => "/skills";
}
