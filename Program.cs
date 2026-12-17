namespace TaskbarEdge;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var instance = new Mutex(true, @"Local\TaskbarEdge-9bf72c9e", out bool first);
        if (!first) return;
        ApplicationConfiguration.Initialize();
        using var tray = new TrayContext();
        Application.Run(tray);
        GC.KeepAlive(instance);
    }
}

internal sealed class TrayContext : ApplicationContext
{
    private readonly EdgeGuard guard = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 300 };
    private readonly ContextMenuStrip menu = new();
    private readonly ToolStripMenuItem state = new("Starting…") { Enabled = false };
    private readonly ToolStripMenuItem repair = new("Repair now");
    private readonly ToolStripMenuItem pause = new("Pause protection");
    private readonly ToolStripMenuItem fullScreen = new("Include full-screen apps") { CheckOnClick = true };
    private readonly Icon glyph = Icon.ExtractAssociatedIcon(Application.ExecutablePath)!;
    private readonly NotifyIcon icon;
    private CancellationTokenSource lifetime = new();
    private bool busy, paused;
    private int repairs;

    internal TrayContext()
    {
        menu.Items.AddRange(new ToolStripItem[] {
            state, new ToolStripSeparator(), repair, pause, fullScreen,
            new ToolStripSeparator(), new ToolStripMenuItem("Exit Taskbar Edge", null, (_, _) => ExitThread())
        });
        icon = new NotifyIcon {
            Icon = glyph, ContextMenuStrip = menu, Text = "Taskbar Edge", Visible = true
        };
        timer.Tick += (_, _) => Scan(false);
        repair.Click += (_, _) => Scan(true);
        icon.DoubleClick += (_, _) => Scan(true);
        pause.Click += (_, _) => TogglePause();
        timer.Start();
    }

    private void TogglePause()
    {
        paused = !paused;
        timer.Enabled = !paused;
        pause.Text = paused ? "Resume protection" : "Pause protection";
        if (paused)
        {
            lifetime.Cancel();
            ShowStatus("Paused");
        }
        else
        {
            lifetime.Dispose();
            lifetime = new CancellationTokenSource();
            ShowStatus("Checking taskbars…");
            Scan(false);
        }
    }

    private async void Scan(bool manual)
    {
        if (busy || (paused && !manual)) return;
        busy = true;
        var stop = manual ? CancellationToken.None : lifetime.Token;
        bool include = fullScreen.Checked;
        try
        {
            // Shell calls can stall when Explorer hangs. Keep the tray menu responsive.
            var result = await Task.Run(() => guard.Scan(manual, include, stop));
            if (stop.IsCancellationRequested || icon.ContextMenuStrip == null) return;
            repairs += result.Repairs;
            string status = paused ? "Paused" :
                result.Bars == 0 ? "Waiting for an auto-hide taskbar" :
                result.Failed > 0 ? "Edge still covered. Retrying…" :
                $"{result.Bars} monitored · {repairs} restored";
            ShowStatus(status);
            if (manual)
            {
                string message = result.Failed > 0 ? "An edge is still covered." :
                    result.Repairs > 0 ? $"Taskbars restored: {result.Repairs}" :
                    result.Bars == 0 ? "No auto-hide taskbars detected." : "Taskbar edges are already clear.";
                icon.ShowBalloonTip(2000, "Taskbar Edge", message, ToolTipIcon.Info);
            }
        }
        finally { busy = false; }
    }

    private void ShowStatus(string status)
    {
        if (state.Text == status) return;
        state.Text = status;
        icon.Text = $"Taskbar Edge · {status}";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            lifetime.Cancel();
            timer.Dispose();
            icon.Visible = false;
            icon.Dispose();
            glyph.Dispose();
            menu.Dispose();
            lifetime.Dispose();
        }
        base.Dispose(disposing);
    }
}
