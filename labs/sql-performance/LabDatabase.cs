using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;

namespace SqlPerfLab;

public record LabStatus(bool Ready, bool Exists, string? Version, string Cpu);

/// <summary>執行計畫的一個步驟。RowsRead 是實際讀過的筆數；資料庫沒有提供計數時為 null。</summary>
public record PlanStep(int Depth, string Operator, string? Target, long? Rows, long? RowsRead);

public record Measurement(long LogicalReads, double MedianMs, double[] SamplesMs, long Rows, List<PlanStep> Plan);

public record ExperimentResult(DateTime MeasuredAt, Measurement Before, Measurement After, bool SameResult);

/// <summary>只操作設定中的實驗資料庫，SQL 全部來自程式，不接受使用者輸入。</summary>
public partial class LabDatabase
{
    private const int Samples = 15;
    private const int RowCount = 1_000_000;

    private readonly string _database;
    private readonly string _server;
    private readonly string _scripts;

    public LabDatabase(IConfiguration configuration, IHostEnvironment environment)
    {
        _server = configuration["Lab:Server"] ?? "localhost";
        _database = configuration["Lab:Database"] ?? "SqlPerfLab";
        _scripts = environment.ContentRootPath;
        // 名稱會放進指令碼，也避免誤刪其他資料庫
        if (!DatabaseName().IsMatch(_database))
        {
            throw new InvalidOperationException("Lab:Database 必須以 SqlPerfLab 開頭，且只能使用英文、數字和底線。");
        }
    }

    public async Task<LabStatus> GetStatusAsync()
    {
        await using var connection = await OpenAsync("master");
        var version = (string)(await ScalarAsync(connection,
            "SELECT CONCAT('SQL Server ', CAST(SERVERPROPERTY('ProductVersion') AS varchar(30)), ' ', CAST(SERVERPROPERTY('Edition') AS varchar(60)))"))!;
        var exists = await ScalarAsync(connection, $"SELECT DB_ID(N'{_database}')") is not DBNull;
        var rows = exists
            ? await ScalarAsync(connection,
                $"SELECT SUM(row_count) FROM {_database}.sys.dm_db_partition_stats WHERE object_id = OBJECT_ID(N'{_database}.dbo.Orders') AND index_id = 1")
            : null;
        return new LabStatus(rows is long count && count == RowCount, exists, version, $"{Environment.ProcessorCount} 個邏輯處理器");
    }

    public Task CreateAsync() => RunScriptAsync("01-setup.sql");

    public Task DeleteAsync() => RunScriptAsync("99-cleanup.sql");

    public async Task<ExperimentResult> RunAsync(Experiment experiment)
    {
        await using var connection = await OpenAsync(_database);
        try
        {
            var (before, beforeRows) = await MeasureAsync(connection, experiment.Before, experiment.Rollback);
            var (after, afterRows) = await MeasureAsync(connection, experiment.After, experiment.Rollback);
            return new ExperimentResult(DateTime.Now, before, after, beforeRows.SequenceEqual(afterRows));
        }
        finally
        {
            await ExecuteAsync(connection, Experiments.Reset);
        }
    }

    private static async Task<(Measurement, List<string>)> MeasureAsync(SqlConnection connection, Variant variant, bool rollback)
    {
        await ExecuteAsync(connection, Experiments.Reset);
        if (variant.Prepare is not null)
        {
            await ExecuteAsync(connection, variant.Prepare);
        }

        // 第一次包含編譯和讀入記憶體，不計入
        var (rows, _) = await QueryAsync(connection, variant.Sql, rollback);
        var samples = new double[Samples];
        for (var i = 0; i < Samples; i++)
        {
            // 先把前一次的寫入存到磁碟，避免背景寫入影響這一次的時間
            await ExecuteAsync(connection, "CHECKPOINT;");
            samples[i] = (await QueryAsync(connection, variant.Sql, rollback)).Ms;
        }

        // 讀取次數與執行計畫另外執行，避免收集資訊影響時間
        var reads = await ReadLogicalReadsAsync(connection, variant.Sql, rollback);
        var plan = await ReadPlanAsync(connection, variant.Sql, rollback);
        return (new Measurement(reads, samples.Order().ElementAt(Samples / 2), samples, rows.Count, plan), rows);
    }

