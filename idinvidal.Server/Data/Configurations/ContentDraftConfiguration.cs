using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace idinvidal.Server.Data.Configurations;

public class ContentDraftConfiguration : IEntityTypeConfiguration<ContentDraft>
{
    public void Configure(EntityTypeBuilder<ContentDraft> builder)
    {
        builder.ToTable("ContentDraft", t =>
        {
            t.HasCheckConstraint("CK_ContentDraft_Content", "ISJSON([Content]) = 1");
            // 修改既有資料時必須記錄版本，新資料則沒有版本
            t.HasCheckConstraint("CK_ContentDraft_BaseRowVersion",
                "([EntityId] IS NULL AND [BaseRowVersion] IS NULL) OR ([EntityId] IS NOT NULL AND [BaseRowVersion] IS NOT NULL)");
        });
        builder.Property(x => x.EntityType).HasMaxLength(50).IsUnicode(false);
        builder.Property(x => x.BaseRowVersion).HasColumnType("binary(8)");
        // 每筆既有資料只有一份草稿；新資料可以有多份
        builder.HasIndex(x => new { x.EntityType, x.EntityId }).IsUnique().HasFilter("[EntityId] IS NOT NULL");
    }
}
