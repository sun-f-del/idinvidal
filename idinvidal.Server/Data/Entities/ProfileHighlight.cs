using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace idinvidal.Server.Data.Entities;

/// <summary>適合的職位、能帶來的價值與優點。</summary>
public class ProfileHighlight : EntityBase, IPublishable
{
    public HighlightType Type { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }

    /// <summary>佐證此項目的專案。</summary>
    public int? ProjectId { get; set; }
    public Project? Project { get; set; }

    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<HighlightType>))]
public enum HighlightType : byte
{
    [Display(Name = "適合的職位")]
    SuitableRole = 1,

    [Display(Name = "能帶來的價值")]
    Value = 2,

    [Display(Name = "優點")]
    Strength = 3,
}
