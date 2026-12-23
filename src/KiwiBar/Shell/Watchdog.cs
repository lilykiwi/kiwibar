using System.Diagnostics;
using System.Threading;

namespace KiwiBar.Shell;

/// <summary>
/// A second copy of KiwiBar that only watches the first one. A crashed or killed process
/// can't clean up after itself, so someone outside has to give the taskbar back.
/// The bar "beats" every second from its UI thread; no beats means it has hung.
/// </summary>
internal static class Watchdog
{
    public const string Argument = "--watchdog";
    private static readonly TimeSpan HangTimeout = TimeSpan.FromSeconds(5);

    private static EventWaitHandle Signal(string name, int barId) =>
        new(false, EventResetMode.AutoReset, $"KiwiBar.{name}.{barId}");

    /// <summary>Bar side. Returns null if the watchdog didn't come up: then don't hide anything.</summary>
    public static (Process Process, EventWaitHandle Heartbeat)? Start()
    {
        var heartbeat = Signal("Heartbeat", Environment.ProcessId);
        using var ready = Signal("Ready", Environment.ProcessId);
        var process = Process.Start(Environment.ProcessPath!, [Argument, Environment.ProcessId.ToString()]);
        return ready.WaitOne(TimeSpan.FromSeconds(10)) ? (process, heartbeat) : null;
    }

    /// <summary>Watchdog side. Blocks until the bar is gone, then restores the taskbar.</summary>
    public static void Run(int barId)
    {
        using var heartbeat = Signal("Heartbeat", barId);
        try
        {
            using var bar = Process.GetProcessById(barId);
            _ = bar.SafeHandle; // hold on to this exact process, so we can kill it later

            using (var ready = Signal("Ready", barId)) ready.Set();

            var sinceBeat = Stopwatch.StartNew();
            while (!bar.WaitForExit(250))
            {
                if (heartbeat.WaitOne(0)) sinceBeat.Restart();
                else if (sinceBeat.Elapsed > HangTimeout)
                {
                    bar.Kill(); // a hung bar can't be asked nicely, and its windows must go
                    bar.WaitForExit(5000);
                    break;
                }
            }
        }
        catch (ArgumentException) { } // the bar was already gone
        finally
        {
            Taskbar.Restore();
        }
    }
}
