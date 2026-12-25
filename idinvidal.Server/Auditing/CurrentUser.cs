namespace idinvidal.Server.Auditing;

/// <summary>目前登入的管理者，沒有登入時（例如指令或背景工作）為「系統」。</summary>
public class CurrentUser(IHttpContextAccessor accessor)
{
    public const string System = "系統";

    public string Name => accessor.HttpContext?.User.Identity?.Name ?? System;
}
