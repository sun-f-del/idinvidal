namespace idinvidal.Server.Data.Entities;

/// <summary>同一份經歷，依職缺調整首頁標題與精選專案順序；經歷事實不變，只調整呈現方式。</summary>
public class JobLink : EntityBase
{
    private readonly List<JobLinkProject> _projects = [];

    /// <summary>網址代稱，例如 backend-a，組成 /for/backend-a。</summary>
    public required string Slug { get; set; }

    /// <summary>後台用來辨識這個連結是給誰的，不會顯示在前台。</summary>
    public required string Label { get; set; }

    /// <summary>覆蓋首頁的定位一句話，不填則顯示原本的。</summary>
    public string? HeadlineOverride { get; set; }

    public IReadOnlyList<JobLinkProject> Projects => _projects;

    /// <summary>更換要突顯的專案與順序，重複的以第一筆為準。必須先載入 Projects。</summary>
    public void SetProjects(IEnumerable<int> projectIdsInOrder)
    {
        var ids = projectIdsInOrder.Distinct().ToList();
        _projects.RemoveAll(x => !ids.Contains(x.ProjectId));
        for (var i = 0; i < ids.Count; i++)
        {
            var link = _projects.Find(x => x.ProjectId == ids[i]);
            if (link is null)
            {
                link = new JobLinkProject { ProjectId = ids[i] };
                _projects.Add(link);
            }
            link.SortOrder = i;
        }
    }
}

/// <summary>某個職缺連結要突顯的專案與顯示順序。</summary>
public class JobLinkProject
{
    public int JobLinkId { get; set; }
    public JobLink JobLink { get; set; } = null!;

    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public int SortOrder { get; set; }
}
