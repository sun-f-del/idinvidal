using idinvidal.Server.Data.PublicViews;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Data;

/// <summary>
/// 公開 API 使用。只對應 pub schema 的 View，並以唯讀帳號連線，
/// 即使程式寫錯也讀不到未公開的資料。View 由 AppDbContext 的 Migration 建立。
/// </summary>
public class PublicDbContext(DbContextOptions<PublicDbContext> options) : DbContext(options)
{
    private const string Schema = "pub";

    public DbSet<PublicProfile> Profiles => Set<PublicProfile>();
    public DbSet<PublicProfileHighlight> ProfileHighlights => Set<PublicProfileHighlight>();
    public DbSet<PublicExperience> Experiences => Set<PublicExperience>();
    public DbSet<PublicExperienceAchievement> ExperienceAchievements => Set<PublicExperienceAchievement>();
    public DbSet<PublicProject> Projects => Set<PublicProject>();
    public DbSet<PublicSkill> Skills => Set<PublicSkill>();
    public DbSet<PublicProjectSkill> ProjectSkills => Set<PublicProjectSkill>();
    public DbSet<PublicEducation> Educations => Set<PublicEducation>();
    public DbSet<PublicCertification> Certifications => Set<PublicCertification>();
    public DbSet<PublicLanguageSkill> LanguageSkills => Set<PublicLanguageSkill>();
    public DbSet<PublicProjectDocument> ProjectDocuments => Set<PublicProjectDocument>();
    public DbSet<PublicImprovementRecord> ImprovementRecords => Set<PublicImprovementRecord>();
    public DbSet<PublicJobLink> JobLinks => Set<PublicJobLink>();
    public DbSet<PublicJobLinkProject> JobLinkProjects => Set<PublicJobLinkProject>();
    public DbSet<PublicQualityCheck> QualityChecks => Set<PublicQualityCheck>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PublicProfile>().HasNoKey().ToView("Profile", Schema);
        modelBuilder.Entity<PublicProfileHighlight>().HasNoKey().ToView("ProfileHighlight", Schema);
        modelBuilder.Entity<PublicExperience>().HasNoKey().ToView("Experience", Schema);
        modelBuilder.Entity<PublicExperienceAchievement>().HasNoKey().ToView("ExperienceAchievement", Schema);
        modelBuilder.Entity<PublicProject>().HasNoKey().ToView("Project", Schema);
        modelBuilder.Entity<PublicSkill>().HasNoKey().ToView("Skill", Schema);
        modelBuilder.Entity<PublicProjectSkill>().HasNoKey().ToView("ProjectSkill", Schema);
        modelBuilder.Entity<PublicEducation>().HasNoKey().ToView("Education", Schema);
        modelBuilder.Entity<PublicCertification>().HasNoKey().ToView("Certification", Schema);
        modelBuilder.Entity<PublicLanguageSkill>().HasNoKey().ToView("LanguageSkill", Schema);
        modelBuilder.Entity<PublicProjectDocument>().HasNoKey().ToView("ProjectDocument", Schema);
        modelBuilder.Entity<PublicImprovementRecord>().HasNoKey().ToView("ImprovementRecord", Schema);
        modelBuilder.Entity<PublicJobLink>().HasNoKey().ToView("JobLink", Schema);
        modelBuilder.Entity<PublicJobLinkProject>().HasNoKey().ToView("JobLinkProject", Schema);
        modelBuilder.Entity<PublicQualityCheck>().HasNoKey().ToView("QualityCheck", Schema);
    }
}
