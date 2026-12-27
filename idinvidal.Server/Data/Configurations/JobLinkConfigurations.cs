using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace idinvidal.Server.Data.Configurations;

public class JobLinkConfiguration : IEntityTypeConfiguration<JobLink>
{
    public void Configure(EntityTypeBuilder<JobLink> builder)
    {
        builder.ToTable("JobLink");
        builder.Property(x => x.Slug).HasMaxLength(100).IsUnicode(false);
        builder.HasIndex(x => x.Slug).IsUnique();
        builder.Property(x => x.Label).HasMaxLength(100);
        builder.Property(x => x.HeadlineOverride).HasMaxLength(100);
    }
}

public class JobLinkProjectConfiguration : IEntityTypeConfiguration<JobLinkProject>
{
    public void Configure(EntityTypeBuilder<JobLinkProject> builder)
    {
        builder.ToTable("JobLinkProject");
        builder.HasKey(x => new { x.JobLinkId, x.ProjectId });
        builder.HasOne(x => x.JobLink).WithMany(x => x.Projects).HasForeignKey(x => x.JobLinkId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
    }
}
