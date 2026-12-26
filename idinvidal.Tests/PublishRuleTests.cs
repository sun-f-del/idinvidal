using idinvidal.Server.Data.Entities;
using idinvidal.Server.Publishing;

namespace idinvidal.Tests;

/// <summary>不需要資料庫。</summary>
public class PublishRuleTests
{
    private static readonly PublicFacts Facts = new(new HashSet<int> { 1 }, new HashSet<int> { 1 });

    [Theory]
    [InlineData(null, false)]
    [InlineData("  ", false)]
    [InlineData("量測 3 次", true)]
    public void Improvement_can_only_be_published_when_verified(string? verification, bool allowed)
    {
        var record = Improvement(1);
        record.Verification = verification;
        if (allowed)
        {
            record.Publish();
        }
        else
        {
            Assert.Throws<InvalidOperationException>(record.Publish);
        }
        Assert.Equal(allowed, record.IsPublished);
        record.Unpublish();
        Assert.False(record.IsPublished);
    }

    [Theory]
    [InlineData(DocumentKind.Screenshot, "application/pdf", false)]
    [InlineData(DocumentKind.Screenshot, "image/png", true)]
    [InlineData(DocumentKind.Other, "application/pdf", true)]
    public void Screenshot_only_accepts_images(DocumentKind kind, string contentType, bool accepted) =>
        Assert.Equal(accepted, Document(1, kind).Accepts(contentType));

    [Fact]
    public void Each_rule_reports_only_its_own_problem()
    {
        AssertRule(new DocumentProjectIsPublicRule(), Document(1), Document(2), "所屬專案未公開");
        AssertRule(new ImprovementProjectIsPublicRule(), Improvement(1), Improvement(2), "所屬專案未公開");
        AssertRule(new StrengthHasProjectRule(), Highlight(1), Highlight(null), "沒有佐證專案");
        AssertRule(new HighlightProjectIsPublicRule(), Highlight(1), Highlight(2), "佐證專案未公開");
        AssertRule(new SkillIsProvenRule(), new Skill { Id = 1, Name = "a" }, new Skill { Id = 2, Name = "b" }, "沒有任何公開專案");
        // 沒有指定專案由 StrengthHasProjectRule 處理；不同類型的內容不適用
        Assert.Null(new HighlightProjectIsPublicRule().Check(Highlight(null), Facts));
        Assert.Null(new SkillIsProvenRule().Check(Document(2), Facts));
    }

    private static void AssertRule(IPublishRule rule, EntityBase good, EntityBase bad, string message)
    {
        Assert.Null(rule.Check(good, Facts));
        Assert.StartsWith(message, rule.Check(bad, Facts));
    }

    private static ImprovementRecord Improvement(int projectId) =>
        new() { ProjectId = projectId, Title = "a", Problem = "a", Cause = "a", Action = "a" };

    private static ProjectDocument Document(int projectId, DocumentKind kind = DocumentKind.Other) =>
        new() { ProjectId = projectId, Kind = kind, Title = "a" };

    private static ProfileHighlight Highlight(int? projectId) =>
        new() { Type = HighlightType.Strength, Title = "a", Description = "a", ProjectId = projectId };
}
