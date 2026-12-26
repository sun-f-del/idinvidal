namespace idinvidal.Server.Areas.Admin.Services;

public static class ContentServiceRegistration
{
    public static IServiceCollection AddContentServices(this IServiceCollection services) => services
        .AddScoped<ContentSaver>()
        .AddScoped<ProfileService>()
        .AddScoped<CertificationService>()
        .AddScoped<DocumentService>()
        .AddScoped<EducationService>()
        .AddScoped<ExperienceService>()
        .AddScoped<HighlightService>()
        .AddScoped<ImprovementService>()
        .AddScoped<LanguageService>()
        .AddScoped<ProjectService>()
        .AddScoped<SkillCategoryService>()
        .AddScoped<SkillService>();
}
