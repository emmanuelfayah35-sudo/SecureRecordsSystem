
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace SecureRecordsSystem.Services;

public class BackupService
{
    private readonly string _connectionString;
    private readonly string _backupDirectory;
    private const string DatabaseName = "SecureRecordsDB";

    public BackupService(IConfiguration configuration)
    {
        _connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Database connection string was not found.");

        _backupDirectory = @"C:\SecureRecordsBackups";
    }

    public string BackupDirectory => _backupDirectory;

    public async Task<string> CreateBackupAsync()
    {
        Directory.CreateDirectory(_backupDirectory);

        string fileName =
            $"SecureRecordsDB_{DateTime.Now:yyyyMMdd_HHmmss}.bak";

        string backupPath = Path.Combine(_backupDirectory, fileName);

        var builder = new SqlConnectionStringBuilder(_connectionString)
        {
            InitialCatalog = "master",
            Pooling = false
        };

        string sql = $"""
            BACKUP DATABASE [{DatabaseName}]
            TO DISK = N'{EscapeSqlLiteral(backupPath)}'
            WITH CHECKSUM, INIT, STATS = 10;
            """;

        await using var connection =
            new SqlConnection(builder.ConnectionString);

        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection)
        {
            CommandTimeout = 0
        };

        await command.ExecuteNonQueryAsync();

        await VerifyBackupAsync(backupPath);

        return backupPath;
    }

    public async Task VerifyBackupAsync(string backupPath)
    {
        string safePath = GetSafeBackupPath(backupPath);

        var builder = new SqlConnectionStringBuilder(_connectionString)
        {
            InitialCatalog = "master",
            Pooling = false
        };

        string sql = $"""
            RESTORE VERIFYONLY
            FROM DISK = N'{EscapeSqlLiteral(safePath)}'
            WITH CHECKSUM;
            """;

        await using var connection =
            new SqlConnection(builder.ConnectionString);

        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection)
        {
            CommandTimeout = 0
        };

        await command.ExecuteNonQueryAsync();
    }

    public FileInfo[] GetAvailableBackups()
    {
        Directory.CreateDirectory(_backupDirectory);

        return new DirectoryInfo(_backupDirectory)
            .GetFiles("SecureRecordsDB_*.bak")
            .OrderByDescending(file => file.LastWriteTime)
            .ToArray();
    }

    private string GetSafeBackupPath(string backupPath)
    {
        if (string.IsNullOrWhiteSpace(backupPath))
        {
            throw new ArgumentException("Backup path is required.");
        }

        string fullPath = Path.GetFullPath(backupPath);
        string directory = Path.GetFullPath(_backupDirectory);

        if (!string.Equals(
                Path.GetDirectoryName(fullPath),
                directory,
                StringComparison.OrdinalIgnoreCase)
            || !Path.GetFileName(fullPath)
                .StartsWith("SecureRecordsDB_", StringComparison.OrdinalIgnoreCase)
            || !fullPath.EndsWith(".bak", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The selected backup file is not in the approved backup directory.");
        }

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("Backup file was not found.", fullPath);
        }

        return fullPath;
    }

    private static string EscapeSqlLiteral(string value)
    {
        return value.Replace("'", "''");
    }
}
