using idinvidal.Server.Publishing;

namespace idinvidal.Server.Areas.Admin.Models;

/// <summary>某類內容中尚未公開的筆數。</summary>
public record DraftCount(string Controller, string Label, int Count);

public record OverviewModel(
    bool HasProfile, int UnreadMessages, int FailedMails, List<DraftCount> Drafts, List<PublishIssue> Issues,
    Completeness Completeness);

public record AdminMenuModel(int UnreadMessages);
