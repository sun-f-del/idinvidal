using System.Net;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Publishing;

public record LinkIssue(string EntityType, int EntityId, string Title, string Field, string Url, string Problem);

/// <summary>
/// 檢查履歷裡填寫的外部連結是否還能打開（GitHub/LinkedIn、專案的原始碼/展示網站/操作影片、證照查證連結）。
/// 只在後台手動觸發，不放進總覽頁自動執行，避免每次開啟後台都要等外部網站回應。
/// </summary>
public class LinkChecker(AppDbContext db, IHttpClientFactory httpClientFactory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(8);

    public async Task<List<LinkIssue>> CheckAsync(CancellationToken cancellationToken = default)
    {
        List<(string EntityType, int EntityId, string Title, string Field, string? Url)> candidates = [];

        if (await db.Profiles.AsNoTracking().SingleOrDefaultAsync(cancellationToken) is { } profile)
        {
            candidates.Add((nameof(Profile), profile.Id, profile.FullName, "GitHub", profile.GitHubUrl));
            candidates.Add((nameof(Profile), profile.Id, profile.FullName, "LinkedIn", profile.LinkedInUrl));
        }

        var projects = await db.Projects.AsNoTracking().ToListAsync(cancellationToken);
        foreach (var project in projects)
        {
            candidates.Add((nameof(Project), project.Id, project.Title, "原始碼", project.RepoUrl));
            candidates.Add((nameof(Project), project.Id, project.Title, "展示網站", project.DemoUrl));
            candidates.Add((nameof(Project), project.Id, project.Title, "操作影片", project.VideoUrl));
        }

        var certifications = await db.Certifications.AsNoTracking().ToListAsync(cancellationToken);
        foreach (var certification in certifications)
        {
            candidates.Add((nameof(Certification), certification.Id, certification.Name, "查證連結", certification.CredentialUrl));
        }

        var client = httpClientFactory.CreateClient(nameof(LinkChecker));
        var issues = new List<LinkIssue>();
        foreach (var (entityType, entityId, title, field, url) in candidates)
        {
            if (string.IsNullOrEmpty(url))
            {
                continue;
            }
            if (await FindProblemAsync(client, url, cancellationToken) is { } problem)
            {
                issues.Add(new LinkIssue(entityType, entityId, title, field, url, problem));
            }
        }
        return issues;
    }

    private static async Task<string?> FindProblemAsync(HttpClient client, string url, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
        {
            return "網址格式不正確";
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            // 先用 HEAD，省流量；有些網站不接受就改用 GET 再試一次
            var status = await SendAsync(client, HttpMethod.Head, uri, timeout.Token);
            if (status is HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented)
            {
                status = await SendAsync(client, HttpMethod.Get, uri, timeout.Token);
            }
            return (int)status is >= 200 and < 400 ? null : $"回應狀態碼 {(int)status}";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return "逾時沒有回應";
        }
        catch (HttpRequestException exception)
        {
            return exception.Message;
        }
    }

    private static async Task<HttpStatusCode> SendAsync(HttpClient client, HttpMethod method, Uri uri, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, uri);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        return response.StatusCode;
    }
}
