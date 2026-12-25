namespace idinvidal.Server.Data.Entities;

public class Education : EntityBase, IPublishable
{
    public required string School { get; set; }
    public required string Major { get; set; }

    /// <summary>學位，例如「學士」。</summary>
    public string? Degree { get; set; }

    public DateOnly StartDate { get; set; }

    /// <summary>null 代表在學。</summary>
    public DateOnly? EndDate { get; set; }

    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }
}

public class Certification : EntityBase, IPublishable
{
    public required string Name { get; set; }
    public required string Issuer { get; set; }
    public DateOnly IssuedDate { get; set; }

    /// <summary>null 代表永久有效。</summary>
    public DateOnly? ExpiryDate { get; set; }

    /// <summary>可線上查證的網址。</summary>
    public string? CredentialUrl { get; set; }

    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }
}

public class LanguageSkill : EntityBase, IPublishable
{
    public required string Name { get; set; }

    /// <summary>程度或成績，例如「母語」、「TOEIC 750」。</summary>
    public required string Level { get; set; }

    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }
}
