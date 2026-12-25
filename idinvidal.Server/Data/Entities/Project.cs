namespace idinvidal.Server.Data.Entities;

public class Project : EntityBase, IPublishable
{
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
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool IsFeatured { get; set; }
    public string? RepoUrl { get; set; }
    public string? DemoUrl { get; set; }

    public int? ExperienceId { get; set; }
    public Experience? Experience { get; set; }

    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }

    public List<ProjectSkill> ProjectSkills { get; } = [];
}
