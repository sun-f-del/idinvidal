using idinvidal.Server.Data.Entities;
using idinvidal.Server.Dtos;
using idinvidal.Server.Pdf;

namespace idinvidal.Tests;

/// <summary>不需要資料庫。</summary>
public class CvDocumentTests
{
    [Fact]
    public void Skills_show_the_number_of_projects_instead_of_a_self_rated_level()
    {
        CvDocument.Initialize();
        SkillEvidenceDto[] evidence = [new("a", "甲", null), new("b", "乙", null)];
        var data = new CvPdfData(
            new("王小明", "工程師", "簡介", null, null, null, null, null, []), null, null, [],
            [new("後端", [new("C#", SkillLevel.Expert, 2019, evidence), new("Go", SkillLevel.Basic, null, [])])],
            [], new([], [], []));

        var text = PdfTests.ReadText(PublicCvPdfService.Render(data).Content);

        Assert.Contains("後端：C#（2 個專案）、Go", text);
        Assert.DoesNotContain("精通", text);
        Assert.DoesNotContain("了解", text);
    }
}
