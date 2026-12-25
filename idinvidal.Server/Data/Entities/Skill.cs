using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace idinvidal.Server.Data.Entities;

public class SkillCategory : EntityBase
{
    public required string Name { get; set; }
    public int SortOrder { get; set; }

    public List<Skill> Skills { get; } = [];
}

public class Skill : EntityBase, IPublishable
{
    public int CategoryId { get; set; }
    public SkillCategory Category { get; set; } = null!;

    public required string Name { get; set; }
    public SkillLevel Level { get; set; }

    /// <summary>開始使用的年份，年資由此計算，不必每年更新。</summary>
    public short? StartedYear { get; set; }

    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }

    public List<ProjectSkill> ProjectSkills { get; } = [];
}

/// <summary>技能在專案中的使用證據。</summary>
public class ProjectSkill
{
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public int SkillId { get; set; }
    public Skill Skill { get; set; } = null!;

    /// <summary>說明在專案中如何使用此技能。</summary>
    public string? EvidenceNote { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<SkillLevel>))]
public enum SkillLevel : byte
{
    [Display(Name = "了解")]
    Basic = 1,

    [Display(Name = "熟悉")]
    Proficient = 2,

    [Display(Name = "精通")]
    Expert = 3,
}
