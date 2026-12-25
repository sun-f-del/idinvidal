using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace idinvidal.Server.Data.Configurations;

public class ExperienceConfiguration : IEntityTypeConfiguration<Experience>
{
    public void Configure(EntityTypeBuilder<Experience> builder)
    {
        builder.ToTable("Experience", t => t.HasCheckConstraint("CK_Experience_Dates", "[EndDate] IS NULL OR [EndDate] >= [StartDate]"));
        builder.Property(x => x.CompanyName).HasMaxLength(100);
        builder.Property(x => x.DisplayName).HasMaxLength(100);
        builder.Property(x => x.JobTitle).HasMaxLength(100);
        builder.Property(x => x.Summary).HasMaxLength(1000);
        builder.HasMany(x => x.Achievements).WithOne(x => x.Experience).HasForeignKey(x => x.ExperienceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Projects).WithOne(x => x.Experience).HasForeignKey(x => x.ExperienceId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ExperienceAchievementConfiguration : IEntityTypeConfiguration<ExperienceAchievement>
{
    public void Configure(EntityTypeBuilder<ExperienceAchievement> builder)
    {
        builder.ToTable("ExperienceAchievement");
        builder.Property(x => x.Description).HasMaxLength(500);
    }
}
