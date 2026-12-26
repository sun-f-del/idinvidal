using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace idinvidal.Server.Data.Configurations;

public class ProjectDocumentConfiguration : IEntityTypeConfiguration<ProjectDocument>
{
    public void Configure(EntityTypeBuilder<ProjectDocument> builder)
    {
        builder.ToTable("ProjectDocument", t => t.HasCheckConstraint("CK_ProjectDocument_Kind", "[Kind] IN (1, 2, 3, 4, 5)"));
        builder.Property(x => x.Title).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(100);
        builder.Property(x => x.FileName).HasMaxLength(200);
        builder.Property(x => x.StoredName).HasMaxLength(50).IsUnicode(false);
        builder.Property(x => x.ContentType).HasMaxLength(100).IsUnicode(false);
        // 刪除專案前必須先刪除文件，避免留下無主的檔案
        builder.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ImprovementRecordConfiguration : IEntityTypeConfiguration<ImprovementRecord>
{
    public void Configure(EntityTypeBuilder<ImprovementRecord> builder)
    {
        builder.ToTable("ImprovementRecord", t => t.HasCheckConstraint(
            "CK_ImprovementRecord_Publish", "[IsPublished] = 0 OR [Verification] IS NOT NULL"));
        builder.Property(x => x.Title).HasMaxLength(100);
        builder.Property(x => x.Problem).HasMaxLength(1000);
        builder.Property(x => x.Cause).HasMaxLength(1000);
        builder.Property(x => x.Action).HasMaxLength(1000);
        builder.Property(x => x.Verification).HasMaxLength(1000);
        builder.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ContactMessageConfiguration : IEntityTypeConfiguration<ContactMessage>
{
    public void Configure(EntityTypeBuilder<ContactMessage> builder)
    {
        builder.ToTable("ContactMessage", t => t.HasCheckConstraint("CK_ContactMessage_MailStatus", "[MailStatus] IN (0, 1, 2)"));
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.Property(x => x.Message).HasMaxLength(4000);
        // 寄信工作只查待寄的少數資料
        builder.HasIndex(x => x.NextAttemptAt).HasFilter("[MailStatus] = 0");
    }
}
