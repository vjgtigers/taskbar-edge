using System.Runtime.InteropServices;
using System.Text;

namespace TaskbarEdge;

internal static class Native
{
    private const uint AbmGetAutoHideBarEx = 11, AbeBottom = 3;
    private const int GwlExStyle = -20, WsExTopmost = 8;
    private const int GwlStyle = -16, ResizableCaption = 0x00C00000 | 0x00040000; // WS_CAPTION | WS_THICKFRAME
    private const uint GaRoot = 2;
    private const uint NoSize = 1, NoMove = 2, NoActivate = 0x10, NoOwnerZOrder = 0x200;
    private static readonly nint Topmost = -1;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
        public readonly Rectangle Bounds => Rectangle.FromLTRB(Left, Top, Right, Bottom);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public uint Size;
        public nint Window;
        public uint CallbackMessage, Edge;
        public Rect Bounds;
        public nint Param;
    }

    internal static nint AutoHideBar(Rectangle screen)
    {
        var data = new AppBarData
        {
            Size = (uint)Marshal.SizeOf<AppBarData>(),
            Edge = AbeBottom,
            Bounds = new Rect { Left = screen.Left, Top = screen.Top, Right = screen.Right, Bottom = screen.Bottom }
        };
        return SHAppBarMessage(AbmGetAutoHideBarEx, ref data);
    }

    internal static bool IsExplorerBar(nint handle)
    {
        if (handle == 0 || !IsWindowVisible(handle)) return false;
        var name = new StringBuilder(40);
        GetClassName(handle, name, name.Capacity);
        if (name.ToString() is not ("Shell_TrayWnd" or "Shell_SecondaryTrayWnd")) return false;

        GetWindowThreadProcessId(GetShellWindow(), out uint shell);
        GetWindowThreadProcessId(handle, out uint owner);
        return shell != 0 && owner == shell;
    }

    internal static bool IsTopmost(nint handle) => (GetWindowLong(handle, GwlExStyle) & WsExTopmost) != 0;

    internal static bool HasResizableCaption(nint handle) =>
        (GetWindowLong(handle, GwlStyle) & ResizableCaption) == ResizableCaption;

    internal static Rectangle Bounds(nint handle) =>
        GetWindowRect(handle, out var bounds) ? bounds.Bounds : Rectangle.Empty;

    internal static Rectangle ClientBounds(nint handle)
    {
        var pt = Point.Empty;
        if (!GetClientRect(handle, out var rect) || !ClientToScreen(handle, ref pt))
            return Rectangle.Empty;
        return new Rectangle(pt, rect.Bounds.Size);
    }

    internal static nint OwnerAt(Point point) => GetAncestor(WindowFromPoint(point), GaRoot);

    // Keep this synchronous and off the UI thread. An async request can succeed
    // without actually raising Explorer's taskbar on Windows 10.
    internal static bool Raise(nint bar) => SetWindowPos(bar, Topmost, 0, 0, 0, 0,
        NoSize | NoMove | NoActivate | NoOwnerZOrder);

    [DllImport("shell32.dll")] private static extern nint SHAppBarMessage(uint message, ref AppBarData data);
    [DllImport("user32.dll")] private static extern nint GetShellWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint h, StringBuilder name, int length);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint h, int index);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint h, out Rect rect);
    [DllImport("user32.dll")] private static extern bool GetClientRect(nint h, out Rect rect);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(nint h, ref Point point);
    [DllImport("user32.dll")] private static extern nint WindowFromPoint(Point point);
    [DllImport("user32.dll")] private static extern nint GetAncestor(nint h, uint flags);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] internal static extern bool IsZoomed(nint h);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int height, uint flags);
}