    private static async Task<(List<string> Rows, double Ms)> QueryAsync(SqlConnection connection, string sql, bool rollback)
    {
        await using var transaction = rollback ? (SqlTransaction)await connection.BeginTransactionAsync() : null;
        await using var command = Command(connection, sql, transaction);
        var rows = new List<string>();
        var watch = Stopwatch.StartNew();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var values = new object[reader.FieldCount];
                reader.GetValues(values);
                rows.Add(string.Join('|', values));
            }
            // 讀到最後才會收到讀取次數的訊息，直接關閉會遺漏
            while (await reader.NextResultAsync()) { }
            watch.Stop();
            if (reader.RecordsAffected > 0)
            {
                rows.AddRange(Enumerable.Repeat("", reader.RecordsAffected));
            }
        }
        return (rows, watch.Elapsed.TotalMilliseconds);
    }

    private static async Task<long> ReadLogicalReadsAsync(SqlConnection connection, string sql, bool rollback)
    {
        var messages = new List<string>();
        void Collect(object sender, SqlInfoMessageEventArgs e) => messages.Add(e.Message);

        // 訊息語言依登入帳號而不同，固定為英文才能解析
        await ExecuteAsync(connection, "SET LANGUAGE us_english; SET STATISTICS IO ON;");
        connection.InfoMessage += Collect;
        await QueryAsync(connection, sql, rollback);
        connection.InfoMessage -= Collect;
        await ExecuteAsync(connection, "SET STATISTICS IO OFF;");

        var matches = OrdersReads().Matches(string.Join('\n', messages));
        return matches.Count > 0
            ? matches.Sum(x => long.Parse(x.Groups[1].Value))
            : throw new InvalidOperationException("沒有收到邏輯讀取的資訊。");
    }

    private static async Task<List<PlanStep>> ReadPlanAsync(SqlConnection connection, string sql, bool rollback)
    {
        await ExecuteAsync(connection, "SET STATISTICS XML ON;");
        string? xml = null;
        await using (var transaction = rollback ? (SqlTransaction)await connection.BeginTransactionAsync() : null)
        await using (var command = Command(connection, sql, transaction))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            do
            {
                while (await reader.ReadAsync())
                {
                    if (reader.GetName(0).Contains("Showplan", StringComparison.OrdinalIgnoreCase))
                    {
                        xml = reader.GetString(0);
                    }
                }
            } while (await reader.NextResultAsync());
        }
        await ExecuteAsync(connection, "SET STATISTICS XML OFF;");
        return xml is null ? [] : ParsePlan(xml);
    }

    private static List<PlanStep> ParsePlan(string xml)
    {
        XNamespace ns = "http://schemas.microsoft.com/sqlserver/2004/07/showplan";
        var relOp = ns + "RelOp";
        return [.. XDocument.Parse(xml).Descendants(relOp).Select(step =>
        {
            // 只看這個步驟本身，不含下層步驟
            var own = step.Elements().SelectMany(x => x.Name == relOp ? [] : x.DescendantsAndSelf())
                .Where(x => x.Ancestors(relOp).First() == step).ToList();
            var counters = own.Where(x => x.Name == ns + "RunTimeCountersPerThread").ToList();
            var target = own.FirstOrDefault(x => x.Name == ns + "Object")?.Attribute("Index")?.Value.Trim('[', ']');
            return new PlanStep(
                step.Ancestors(relOp).Count(),
                step.Attribute("PhysicalOp")!.Value,
                target,
                counters.Count == 0 ? null : counters.Sum(x => (long?)x.Attribute("ActualRows") ?? 0),
                counters.Any(x => x.Attribute("ActualRowsRead") is not null)
                    ? counters.Sum(x => (long?)x.Attribute("ActualRowsRead") ?? 0)
                    : null);
        })];
    }

    private async Task RunScriptAsync(string file)
    {
        var script = (await File.ReadAllTextAsync(Path.Combine(_scripts, file))).Replace("SqlPerfLab", _database);
        SqlConnection.ClearAllPools();
        await using var connection = await OpenAsync("master");
        foreach (var batch in BatchSeparator().Split(script).Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            await ExecuteAsync(connection, batch);
        }
    }

    private async Task<SqlConnection> OpenAsync(string database)
    {
        var connection = new SqlConnection(new SqlConnectionStringBuilder
        {
            DataSource = _server,
            InitialCatalog = database,
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            Pooling = false,
        }.ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    private static SqlCommand Command(SqlConnection connection, string sql, SqlTransaction? transaction = null) =>
        new(sql, connection, transaction) { CommandTimeout = 300 };

    private static async Task ExecuteAsync(SqlConnection connection, string sql)
    {
        await using var command = Command(connection, sql);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<object?> ScalarAsync(SqlConnection connection, string sql)
    {
        await using var command = Command(connection, sql);
        return await command.ExecuteScalarAsync();
    }

    [GeneratedRegex(@"^SqlPerfLab\w*$", RegexOptions.ECMAScript)]
    private static partial Regex DatabaseName();

    [GeneratedRegex(@"Table 'Orders'\..*?logical reads (\d+)")]
    private static partial Regex OrdersReads();

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline)]
    private static partial Regex BatchSeparator();
}
