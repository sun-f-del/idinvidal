namespace idinvidal.Server.Data.Entities;

public class Project : PublishableEntity
{
    private readonly List<ProjectSkill> _projectSkills = [];

    /// <summary>網址代稱，例如 clinic-booking。</summary>
    public required string Slug { get; set; }

    public required string Title { get; set; }

    /// <summary>客戶名稱，一律不公開。</summary>
    public string? ClientName { get; set; }

    public required string Role { get; set; }
    public required string Summary { get; set; }
    public required string Problem { get; set; }
    public required string Solution { get; set; }
    public required string Result { get; set; }

    /// <summary>踩過的坑、重做的話會怎麼改，面試被追問時最容易派上用場。沒有也能公開。</summary>
    public string? Reflection { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool IsFeatured { get; set; }
    public string? RepoUrl { get; set; }
    public string? DemoUrl { get; set; }

    /// <summary>操作影片，放在外部影片網站。</summary>
    public string? VideoUrl { get; set; }

    public int? ExperienceId { get; set; }
    public Experience? Experience { get; set; }

    public int SortOrder { get; set; }

    public IReadOnlyList<ProjectSkill> ProjectSkills => _projectSkills;

    /// <summary>更換使用的技能，重複的技能以第一筆為準。必須先載入 ProjectSkills。</summary>
    public void SetSkills(IEnumerable<(int SkillId, string? EvidenceNote)> skills)
    {
        var selected = skills.DistinctBy(x => x.SkillId).ToDictionary(x => x.SkillId, x => x.EvidenceNote);
        _projectSkills.RemoveAll(x => !selected.ContainsKey(x.SkillId));
        foreach (var (skillId, note) in selected)
        {
            var link = _projectSkills.Find(x => x.SkillId == skillId);
            if (link is null)
            {
                link = new ProjectSkill { SkillId = skillId };
                _projectSkills.Add(link);
            }
            link.EvidenceNote = note;
        }
    }
}
