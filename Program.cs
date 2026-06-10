using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using RFGAN.SampleMapper.Forms;
using RFGAN.SampleMapper.Services;

namespace RFGAN.SampleMapper;

static class Program
{
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllocConsole();

    [STAThread]
    static void Main()
    {
        // Open a console window so we can see Serilog console output
        AllocConsole();

        
        Console.Title = "RFGAN Sample Mapper Minsi - Logs";

        // Optional: write a startup message
        Console.WriteLine("Application started. Logs will appear here and in Logs/ folder.");
        Console.WriteLine("Press any key to continue...");
        // Console.ReadKey();   for pause at start

        AppLogger.Initialize("Program");

        try
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            AppLogger.Info("Program", "Starting MainForm message loop");
            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            AppLogger.Error("Program", ex, "Unhandled application exception");
            throw;
        }
        finally
        {
            AppLogger.Info("Program", "Application message loop ended");
            LoggerHelper.CloseAndFlush();
        }
    }
}