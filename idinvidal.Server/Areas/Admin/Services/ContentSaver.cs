using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Publishing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Services;

/// <param name="Field">對應的表單欄位，空字串代表整張表單。</param>
public record SaveError(string Field, string Message);

/// <param name="NeedsConfirm">疑似含有不公開的資料，確認後可以再次儲存。</param>
public record SaveResult(IReadOnlyList<SaveError> Errors, bool NeedsConfirm = false)
{
    public static readonly SaveResult Success = new([]);

    public bool Succeeded => Errors.Count == 0;

    public static SaveResult Fail(string field, string message) => new([new(field, message)]);
}

/// <summary>所有內容共用的儲存規則：公開前檢查，並將可預期的資料庫錯誤轉為訊息。</summary>
public class ContentSaver(AppDbContext db, PublishChecker checker)
{
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;
    private const int ForeignKeyViolation = 547;

    /// <param name="confirmed">已確認疑似不公開的資料可以公開。</param>
    /// <param name="uniqueField">有唯一限制的欄位，用來標示重複錯誤。</param>
    public async Task<SaveResult> SaveAsync(EntityBase entity, bool confirmed, string uniqueField = "")
    {
        if (!confirmed && PublishChecker.IsPublic(entity) && await FindLeaksAsync(entity) is { Succeeded: false } leaks)
        {
            return leaks;
        }
        return await CommitAsync(uniqueField);
    }

    public async Task<SaveResult> FindLeaksAsync(EntityBase entity) =>
        new((await checker.FindLeaksAsync(entity)).ConvertAll(x => new SaveError("", x)), NeedsConfirm: true);

    /// <summary>儲存變更，不檢查公開內容。</summary>
    public async Task<SaveResult> CommitAsync(string uniqueField = "")
    {
        try
        {
            await db.SaveChangesAsync();
            return SaveResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return SaveResult.Fail("", "這筆資料已在其他視窗被修改或刪除。請重新開啟此頁，再修改一次。");
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException
                                          { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            return SaveResult.Fail(uniqueField, "已有相同的資料，請換一個。");
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: ForeignKeyViolation })
        {
            return SaveResult.Fail("", "這筆資料仍被其他資料使用，或選擇的項目已不存在。");
        }
    }
}
