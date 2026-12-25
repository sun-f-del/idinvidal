using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace idinvidal.Server.Data.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public const int TitleMaxLength = 200;

    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLog", t => t.HasCheckConstraint("CK_AuditLog_Action", "[Action] IN (1, 2, 3)"));
        builder.Property(x => x.Actor).HasMaxLength(256);
        builder.Property(x => x.EntityType).HasMaxLength(50).IsUnicode(false);
        builder.Property(x => x.Title).HasMaxLength(TitleMaxLength);
        builder.HasIndex(x => new { x.EntityType, x.EntityId });
    }
}
