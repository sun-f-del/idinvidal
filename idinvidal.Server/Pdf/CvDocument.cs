using idinvidal.Server.Data.Entities;
using idinvidal.Server.Dtos;
using QuestPDF;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace idinvidal.Server.Pdf;

/// <summary>
/// 履歷版面。採單欄純文字，方便履歷篩選系統（ATS）依序讀取。
/// 沒有內容的區塊不顯示。
/// </summary>
public class CvDocument(CvPdfData data) : IDocument
{
    private const string FontFamily = "Noto Sans TC";
    private const string Accent = "#095E5C";
    private const string Muted = "#595959";

    /// <summary>啟動時呼叫一次：設定授權並載入隨程式散布的字型，不依賴伺服器安裝的字型。</summary>
    public static void Initialize()
    {
        // 個人用途符合 Community License（年收入低於 100 萬美元），見 README
        Settings.License = LicenseType.Community;
        foreach (var name in new[] { "NotoSansTC-Regular.otf", "NotoSansTC-Bold.otf" })
        {
            using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Pdf", "Fonts", name));
            FontManager.RegisterFontFromStream(stream);
        }
    }

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"{data.Profile.FullName} 履歷",
        Author = data.Profile.FullName,
        Language = "zh-TW",
    };

    public void Compose(IDocumentContainer container) => container.Page(page =>
    {
        page.Size(PageSizes.A4);
        page.MarginHorizontal(1.8f, Unit.Centimetre);
        page.MarginVertical(1.5f, Unit.Centimetre);
        page.DefaultTextStyle(x => x.FontFamily(FontFamily).FontSize(9.5f).LineHeight(1.35f));

        page.Content().Column(column =>
        {
            column.Spacing(10);
            column.Item().Element(Header);
            Highlights(column);
            Experiences(column);
            Projects(column);
            Skills(column);
            Qualifications(column);
        });

        page.Footer().AlignCenter().Text(text =>
        {
            text.DefaultTextStyle(x => x.FontSize(8).FontColor(Muted));
            text.CurrentPageNumber();
            text.Span(" / ");
            text.TotalPages();
        });
    });

    private void Header(IContainer container) => container.Column(column =>
    {
        var profile = data.Profile;
        column.Item().Text(profile.FullName).FontSize(20).Bold();
        column.Item().Text(profile.Headline).FontSize(11.5f).FontColor(Accent);

        string?[] contacts = [data.Email, data.Phone, profile.Location, profile.GitHubUrl, profile.LinkedInUrl];
        column.Item().PaddingTop(2).Text(string.Join("  |  ", contacts.Where(x => !string.IsNullOrEmpty(x)))).FontColor(Muted);
        column.Item().PaddingTop(6).Text(profile.Summary);
    });

    private void Highlights(ColumnDescriptor column)
    {
        Section(column, "適合的職位", Of(HighlightType.SuitableRole));
        Section(column, "能帶來的價值與優點", [.. Of(HighlightType.Value), .. Of(HighlightType.Strength)]);

        List<Action<IContainer>> Of(HighlightType type) =>
            [.. data.Profile.Highlights.Where(x => x.Type == type)
                .Select(x => (Action<IContainer>)(c => Labelled(c, x.Title, x.Description)))];
    }

    private void Experiences(ColumnDescriptor column) =>
        Section(column, "工作經歷", [.. data.Experiences.Select(x => (Action<IContainer>)(c => c.Column(item =>
        {
            item.Item().Element(e => Heading(e, $"{x.CompanyName}｜{x.JobTitle}", Period(x.StartDate, x.EndDate)));
            item.Item().Text(x.Summary);
            foreach (var achievement in x.Achievements)
            {
                item.Item().Element(e => Bullet(e, achievement));
            }
        })))]);

    private void Projects(ColumnDescriptor column) =>
        Section(column, "代表專案", [.. data.Projects.Select(x => (Action<IContainer>)(c => c.Column(item =>
        {
            item.Item().Element(e => Heading(e, $"{x.Title}｜{x.Role}", Period(x.StartDate, x.EndDate)));
            item.Item().Text(x.Summary);
            item.Item().Element(e => Labelled(e, "成果", x.Result));
            if (x.Skills.Count > 0)
            {
                item.Item().Element(e => Labelled(e, "技術", string.Join("、", x.Skills.Select(s => s.Name))));
            }
        })))]);

    private void Skills(ColumnDescriptor column) =>
        Section(column, "技能", [.. data.Skills.Select(x => (Action<IContainer>)(c =>
            Labelled(c, x.Name, string.Join("、", x.Skills.Select(SkillText)))))]);

    /// <summary>與前台技能頁相同，以使用過的專案數說明，不顯示自評等級。</summary>
    private static string SkillText(SkillDto skill) =>
        skill.Evidence.Count > 0 ? $"{skill.Name}（{skill.Evidence.Count} 個專案）" : skill.Name;

    private void Qualifications(ColumnDescriptor column)
    {
        Section(column, "學歷", [.. data.Qualifications.Educations.Select(x => (Action<IContainer>)(c =>
            Heading(c, string.Join(" ", new[] { x.School, x.Major, x.Degree }.Where(s => !string.IsNullOrEmpty(s))),
                Period(x.StartDate, x.EndDate, "在學"))))]);
        Section(column, "證照", [.. data.Qualifications.Certifications.Select(x => (Action<IContainer>)(c =>
            Heading(c, $"{x.Name}｜{x.Issuer}", Month(x.IssuedDate))))]);
        Section(column, "語言能力", [.. data.Qualifications.Languages.Select(x => (Action<IContainer>)(c =>
            Labelled(c, x.Name, x.Level)))]);
    }

    private static void Section(ColumnDescriptor column, string title, IReadOnlyList<Action<IContainer>> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        column.Item().Column(section =>
        {
            section.Spacing(5);
            // 標題至少要與下方內容的開頭留在同一頁
            section.Item().EnsureSpace(60).BorderBottom(0.75f).BorderColor(Accent).PaddingBottom(2)
                .Text(title).FontSize(12).Bold().FontColor(Accent);
            foreach (var item in items)
            {
                section.Item().Element(item);
            }
        });
    }

    private static void Heading(IContainer container, string title, string period) => container.Row(row =>
    {
        row.RelativeItem().Text(title).Bold();
        row.AutoItem().PaddingLeft(10).Text(period).FontColor(Muted);
    });

    private static void Labelled(IContainer container, string label, string value) => container.Text(text =>
    {
        text.Span($"{label}：").Bold();
        text.Span(value);
    });

    private static void Bullet(IContainer container, string value) => container.Row(row =>
    {
        row.ConstantItem(10).Text("•");
        row.RelativeItem().Text(value);
    });

    private static string Period(DateOnly start, DateOnly? end, string ongoing = "至今") =>
        $"{Month(start)} – {(end is null ? ongoing : Month(end.Value))}";

    private static string Month(DateOnly date) => $"{date.Year}/{date.Month:D2}";
}
