using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace idinvidal.Server.Data.Configurations;

public class EducationConfiguration : IEntityTypeConfiguration<Education>
{
    public void Configure(EntityTypeBuilder<Education> builder)
    {
        builder.ToTable("Education", t => t.HasCheckConstraint("CK_Education_Dates", "[EndDate] IS NULL OR [EndDate] >= [StartDate]"));
        builder.Property(x => x.School).HasMaxLength(100);
        builder.Property(x => x.Major).HasMaxLength(100);
        builder.Property(x => x.Degree).HasMaxLength(50);
    }
}

public class CertificationConfiguration : IEntityTypeConfiguration<Certification>
{
    public void Configure(EntityTypeBuilder<Certification> builder)
    {
        builder.ToTable("Certification", t => t.HasCheckConstraint("CK_Certification_Dates", "[ExpiryDate] IS NULL OR [ExpiryDate] >= [IssuedDate]"));
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.Issuer).HasMaxLength(100);
        builder.Property(x => x.CredentialUrl).HasMaxLength(300);
    }
}

public class LanguageSkillConfiguration : IEntityTypeConfiguration<LanguageSkill>
{
    public void Configure(EntityTypeBuilder<LanguageSkill> builder)
    {
        builder.ToTable("LanguageSkill");
        builder.Property(x => x.Name).HasMaxLength(50);
        builder.Property(x => x.Level).HasMaxLength(100);
        builder.HasIndex(x => x.Name).IsUnique();
    }
}
