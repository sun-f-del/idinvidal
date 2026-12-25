using System.ComponentModel.DataAnnotations;
using idinvidal.Server.Contact;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace idinvidal.Server.Controllers.Api;

public class ContactRequest
{
    [Required(ErrorMessage = "請輸入姓名"), StringLength(100, ErrorMessage = "姓名最多 100 個字")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "請輸入 Email"), EmailAddress(ErrorMessage = "Email 格式不正確"), StringLength(254, ErrorMessage = "Email 過長")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "請輸入訊息"), StringLength(4000, ErrorMessage = "訊息最多 4000 個字")]
    public string Message { get; set; } = "";

    /// <summary>誘捕欄位，畫面上看不到。有內容代表是自動程式。</summary>
    public string? Website { get; set; }
}

[ApiController]
[Route("api/contact")]
public class ContactController(AppDbContext db, ContactSignal signal, ILogger<ContactController> logger) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting(AdminSecurity.ContactRateLimit)]
    [RequestSizeLimit(64 * 1024)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Post(ContactRequest request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(request.Website))
        {
            // 回應與成功相同，不讓自動程式察覺
            logger.LogInformation("已忽略疑似垃圾訊息");
            return NoContent();
        }

        db.Add(new ContactMessage
        {
            Name = request.Name.Trim(),
            Email = request.Email.Trim(),
            Message = request.Message.Trim(),
            NextAttemptAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(cancellationToken);
        signal.Notify();
        return NoContent();
    }
}
