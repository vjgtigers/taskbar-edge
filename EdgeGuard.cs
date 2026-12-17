namespace TaskbarEdge;

internal readonly record struct Bar(Rectangle Screen, nint Handle)
{
    internal Point Probe => new(Screen.Left + Screen.Width / 2, Screen.Bottom - 1);

    internal static Bar[] Find() => System.Windows.Forms.Screen.AllScreens
        .Select(s => new Bar(s.Bounds, Native.AutoHideBar(s.Bounds)))
        .Where(b => Native.IsExplorerBar(b.Handle))
        .ToArray();
}

internal readonly record struct ScanResult(int Bars, int Repairs, int Failed);

internal sealed class EdgeGuard
{
    private Bar[] bars = [];
    private readonly Dictionary<nint, long> nextAttempt = new();
    private long refreshAt;

    // A maximized window with a two-pixel resize border can own the entire
    // auto-hide strip even though its client area ends above that strip.
    internal static bool ShouldRaise(Bar bar, Rectangle strip, nint owner,
        Rectangle window, Rectangle client, bool maximized, bool framed, bool includeFullScreen)
    {
        if (owner == 0 || owner == bar.Handle || !strip.Contains(bar.Probe) ||
            !window.Contains(bar.Probe) || client.IsEmpty) return false;
        // A normal resizable window can extend past a monitor while its client
        // covers every pixel. Preserve exact-screen and borderless full-screen apps.
        if (client.Contains(bar.Screen) && !includeFullScreen && (!framed || window == bar.Screen)) return false;
        return maximized || window.Contains(bar.Screen);
    }

    internal ScanResult Scan(bool manual, bool includeFullScreen, CancellationToken stop)
    {
        long now = Environment.TickCount64;
        if (manual || now >= refreshAt)
        {
            bars = Bar.Find();
            refreshAt = now + 3000;
            foreach (var key in nextAttempt.Keys.ToArray())
                if (nextAttempt[key] <= now) nextAttempt.Remove(key);
        }

        int repairs = 0, failed = 0;
        foreach (var bar in bars)
        {
            if (stop.IsCancellationRequested) break;
            if (!manual && nextAttempt.GetValueOrDefault(bar.Handle) > now) continue;

            // Explorer can retain WS_EX_TOPMOST while another window owns the edge.
            nint owner = Native.OwnerAt(bar.Probe);
            if (owner == 0 || owner == bar.Handle) continue;
            if (!manual && !ShouldRaise(bar, Native.Bounds(bar.Handle), owner,
                Native.Bounds(owner), Native.ClientBounds(owner), Native.IsZoomed(owner),
                Native.HasResizableCaption(owner), includeFullScreen)) continue;

            // Explorer may restart or the user may change auto-hide during a scan.
            if (Native.AutoHideBar(bar.Screen) != bar.Handle || !Native.IsExplorerBar(bar.Handle)
                || stop.IsCancellationRequested) continue;

            bool raised = Native.Raise(bar.Handle);
            if (raised && Native.IsTopmost(bar.Handle) && Native.OwnerAt(bar.Probe) == bar.Handle)
            {
                repairs++;
                nextAttempt[bar.Handle] = now + 1500;
            }
            else
            {
                failed++;
                nextAttempt[bar.Handle] = now + 5000;
            }
        }
        return new ScanResult(bars.Length, repairs, failed);
    }
}
