using idinvidal.Server.Auditing;
using idinvidal.Server.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace idinvidal.Server.Data;

/// <summary>
/// 後台使用，可讀寫所有資料，並自動留下操作紀錄。公開 API 一律使用 <see cref="PublicDbContext"/>。
/// ExecuteUpdate 與 ExecuteDelete 不會留下紀錄，不可用於管理者的內容異動。
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options, CurrentUser? currentUser = null)
    : IdentityUserContext<IdentityUser>(options)
{
    public DbSet<Profile> Profiles => Set<Profile>();
    public DbSet<ProfileHighlight> ProfileHighlights => Set<ProfileHighlight>();
    public DbSet<Experience> Experiences => Set<Experience>();
    public DbSet<ExperienceAchievement> ExperienceAchievements => Set<ExperienceAchievement>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectSkill> ProjectSkills => Set<ProjectSkill>();
    public DbSet<SkillCategory> SkillCategories => Set<SkillCategory>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<Education> Educations => Set<Education>();
    public DbSet<Certification> Certifications => Set<Certification>();
    public DbSet<LanguageSkill> LanguageSkills => Set<LanguageSkill>();
    public DbSet<ProjectDocument> ProjectDocuments => Set<ProjectDocument>();
    public DbSet<ImprovementRecord> ImprovementRecords => Set<ImprovementRecord>();
    public DbSet<ExperienceNote> ExperienceNotes => Set<ExperienceNote>();
    public DbSet<JobLink> JobLinks => Set<JobLink>();
    public DbSet<JobLinkProject> JobLinkProjects => Set<JobLinkProject>();
    public DbSet<QualityCheck> QualityChecks => Set<QualityCheck>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ContentDraft> ContentDrafts => Set<ContentDraft>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>().HavePrecision(0);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 登入資料放在獨立的 schema，與履歷內容分開
        modelBuilder.Entity<IdentityUser>().ToTable("User", "auth");
        modelBuilder.Entity<IdentityUserClaim<string>>().ToTable("UserClaim", "auth");
        modelBuilder.Entity<IdentityUserLogin<string>>().ToTable("UserLogin", "auth");
        modelBuilder.Entity<IdentityUserToken<string>>().ToTable("UserToken", "auth");

        // 自動套用此組件內所有 IEntityTypeConfiguration<T> 設定
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(EntityBase).IsAssignableFrom(t.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType).Property(nameof(EntityBase.RowVersion)).IsRowVersion();
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new NotSupportedException("請使用 SaveChangesAsync，才會留下操作紀錄。");

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        SetTimestamps();
        var audit = new AuditWriter(this);
        if (!audit.HasAuditableChanges())
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        // 內容與操作紀錄在同一個交易，兩者一起成功或一起取消。
        // 交易完成後才接受變更，連線中斷重試時才能重新執行。
        var count = await Database.CreateExecutionStrategy().ExecuteAsync(async token =>
        {
            await using var transaction = await Database.BeginTransactionAsync(token);
            var saved = await base.SaveChangesAsync(acceptAllChangesOnSuccess: false, token);
            await audit.WriteAsync(currentUser?.Name ?? CurrentUser.System, token);
            await transaction.CommitAsync(token);
            return saved;
        }, cancellationToken);
        if (acceptAllChangesOnSuccess)
        {
            ChangeTracker.AcceptAllChanges();
        }
        return count;
    }

    private void SetTimestamps()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<EntityBase>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Property(x => x.CreatedAt).IsModified = false;
            }
        }
    }

    /// <summary>datetime2 不保存時區，讀出時標記為 UTC，輸出 JSON 才會帶 Z。</summary>
    private sealed class UtcDateTimeConverter()
        : ValueConverter<DateTime, DateTime>(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
