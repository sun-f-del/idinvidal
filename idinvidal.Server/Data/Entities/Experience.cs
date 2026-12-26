namespace idinvidal.Server.Data.Entities;

public class Experience : PublishableEntity
{
    private readonly List<ExperienceAchievement> _achievements = [];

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

    /// <summary>順序不固定，顯示時使用 OrderedAchievements。</summary>
    public IReadOnlyList<ExperienceAchievement> Achievements => _achievements;
    public List<Project> Projects { get; } = [];

    public IEnumerable<ExperienceAchievement> OrderedAchievements() => _achievements.OrderBy(x => x.SortOrder).ThenBy(x => x.Id);

    /// <summary>依順序更新既有項目，再補上新增或移除多出的項目。必須先載入 Achievements。</summary>
    public void ReplaceAchievements(IReadOnlyList<string> descriptions)
    {
        var existing = OrderedAchievements().ToList();
        for (var i = 0; i < descriptions.Count; i++)
        {
            if (i < existing.Count)
            {
                existing[i].Description = descriptions[i];
                existing[i].SortOrder = i;
            }
            else
            {
                _achievements.Add(new ExperienceAchievement { Description = descriptions[i], SortOrder = i });
            }
        }
        foreach (var extra in existing.Skip(descriptions.Count))
        {
            _achievements.Remove(extra);
        }
    }
}

public class ExperienceAchievement : EntityBase
{
    public int ExperienceId { get; set; }
    public Experience Experience { get; set; } = null!;

    public required string Description { get; set; }
    public int SortOrder { get; set; }
}
