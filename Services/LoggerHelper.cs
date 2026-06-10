using System;
using System.IO;
using Serilog;
using Serilog.Events;
using Serilog.Sinks.SystemConsole.Themes;
using Serilog.Enrichers;

namespace RFGAN.SampleMapper.Services;

/// <summary>
/// Centralized Serilog logger helper.
/// Provides static access to a configured logger from anywhere in the application.
/// </summary>
public static class LoggerHelper
{
    private static ILogger? _logger;
    private static bool _isInitialized;

    public static Serilog.ILogger Logger
    {
        get
        {
            if (!_isInitialized)
            {
                Initialize();
            }
            return _logger!;
        }
    }

    private static void Initialize()
    {
        if (_isInitialized) return;

        try
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var logsDir = Path.Combine(baseDir, "Logs");
            Directory.CreateDirectory(logsDir);

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("System", LogEventLevel.Warning)

                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithThreadId()                    // ← Added: helps debug threading issues
                .Enrich.WithEnvironmentUserName()         // ← Added: useful when multiple users

                .WriteTo.Console(
                    theme: AnsiConsoleTheme.Code,
                    outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")

                .WriteTo.Debug(
                    outputTemplate: "[{Timestamp:HH:mm:ss.fff}] {Message:lj}{NewLine}{Exception}")

                .WriteTo.File(
                    path: Path.Combine(logsDir, "app-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 31,
                    fileSizeLimitBytes: 50 * 1024 * 1024,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")

                // NEW: separate error-only file for quick problem checking
                .WriteTo.File(
                    path: Path.Combine(logsDir, "errors-.log"),
                    rollingInterval: RollingInterval.Day,
                    restrictedToMinimumLevel: LogEventLevel.Error,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")

                .CreateLogger();

            _logger = Log.Logger;
            _isInitialized = true;

            Log.Information("Logger initialized successfully. Logs: {LogsFolder}", logsDir);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Failed to initialize Serilog: {ex.Message}");
            // Fallback: console only
            _logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console()
                .CreateLogger();

            Log.Logger = _logger;
            _isInitialized = true;
            Log.Error(ex, "Logger fallback mode activated (console only)");
        }
    }

    // ────────────────────────────────────────────────
    // Existing convenience methods (unchanged)
    // ────────────────────────────────────────────────

    public static void Verbose(string message, params object?[] args) => Logger.Verbose(message, args);
    public static void Debug(string message, params object?[] args) => Logger.Debug(message, args);
    public static void Information(string message, params object?[] args) => Logger.Information(message, args);
    public static void Warning(string message, params object?[] args) => Logger.Warning(message, args);

    public static void Error(string message, params object?[] args)
        => Logger.Error(message, args);

    public static void Error(Exception? ex, string message, params object?[] args)
        => Logger.Error(ex, message, args);

    public static void Fatal(string message, params object?[] args) => Logger.Fatal(message, args);
    public static void Fatal(Exception? ex, string message, params object?[] args) => Logger.Fatal(ex, message, args);

    // ────────────────────────────────────────────────
    // NEW: UI-friendly error helper (shows MessageBox + logs)
    // ────────────────────────────────────────────────
    public static void LogAndShowError(Exception ex, string userMessage, IWin32Window? owner = null)
    {
        Error(ex, "Application error: {UserMessage} - {ExceptionMessage}", userMessage, ex.Message);
        MessageBox.Show(owner, $"{userMessage}\n\nDetails:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static void EnsureInitialized() => _ = Logger;

    public static void CloseAndFlush()
    {
        if (!_isInitialized)
            return;

        try
        {
            Log.Information("Logger closing and flushing");
        }
        catch
        {
            // Ignore logging shutdown failures.
        }

        Log.CloseAndFlush();
        _isInitialized = false;
        _logger = null;
    }
}