using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Contact;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

public class MessagesController(AppDbContext db, ContentSaver saver, ContactSignal signal, IMailSender sender) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewData["MailConfigured"] = sender.IsConfigured;
        return View(await db.ContactMessages.AsNoTracking().OrderByDescending(x => x.Id).Take(200).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Detail(int id)
    {
        await db.ContactMessages.Where(x => x.Id == id && !x.IsRead)
            .ExecuteUpdateAsync(x => x.SetProperty(m => m.IsRead, true));
        return await db.ContactMessages.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id) is { } message
            ? View(message)
            : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Resend(int id)
    {
        await db.ContactMessages.Where(x => x.Id == id).ExecuteUpdateAsync(x => x
            .SetProperty(m => m.MailStatus, MailStatus.Pending)
            .SetProperty(m => m.MailAttempts, 0)
            .SetProperty(m => m.NextAttemptAt, DateTime.UtcNow));
        signal.Notify();
        TempData["Message"] = "已重新排入寄送";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        if (await db.ContactMessages.SingleOrDefaultAsync(x => x.Id == id) is { } message)
        {
            db.Remove(message);
            if (!(await saver.CommitAsync()).Succeeded)
            {
                TempData["Error"] = "這則訊息正在寄送通知信，請稍後再刪除一次。";
                return RedirectToAction(nameof(Index));
            }
        }
        TempData["Message"] = "已刪除";
        return RedirectToAction(nameof(Index));
    }
}
