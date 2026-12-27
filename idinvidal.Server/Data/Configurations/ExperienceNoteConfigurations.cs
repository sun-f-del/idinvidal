using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace idinvidal.Server.Data.Configurations;

public class ExperienceNoteConfiguration : IEntityTypeConfiguration<ExperienceNote>
{
    public void Configure(EntityTypeBuilder<ExperienceNote> builder)
    {
        builder.ToTable("ExperienceNote");
        builder.Property(x => x.Title).HasMaxLength(100);
        builder.Property(x => x.Content).HasMaxLength(2000);
        builder.Property(x => x.Tags).HasMaxLength(200);
        builder.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.SetNull);
    }
}
