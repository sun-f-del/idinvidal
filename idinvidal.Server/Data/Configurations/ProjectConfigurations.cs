using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace idinvidal.Server.Data.Configurations;

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Project", t => t.HasCheckConstraint("CK_Project_Dates", "[EndDate] IS NULL OR [EndDate] >= [StartDate]"));
        builder.Property(x => x.Slug).HasMaxLength(100).IsUnicode(false);
        builder.HasIndex(x => x.Slug).IsUnique();
        builder.Property(x => x.Title).HasMaxLength(100);
        builder.Property(x => x.ClientName).HasMaxLength(100);
        builder.Property(x => x.Role).HasMaxLength(100);
        builder.Property(x => x.Summary).HasMaxLength(300);
        builder.Property(x => x.Problem).HasMaxLength(2000);
        builder.Property(x => x.Solution).HasMaxLength(2000);
        builder.Property(x => x.Result).HasMaxLength(2000);
        builder.Property(x => x.Reflection).HasMaxLength(2000);
        builder.Property(x => x.RepoUrl).HasMaxLength(300);
        builder.Property(x => x.DemoUrl).HasMaxLength(300);
        builder.Property(x => x.VideoUrl).HasMaxLength(300);
    }
}

public class ProjectSkillConfiguration : IEntityTypeConfiguration<ProjectSkill>
{
    public void Configure(EntityTypeBuilder<ProjectSkill> builder)
    {
        builder.ToTable("ProjectSkill");
        builder.HasKey(x => new { x.ProjectId, x.SkillId });
        builder.Property(x => x.EvidenceNote).HasMaxLength(300);
        builder.HasOne(x => x.Project).WithMany(x => x.ProjectSkills).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Skill).WithMany(x => x.ProjectSkills).HasForeignKey(x => x.SkillId).OnDelete(DeleteBehavior.Restrict);
    }
}
