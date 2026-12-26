using System.Text.Json;
using Microsoft.Data.SqlClient;
using SqlPerfLab;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<LabDatabase>();
var app = builder.Build();

// 同時只執行一項，否則實驗會互相影響數據
var gate = new SemaphoreSlim(1, 1);
var resultsFile = Path.Combine(app.Environment.ContentRootPath, "results.json");
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };

app.UseDefaultFiles();
app.UseStaticFiles();

// 只在本機使用。要求自訂標頭，其他網站無法透過瀏覽器觸發
app.Use(async (context, next) =>
{
    if (HttpMethods.IsPost(context.Request.Method) && !context.Request.Headers.ContainsKey("X-Lab"))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    await next();
});

app.MapGet("/api/experiments", () => Experiments.All);
app.MapGet("/api/results", LoadResultsAsync);
app.MapGet("/api/status", (LabDatabase db) => GuardAsync(async () => Results.Ok(await db.GetStatusAsync())));

app.MapPost("/api/database/create", (LabDatabase db) => ExclusiveAsync(async () =>
{
    await db.CreateAsync();
    return Results.Ok(await db.GetStatusAsync());
}));

app.MapPost("/api/database/delete", (LabDatabase db) => ExclusiveAsync(async () =>
{
    await db.DeleteAsync();
    return Results.Ok(await db.GetStatusAsync());
}));

app.MapPost("/api/experiments/{id}/run", (string id, LabDatabase db) => ExclusiveAsync(async () =>
{
    if (Experiments.All.FirstOrDefault(x => x.Id == id) is not { } experiment)
    {
        return Results.NotFound();
    }
    if (!(await db.GetStatusAsync()).Ready)
    {
        return Results.Problem("請先建立實驗資料。", statusCode: StatusCodes.Status409Conflict);
    }
    var result = await db.RunAsync(experiment);
    var results = await LoadResultsAsync();
    results[id] = result;
    await File.WriteAllTextAsync(resultsFile, JsonSerializer.Serialize(results, json));
    return Results.Ok(result);
}));

app.Run();

async Task<Dictionary<string, ExperimentResult>> LoadResultsAsync() => File.Exists(resultsFile)
    ? JsonSerializer.Deserialize<Dictionary<string, ExperimentResult>>(await File.ReadAllTextAsync(resultsFile), json) ?? []
    : [];

async Task<IResult> ExclusiveAsync(Func<Task<IResult>> action)
{
    if (!await gate.WaitAsync(0))
    {
        return Results.Problem("另一項工作正在執行，請稍候。", statusCode: StatusCodes.Status409Conflict);
    }
    try
    {
        return await GuardAsync(action);
    }
    finally
    {
        gate.Release();
    }
}

async Task<IResult> GuardAsync(Func<Task<IResult>> action)
{
    try
    {
        return await action();
    }
    catch (SqlException e)
    {
        app.Logger.LogError(e, "資料庫執行失敗");
        return Results.Problem($"資料庫執行失敗：{e.Message}", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
