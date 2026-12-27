using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Configurations;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace idinvidal.Server.Auditing;

/// <summary>單一欄位的異動，值為操作當時顯示的文字。</summary>
public record AuditChange(string Field, string? Old, string? New)
{
    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Serialize(List<AuditChange> changes) => JsonSerializer.Serialize(changes, Options);

    public static List<AuditChange> Parse(string json) => JsonSerializer.Deserialize<List<AuditChange>>(json, Options) ?? [];
}

/// <summary>依 DbContext 追蹤到的異動產生操作紀錄。</summary>
public class AuditWriter(AppDbContext db)
{
    public bool HasAuditableChanges() => db.ChangeTracker.Entries().Any(x =>
        x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
        && x.Entity switch
        {
            ExperienceAchievement or ProjectSkill => true,
            ContactMessage => x.State == EntityState.Deleted,
            _ => AuditCatalog.Types.ContainsKey(x.Metadata.ClrType),
        });

    /// <summary>在資料寫入後、AcceptAllChanges 之前呼叫：此時已有新資料的編號，也還保留修改前的值。</summary>
    public async Task WriteAsync(string actor, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        foreach (var entry in db.ChangeTracker.Entries<EntityBase>().ToList())
        {
            if (!AuditCatalog.Types.TryGetValue(entry.Metadata.ClrType, out var type)
                || entry.Entity is ContactMessage && entry.State != EntityState.Deleted)
            {
                continue;
            }

            var changes = new List<AuditChange>();
            foreach (var field in type.Fields)
            {
                var (before, after) = await GetValuesAsync(entry, field, cancellationToken);
                before = entry.State == EntityState.Added ? null : before;
                after = entry.State == EntityState.Deleted ? null : after;
                if (before != after)
                {
                    changes.Add(new AuditChange(field.Name, before, after));
                }
            }

            var action = entry.State switch
            {
                EntityState.Added => AuditAction.Created,
                EntityState.Deleted => AuditAction.Deleted,
                _ => AuditAction.Updated,
            };
            if (action == AuditAction.Updated && changes.Count == 0)
            {
                continue; // 按了儲存但沒有改內容
            }

            var title = entry.Entity is ContactMessage ? $"編號 {IdOf(entry)}" : (string)entry.Property(type.TitleField).CurrentValue!;
            title = title.Length > AuditLogConfiguration.TitleMaxLength ? title[..AuditLogConfiguration.TitleMaxLength] : title;
            // 直接寫入，因為此時其他異動仍在追蹤中，再次 SaveChanges 會重複儲存
            await db.Database.ExecuteSqlAsync(
                $"""
                 INSERT dbo.AuditLog (OccurredAt, Actor, Action, EntityType, EntityId, Title, Changes)
                 VALUES ({now}, {actor}, {(byte)action}, {entry.Metadata.ClrType.Name}, {IdOf(entry)}, {title}, {AuditChange.Serialize(changes)})
                 """, cancellationToken);
        }
    }

    /// <summary>新資料的編號在 AcceptAllChanges 之後才會寫回實體，因此必須從 entry 讀取。</summary>
    private static int IdOf(EntityEntry<EntityBase> entry) => entry.Property(x => x.Id).CurrentValue;

    private async Task<(string? Before, string? After)> GetValuesAsync(
        EntityEntry<EntityBase> entry, AuditField field, CancellationToken cancellationToken)
    {
        switch (field.Name)
        {
            case AuditCatalog.AchievementsField:
                return Compare<ExperienceAchievement>(x => x.ExperienceId == IdOf(entry),
                    items => items.OrderBy(x => x.SortOrder).ThenBy(x => x.Id).Select(x => x.Description));

            case AuditCatalog.SkillsField:
                var names = await db.Skills.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
                return Compare<ProjectSkill>(x => x.ProjectId == IdOf(entry),
                    items => items.Select(x => names.GetValueOrDefault(x.SkillId, $"編號 {x.SkillId}")
                        + (x.EvidenceNote is null ? "" : $"：{x.EvidenceNote}")).Order());

            case AuditCatalog.JobLinkProjectsField:
                var titles = await db.Projects.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Title, cancellationToken);
                return Compare<JobLinkProject>(x => x.JobLinkId == IdOf(entry),
                    items => items.OrderBy(x => x.SortOrder).Select(x => titles.GetValueOrDefault(x.ProjectId, $"編號 {x.ProjectId}")));
        }

        var property = entry.Property(field.Name);
        if (field.Reference is null)
        {
            return (Format(property.OriginalValue), Format(property.CurrentValue));
        }
        var before = await NameOfAsync(field.Reference, (int?)property.OriginalValue, cancellationToken);
        return Equals(property.OriginalValue, property.CurrentValue)
            ? (before, before)
            : (before, await NameOfAsync(field.Reference, (int?)property.CurrentValue, cancellationToken));
    }

    /// <summary>比較附屬資料修改前後的完整清單，每行一項。</summary>
    private (string? Before, string? After) Compare<T>(Func<T, bool> belongs, Func<IEnumerable<T>, IEnumerable<string>> format)
        where T : class
    {
        var entries = db.ChangeTracker.Entries<T>().ToList();
        return (
            Join(entries.Where(x => x.State != EntityState.Added).Select(x => (T)x.OriginalValues.ToObject())),
            Join(entries.Where(x => x.State != EntityState.Deleted).Select(x => (T)x.CurrentValues.ToObject())));

        string? Join(IEnumerable<T> items) =>
            string.Join('\n', format(items.Where(belongs))) is { Length: > 0 } text ? text : null;
    }

    private async Task<string?> NameOfAsync(Type type, int? id, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            return null;
        }
        IQueryable<string> query = type.Name switch
        {
            nameof(Project) => db.Projects.Where(x => x.Id == id).Select(x => x.Title),
            nameof(Experience) => db.Experiences.Where(x => x.Id == id).Select(x => x.CompanyName + "｜" + x.JobTitle),
            nameof(SkillCategory) => db.SkillCategories.Where(x => x.Id == id).Select(x => x.Name),
            _ => throw new NotSupportedException($"尚未支援 {type.Name} 的名稱"),
        };
        return await query.SingleOrDefaultAsync(cancellationToken) ?? $"編號 {id}";
    }

    private static string? Format(object? value) => value switch
    {
        null => null,
        bool b => b ? "是" : "否",
        DateOnly date => date.ToString("yyyy-MM-dd"),
        Enum e => DisplayName(e),
        _ => value.ToString(),
    };

    public static string DisplayName(Enum value) =>
        value.GetType().GetField(value.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();
}
