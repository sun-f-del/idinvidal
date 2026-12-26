using idinvidal.Server.Data.Entities;

namespace idinvidal.Tests;

/// <summary>不需要資料庫。</summary>
public class EntityBehaviorTests
{
    [Fact]
    public void Rejected_file_leaves_the_current_file_unchanged()
    {
        var document = new ProjectDocument { Title = "a", Kind = DocumentKind.Screenshot };
        Assert.False(document.HasFile);
        document.AttachFile("畫面.png", "1.png", "image/png", 10);

        Assert.Throws<InvalidOperationException>(() => document.AttachFile("規格.pdf", "2.pdf", "application/pdf", 20));

        Assert.True(document.HasFile);
        Assert.Equal(("畫面.png", "1.png", "image/png", 10L),
            (document.FileName, document.StoredName, document.ContentType, document.SizeBytes));
    }

    [Fact]
    public void Achievements_keep_existing_items_and_follow_the_new_order()
    {
        var experience = new Experience { CompanyName = "a", DisplayName = "a", JobTitle = "a", Summary = "a" };
        experience.ReplaceAchievements(["一", "二", "三"]);
        var first = experience.OrderedAchievements().First();

        experience.ReplaceAchievements(["二", "新增"]);

        Assert.Equal(["二", "新增"], experience.OrderedAchievements().Select(x => x.Description));
        // 沿用原本的資料列，不是全部刪除重建
        Assert.Same(first, experience.OrderedAchievements().First());
        experience.ReplaceAchievements([]);
        Assert.Empty(experience.Achievements);
    }

    [Fact]
    public void Skills_are_unique_and_keep_existing_links()
    {
        var project = new Project { Slug = "a", Title = "a", Role = "a", Summary = "a", Problem = "a", Solution = "a", Result = "a" };
        project.SetSkills([(1, "原本"), (2, null), (1, "重複")]);
        Assert.Equal([(1, "原本"), (2, null)], project.ProjectSkills.Select(x => (x.SkillId, x.EvidenceNote)));
        var kept = project.ProjectSkills[0];

        project.SetSkills([(3, null), (1, "更新")]);

        Assert.Equal([1, 3], project.ProjectSkills.Select(x => x.SkillId).Order());
        Assert.Same(kept, project.ProjectSkills.Single(x => x.SkillId == 1));
        Assert.Equal("更新", kept.EvidenceNote);
    }
}
