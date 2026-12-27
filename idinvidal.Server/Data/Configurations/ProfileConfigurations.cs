using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace idinvidal.Server.Data.Configurations;

public class ProfileConfiguration : IEntityTypeConfiguration<Profile>
{
    public void Configure(EntityTypeBuilder<Profile> builder)
    {
        builder.ToTable("Profile", t => t.HasCheckConstraint("CK_Profile_Singleton", $"[Id] = {Profile.SingletonId}"));
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.FullName).HasMaxLength(50);
        builder.Property(x => x.Headline).HasMaxLength(100);
        builder.Property(x => x.Summary).HasMaxLength(1000);
        builder.Property(x => x.Story).HasMaxLength(2000);
        builder.Property(x => x.Keywords).HasMaxLength(300);
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.Property(x => x.Phone).HasMaxLength(30);
        builder.Property(x => x.Location).HasMaxLength(50);
        builder.Property(x => x.GitHubUrl).HasMaxLength(300);
        builder.Property(x => x.LinkedInUrl).HasMaxLength(300);
    }
}

public class ProfileHighlightConfiguration : IEntityTypeConfiguration<ProfileHighlight>
{
    public void Configure(EntityTypeBuilder<ProfileHighlight> builder)
    {
        builder.ToTable("ProfileHighlight", t => t.HasCheckConstraint("CK_ProfileHighlight_Type", "[Type] IN (1, 2, 3)"));
        builder.Property(x => x.Title).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
    }
}
