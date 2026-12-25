using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class ProjectsController(AppDbContext db) : ContentControllerBase<Project, ProjectForm>(db)
{
    protected override string ItemName => "專案";
    protected override string PublicPath => "/projects";

    protected override Task<string?> GetPublicPathAsync(Project entity) => ProjectPathAsync(entity.Id);

    protected override string UniqueField => nameof(ProjectForm.Slug);

    protected override Task<List<ContentListItem>> GetListAsync() => Db.Projects
        .OrderByDescending(x => x.IsFeatured).ThenBy(x => x.SortOrder).ThenByDescending(x => x.StartDate).ThenBy(x => x.Id)
        .Select(x => new ContentListItem(x.Id, x.Title, x.IsFeatured ? x.Slug + "（精選）" : x.Slug, x.SortOrder, x.IsPublished))
        .ToListAsync();

    protected override Task<Project?> FindAsync(int id) =>
        Db.Projects.Include(x => x.ProjectSkills).SingleOrDefaultAsync(x => x.Id == id);

    protected override Project NewEntity() =>
        new() { Slug = "", Title = "", Role = "", Summary = "", Problem = "", Solution = "", Result = "" };

    protected override ProjectForm ToForm(Project entity) => new()
    {
        Slug = entity.Slug,
        Title = entity.Title,
        ClientName = entity.ClientName,
        Role = entity.Role,
        Summary = entity.Summary,
        Problem = entity.Problem,
        Solution = entity.Solution,
        Result = entity.Result,
        StartDate = entity.StartDate,
        EndDate = entity.EndDate,
        RepoUrl = entity.RepoUrl,
        DemoUrl = entity.DemoUrl,
        IsFeatured = entity.IsFeatured,
        ExperienceId = entity.ExperienceId,
        SortOrder = entity.SortOrder,
        IsPublished = entity.IsPublished,
        Skills = entity.ProjectSkills.ConvertAll(x => new ProjectSkillInput
        {
            SkillId = x.SkillId, Selected = true, EvidenceNote = x.EvidenceNote,
        }),
    };

    protected override void Apply(ProjectForm form, Project entity)
    {
        entity.Slug = form.Slug;
        entity.Title = form.Title;
        entity.ClientName = form.ClientName;
        entity.Role = form.Role;
        entity.Summary = form.Summary;
        entity.Problem = form.Problem;
        entity.Solution = form.Solution;
        entity.Result = form.Result;
        entity.StartDate = form.StartDate!.Value;
        entity.EndDate = form.EndDate;
        entity.RepoUrl = form.RepoUrl;
        entity.DemoUrl = form.DemoUrl;
        entity.IsFeatured = form.IsFeatured;
        entity.ExperienceId = form.ExperienceId;
        entity.SortOrder = form.SortOrder;
        entity.IsPublished = form.IsPublished;

        var selected = form.Skills.Where(x => x.Selected).DistinctBy(x => x.SkillId).ToDictionary(x => x.SkillId);
        entity.ProjectSkills.RemoveAll(x => !selected.ContainsKey(x.SkillId));
        foreach (var input in selected.Values)
        {
            var link = entity.ProjectSkills.Find(x => x.SkillId == input.SkillId);
            if (link is null)
            {
                link = new ProjectSkill { SkillId = input.SkillId };
                entity.ProjectSkills.Add(link);
            }
            link.EvidenceNote = input.EvidenceNote;
        }
    }

    protected override async Task LoadOptionsAsync(ProjectForm form)
    {
        form.ExperienceOptions = await Db.Experiences
            .OrderBy(x => x.SortOrder).ThenByDescending(x => x.StartDate)
            .Select(x => new SelectListItem(x.CompanyName + "｜" + x.JobTitle, x.Id.ToString()))
            .ToListAsync();

        // 列出所有技能，並保留表單目前的勾選與說明
        var current = form.Skills.DistinctBy(x => x.SkillId).ToDictionary(x => x.SkillId);
        var skills = await Db.Skills
            .OrderBy(x => x.Category.SortOrder).ThenBy(x => x.Category.Name).ThenBy(x => x.SortOrder).ThenBy(x => x.Name)
            .Select(x => new { x.Id, x.Name })
            .ToListAsync();
        form.Skills = skills.ConvertAll(x =>
        {
            var input = current.GetValueOrDefault(x.Id) ?? new ProjectSkillInput { SkillId = x.Id };
            input.Name = x.Name;
            return input;
        });
    }
}
