using idinvidal.Server.Caching;
using idinvidal.Server.Data;
using idinvidal.Server.Pdf;
using idinvidal.Server.Security;
using idinvidal.Server.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var isSetAdmin = args.FirstOrDefault() == SetAdminCommand.Name;
if (isSetAdmin)
{
    // 避免記錄訊息混入輸入提示
    builder.Logging.ClearProviders();
}

// 後台 MVC（Areas/Admin）與公開 Web API（Controllers/Api）共用
builder.Services.AddControllersWithViews(options =>
{
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "請輸入內容");
    messages.SetValueMustBeANumberAccessor(name => $"{name}必須是數字");
    messages.SetAttemptedValueIsInvalidAccessor((value, name) => $"{name}的內容「{value}」不正確");
});
builder.Services.AddAdminSecurity(builder.Environment.IsDevelopment());

// 資料庫：後台用 DefaultConnection 讀寫，公開 API 用 PublicConnection 唯讀帳號
var defaultConnection = GetRequiredConnectionString("DefaultConnection");
var publicConnection = GetRequiredConnectionString("PublicConnection");
builder.Services.AddDbContext<AppDbContext>((services, options) => options
    .UseSqlServer(defaultConnection, sql => sql.EnableRetryOnFailure())
    .AddInterceptors(services.GetRequiredService<PublicCacheInvalidator>()));
builder.Services.AddDbContext<PublicDbContext>(options =>
    options.UseSqlServer(publicConnection, sql => sql.EnableRetryOnFailure()));

// 公開 API 快取：後台儲存時立即清除，到期時間只是最後防線
builder.Services.AddSingleton<PublicCacheInvalidator>();
builder.Services.AddOutputCache(options =>
    options.AddPolicy(PublicCache.Policy, policy => policy
        .Expire(TimeSpan.FromMinutes(5))
        .SetVaryByHeader("Origin")
        .Tag(PublicCache.Tag)));

builder.Services.AddScoped<IPublicContentService, PublicContentService>();
builder.Services.AddScoped<CvPdfService>();
CvDocument.Initialize();

// API 錯誤格式、文件、健康檢查
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>()
    .AddDbContextCheck<PublicDbContext>();

// 允許 Angular 前端跨網域呼叫，網址在 Cors:AllowedOrigins 設定
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

if (isSetAdmin)
{
    return await SetAdminCommand.RunAsync(app.Services);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseCors();

// /api 的錯誤一律回傳 ProblemDetails JSON，後台 MVC 維持 HTML 錯誤頁。
// 必須放在 UseCors 之後，前端才讀得到錯誤內容。
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api"),
    api =>
    {
        api.UseExceptionHandler();
        api.UseStatusCodePages();
    });

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseOutputCache();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "idinvidal API"));
}

app.MapHealthChecks("/health");

// 屬性路由：/api/* 與 /error
app.MapControllers();

app.MapAreaControllerRoute(
    name: "admin",
    areaName: "Admin",
    pattern: "admin/{controller=Home}/{action=Index}/{id?}");

app.Run();
return 0;

string GetRequiredConnectionString(string name) =>
    builder.Configuration.GetConnectionString(name)
    ?? throw new InvalidOperationException($"找不到連線字串 ConnectionStrings:{name}，設定方式請見 README。");
