using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Services;

public class NoteService(AppDbContext db, ContentSaver saver) : ContentService<ExperienceNote, NoteForm>(db, saver)
{
    public override Task<List<ContentListItem>> GetListAsync() => GetListAsync(null);

    /// <summary>依標籤篩選，面試前可以依題型調出相關素材。</summary>
    public async Task<List<ContentListItem>> GetListAsync(string? tag)
    {
        var query = Db.ExperienceNotes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tag))
        {
            query = query.Where(x => x.Tags != null && x.Tags.Contains(tag));
        }
        var items = await query
            .OrderByDescending(x => x.RecordedDate).ThenByDescending(x => x.Id)
            .Select(x => new { x.Id, x.Title, x.Tags, x.RecordedDate })
            .ToListAsync();
        return items.ConvertAll(x => new ContentListItem(
            x.Id, x.Title, $"{x.RecordedDate:yyyy-MM-dd}" + (x.Tags is null ? "" : "｜" + x.Tags), 0, null));
    }

    public override Task<ExperienceNote?> FindAsync(int id) =>
        Db.ExperienceNotes.SingleOrDefaultAsync(x => x.Id == id);

    protected override ExperienceNote NewEntity() => new() { Title = "", Content = "" };

    protected override NoteForm ToForm(ExperienceNote entity) => new()
    {
        Title = entity.Title,
        RecordedDate = entity.RecordedDate,
        Content = entity.Content,
        Tags = entity.Tags,
        ProjectId = entity.ProjectId,
    };

    protected override void Apply(NoteForm form, ExperienceNote entity)
    {
        entity.Title = form.Title;
        entity.RecordedDate = form.RecordedDate!.Value;
        entity.Content = form.Content;
        entity.Tags = form.Tags;
        entity.ProjectId = form.ProjectId;
    }

    public override async Task LoadOptionsAsync(NoteForm form) => form.ProjectOptions = await ProjectOptionsAsync();
}
