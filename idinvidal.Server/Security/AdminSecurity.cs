using System.Security.Claims;
using System.Threading.RateLimiting;
using idinvidal.Server.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;

namespace idinvidal.Server.Security;

/// <summary>後台登入相關設定：Identity、MFA 政策、Cookie 與登入限流。</summary>
public static class AdminSecurity
{
    /// <summary>必須以 MFA 登入才能使用後台。</summary>
    public const string MfaPolicy = "AdminMfa";

    /// <summary>可管理帳號。只有一位，由 set-admin 指令建立。</summary>
    public const string OwnerPolicy = "AdminOwner";

    /// <summary>存在 auth.UserClaim，登入時載入。</summary>
    public static readonly Claim Owner = new("idinvidal.role", "owner");

    /// <summary>仍在使用管理者給的臨時密碼。</summary>
    public static readonly Claim TemporaryPassword = new("idinvidal.temporary-password", "true");

    public const string LoginRateLimit = "login";
    public const string ContactRateLimit = "contact";
    public const string PdfRateLimit = "pdf";

    public const string MfaClaimType = "amr";
    public const string MfaClaimValue = "mfa";

    public static bool HasMfa(this ClaimsPrincipal user) => user.HasClaim(MfaClaimType, MfaClaimValue);

    public static bool IsOwner(this ClaimsPrincipal user) => user.HasClaim(IsOwnerClaim);

    public static bool HasTemporaryPassword(this ClaimsPrincipal user) => user.HasClaim(x => x.Type == TemporaryPassword.Type);

    public static bool IsOwnerClaim(Claim claim) => claim.Type == Owner.Type && claim.Value == Owner.Value;

    /// <summary>停用以永久鎖定表示，與密碼錯誤造成的 15 分鐘鎖定區分。</summary>
    public static bool IsDisabled(this IdentityUser user) => user.LockoutEnd > DateTimeOffset.UtcNow.AddYears(100);

    public static IServiceCollection AddAdminSecurity(this IServiceCollection services, bool isDevelopment)
    {
        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();

        services.AddIdentityCore<IdentityUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // 以長度為主，不強制混用字元類型
                options.Password.RequiredLength = 12;
                options.Password.RequiredUniqueChars = 5;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        services.AddScoped<AccountService>();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/admin/account/login";
            // 已登入但尚未完成 MFA 時，導向 MFA 設定頁
            options.AccessDeniedPath = "/admin/account/setupmfa";
            options.ExpireTimeSpan = TimeSpan.FromHours(2);
            options.SlidingExpiration = true;
            options.Cookie.Name = "idinvidal.admin";
            options.Cookie.SecurePolicy = isDevelopment ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        });

        services.Configure<SecurityStampValidatorOptions>(options =>
        {
            // 停用帳號或重設密碼後，已登入的畫面最多在這段時間內失效
            options.ValidationInterval = TimeSpan.FromMinutes(1);
            // 定期重新驗證時 Identity 會重建身分，需保留 MFA 標記，否則會被要求重新登入
            options.OnRefreshingPrincipal = context =>
            {
                if (context.CurrentPrincipal?.HasMfa() == true && context.NewPrincipal?.HasMfa() == false)
                {
                    ((ClaimsIdentity)context.NewPrincipal.Identity!).AddClaim(new Claim(MfaClaimType, MfaClaimValue));
                }
                return Task.CompletedTask;
            };
        });

        services.AddAuthorizationBuilder()
            .AddPolicy(MfaPolicy, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(MfaClaimType, MfaClaimValue))
            .AddPolicy(OwnerPolicy, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(MfaClaimType, MfaClaimValue)
                .RequireAssertion(context => context.User.IsOwner()));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.HttpContext.Request.Path.StartsWithSegments("/api"))
                {
                    return; // 由 API 的錯誤處理輸出 ProblemDetails
                }
                context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                await context.HttpContext.Response.WriteAsync("嘗試次數過多，請一分鐘後再試。", cancellationToken);
            };
            options.AddPolicy(LoginRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
            options.AddPolicy(ContactRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
            options.AddPolicy(PdfRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
        });

        return services;
    }
}
