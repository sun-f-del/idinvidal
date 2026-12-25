namespace idinvidal.Server.Data.Entities;

public class Experience : EntityBase, IPublishable
{
    /// <summary>真實公司名稱，只在後台顯示。</summary>
    public required string CompanyName { get; set; }

    /// <summary>公開顯示的名稱，可填真名或「某醫療業公司」。</summary>
    public required string DisplayName { get; set; }

    public required string JobTitle { get; set; }
    public DateOnly StartDate { get; set; }

    /// <summary>null 代表在職。</summary>
    public DateOnly? EndDate { get; set; }

    public required string Summary { get; set; }
    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }

    public List<ExperienceAchievement> Achievements { get; } = [];
    public List<Project> Projects { get; } = [];
}

public class ExperienceAchievement : EntityBase
{
    public int ExperienceId { get; set; }
    public Experience Experience { get; set; } = null!;

    public required string Description { get; set; }
    public int SortOrder { get; set; }
}
