using System.Runtime.InteropServices;
using TaskbarEdge;

internal static class Checks
{
    private static int passed;

    private static void Expect(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
        passed++;
    }

    private static void Policy()
    {
        foreach (int left in new[] { -3840, -1920, 0, 1920 })
        {
            var monitor = new Rectangle(left, 0, 1920, 1080);
            var bar = new Bar(monitor, 1);
            var hidden = new Rectangle(left, 1078, 1920, 40);
            var client = new Rectangle(left, 0, 1920, 1078);
            bool Check(nint owner, Rectangle bounds, Rectangle area, bool max, bool include = false, bool framed = false) =>
                EdgeGuard.ShouldRaise(bar, hidden, owner, bounds, area, max, framed, include);

            Expect(bar.Probe == new Point(left + 960, 1079), "edge location");
            Expect(Check(2, monitor, client, true), "two-pixel resize border");
            var maximized = Rectangle.Inflate(monitor, 8, 8);
            var oversized = new Rectangle(left, 0, 1934, 1080);
            Expect(Check(2, maximized, monitor, true, framed: true), "maximized Brave with full-height client");
            Expect(Check(2, oversized, oversized, false, framed: true), "resizable ChatGPT window past screen");
            Expect(!Check(2, oversized, oversized, false), "oversized borderless game");
            Expect(!Check(2, monitor, monitor, true, framed: true), "exact-screen video with retained frame");
            Expect(!Check(1, monitor, client, true), "working taskbar");
            Expect(!Check(0, monitor, client, true), "no desktop access");
            Expect(!Check(2, monitor, Rectangle.Empty, true), "unknown client");
            Expect(!Check(2, monitor, monitor, true), "fullscreen video");
            Expect(!Check(2, monitor, monitor, false), "borderless game");
            Expect(Check(2, monitor, monitor, false, true), "fullscreen opt-in");
            Expect(!Check(2, new Rectangle(left, 990, 1920, 90), client, false), "popup");
            Expect(!Check(2, client, client, true), "uncovered edge");
            Expect(!EdgeGuard.ShouldRaise(bar, new Rectangle(left, 1080, 1920, 40), 2,
                monitor, client, true, true, false), "taskbar off screen");
            Expect(!EdgeGuard.ShouldRaise(bar, new Rectangle(left + 1920, 1078, 1920, 40), 2,
                monitor, client, true, true, false), "mismatched monitor");
        }
    }

    private static void Report(Bar[] bars)
    {
        foreach (var b in bars)
        {
            nint owner = Native.OwnerAt(b.Probe);
            var client = Native.ClientBounds(owner);
            bool eligible = EdgeGuard.ShouldRaise(b, Native.Bounds(b.Handle), owner,
                Native.Bounds(owner), client, Native.IsZoomed(owner), Native.HasResizableCaption(owner), false);
            Console.WriteLine($"screen={b.Screen} bar={Native.Bounds(b.Handle)} " +
                $"top={Native.IsTopmost(b.Handle)} edge={owner == b.Handle} eligible={eligible}");
        }
    }

    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Policy();
        Console.WriteLine($"Passed {passed} policy checks.");
        if (args.Length == 0) return;

        var bars = Bar.Find();
        Report(bars);
        Expect(bars.Length > 0, "No live Explorer taskbars found");
        if (args is ["--live"])
        {
            var guard = new EdgeGuard();
            Expect(guard.Scan(false, false, new CancellationToken(true)).Repairs == 0, "cancelled check");
            nint focus = GetForegroundWindow();
            ScanResult scan = Task.Run(() => guard.Scan(false, false, CancellationToken.None)).Result;
            Console.WriteLine($"First pass: {scan}; focus unchanged: {focus == GetForegroundWindow()}");
            Thread.Sleep(350);
            var repeat = guard.Scan(false, false, CancellationToken.None);
            Report(bars);
            Console.WriteLine($"Second pass: {repeat}");
            Expect(scan.Failed == 0 && repeat.Repairs == 0 && repeat.Failed == 0, "repeat repair or failure");
        }
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
}
