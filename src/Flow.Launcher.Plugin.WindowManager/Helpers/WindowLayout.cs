using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;

namespace Flow.Launcher.Plugin.WindowManager.Helpers;

internal static class WindowLayout
{
    private static readonly object Gate = new();
    private static readonly Dictionary<(IntPtr Monitor, Guid Desktop), List<Snapshot>> History = new();
    private static readonly int OwnProcess = Environment.ProcessId;
    private const uint NoActivateNoZOrder = 0x0010 | 0x0004;

    private sealed record Snapshot(IntPtr Handle, uint Process, uint Thread, Placement Placement);
    private sealed record Candidate(IntPtr Handle, uint Process, uint Thread, NativeRect Bounds, Placement Placement);

    public static bool IsExternalForeground(IntPtr hwnd) => hwnd != IntPtr.Zero && IsWindow(hwnd) &&
        GetWindowThreadProcessId(hwnd, out uint pid) != 0 && pid != OwnProcess;

    public static void Execute(LayoutSpec spec, IntPtr foreground, Action<string> report)
    {
        lock (Gate)
        {
            // Keep monitor, window and DWM frame coordinates in physical pixels.
            IntPtr previous = SetThreadDpiAwarenessContext(new IntPtr(-4));
            if (previous == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            IVirtualDesktopManager? desktop = null;
            try
            {
                desktop = (IVirtualDesktopManager)Activator.CreateInstance(
                    Type.GetTypeFromCLSID(new Guid("AA509086-5CA9-4C25-8F95-589D3C07B48A"), true)!)!;
                if (foreground == IntPtr.Zero || !IsWindow(foreground) ||
                    GetWindowThreadProcessId(foreground, out uint pid) == 0 || pid == OwnProcess ||
                    desktop.IsWindowOnCurrentVirtualDesktop(foreground, out bool current) != 0 || !current ||
                    desktop.GetWindowDesktopId(foreground, out Guid desktopId) != 0)
                    throw new InvalidOperationException("No foreground application on the current virtual desktop.");

                IntPtr monitor = MonitorFromWindow(foreground, 0);
                if (monitor == IntPtr.Zero) throw new InvalidOperationException("No foreground monitor.");
                var key = (monitor, desktopId);
                if (spec.Restore)
                {
                    if (!History.TryGetValue(key, out var saved)) { report("No layout to restore on this monitor and desktop."); return; }
                    var remaining = new List<Snapshot>();
                    foreach (var item in saved)
                    {
                        if (GetWindowThreadProcessId(item.Handle, out uint process) != item.Thread || process != item.Process)
                            continue;
                        if (!OnDesktop(item.Handle, desktop) || MonitorFromWindow(item.Handle, 0) != monitor)
                        { remaining.Add(item); continue; }
                        var placement = item.Placement;
                        if (!SetWindowPlacement(item.Handle, ref placement)) remaining.Add(item);
                    }
                    if (remaining.Count == 0) History.Remove(key); else History[key] = remaining;
                    report($"Restored layout; {remaining.Count} window(s) unavailable or failed.");
                    return;
                }

                var info = new MonitorInformation { Size = Marshal.SizeOf<MonitorInformation>() };
                if (!GetMonitorInfo(monitor, ref info)) throw new Win32Exception(Marshal.GetLastWin32Error());
                var candidates = new List<Candidate>();
                if (!EnumWindows((hwnd, _) =>
                {
                    uint thread = GetWindowThreadProcessId(hwnd, out uint process);
                    if (thread == 0 || process == OwnProcess || !Eligible(hwnd, desktop, monitor)) return true;
                    var placement = new Placement { Length = Marshal.SizeOf<Placement>() };
                    if (GetWindowRect(hwnd, out var rect) && GetWindowPlacement(hwnd, ref placement))
                        candidates.Add(new(hwnd, process, thread, rect, placement));
                    return true;
                }, IntPtr.Zero)) throw new Win32Exception(Marshal.GetLastWin32Error());
                var ordered = candidates.OrderBy(w => w.Bounds.Left).ThenBy(w => w.Bounds.Top)
                    .ThenBy(w => w.Handle.ToInt64()).ToList();
                var cells = spec.Cells(new(info.Work.Left, info.Work.Top, info.Work.Right, info.Work.Bottom), ordered.Count);
                if (cells.Count == 0) { report("No eligible windows on this monitor and desktop."); return; }

                var undo = new List<Snapshot>();
                try
                {
                    for (int i = 0; i < cells.Count; i++)
                    {
                        var item = ordered[i];
                        if (GetWindowThreadProcessId(item.Handle, out uint process) != item.Thread ||
                            process != item.Process || !Eligible(item.Handle, desktop, monitor)) continue;
                        var original = new Snapshot(item.Handle, item.Process, item.Thread, item.Placement);
                        // Capture before the first mutation, including unmaximizing.
                        undo.Add(original);
                        if (IsZoomed(item.Handle)) ShowWindow(item.Handle, 4); // SW_SHOWNOACTIVATE
                        if (IsZoomed(item.Handle) || !Move(item.Handle, cells[i]))
                        {
                            var placement = original.Placement;
                            if (SetWindowPlacement(item.Handle, ref placement)) undo.RemoveAt(undo.Count - 1);
                            report($"Could not fit window {item.Handle} in its layout cell.");
                        }
                    }
                }
                finally
                {
                    if (undo.Count > 0) History[key] = undo;
                }
                report($"Layout processed {cells.Count} of {ordered.Count} eligible window(s); {undo.Count} saved for undo.");
            }
            finally
            {
                if (desktop != null) Marshal.ReleaseComObject(desktop);
                SetThreadDpiAwarenessContext(previous);
            }
        }
    }

    private static bool OnDesktop(IntPtr hwnd, IVirtualDesktopManager desktop) =>
        desktop.IsWindowOnCurrentVirtualDesktop(hwnd, out bool current) == 0 && current;

    private static bool Eligible(IntPtr hwnd, IVirtualDesktopManager desktop, IntPtr monitor)
    {
        if (!IsWindowVisible(hwnd) || IsIconic(hwnd) || MonitorFromWindow(hwnd, 0) != monitor) return false;
        int style = GetWindowLong(hwnd, -16), exStyle = GetWindowLong(hwnd, -20);
        if ((style & 0x00040000) == 0 || (exStyle & (0x80 | 0x08000000)) != 0) return false;
        if (GetWindow(hwnd, 4) != IntPtr.Zero && (exStyle & 0x00040000) == 0) return false;
        if (DwmGetWindowAttribute(hwnd, 14, out int cloaked, sizeof(int)) != 0 || cloaked != 0) return false;
        return OnDesktop(hwnd, desktop);
    }

    private static bool Move(IntPtr hwnd, LayoutRect cell)
    {
        if (!GetWindowRect(hwnd, out var outer) ||
            DwmGetWindowAttribute(hwnd, 9, out NativeRect frame, Marshal.SizeOf<NativeRect>()) != 0) return false;
        int left = frame.Left - outer.Left, top = frame.Top - outer.Top;
        int right = outer.Right - frame.Right, bottom = outer.Bottom - frame.Bottom;
        int width = cell.Width + left + right, height = cell.Height + top + bottom;
        if (width <= 0 || height <= 0 ||
            !SetWindowPos(hwnd, IntPtr.Zero, cell.Left - left, cell.Top - top, width, height, NoActivateNoZOrder)) return false;
        // GetWindowRect reflects the synchronous SetWindowPos result without waiting for DWM composition.
        // Apps can enforce a minimum size; don't leave an overlapping window behind.
        if (!GetWindowRect(hwnd, out var actual)) return false;
        return Math.Abs(actual.Left - (cell.Left - left)) <= 2 && Math.Abs(actual.Top - (cell.Top - top)) <= 2 &&
               Math.Abs(actual.Right - (cell.Right + right)) <= 2 && Math.Abs(actual.Bottom - (cell.Bottom + bottom)) <= 2;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Placement
    {
        public int Length, Flags, ShowCmd;
        public NativePoint MinPosition, MaxPosition;
        public NativeRect NormalPosition;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInformation { public int Size; public NativeRect Monitor, Work; public uint Flags; }

    [ComImport, Guid("A5CD92FF-29BE-454C-8D04-D82879FB3F1B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IVirtualDesktopManager
    {
        [PreserveSig] int IsWindowOnCurrentVirtualDesktop(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] out bool current);
        [PreserveSig] int GetWindowDesktopId(IntPtr hwnd, out Guid desktopId);
        [PreserveSig] int MoveWindowToDesktop(IntPtr hwnd, ref Guid desktopId);
    }

    private delegate bool EnumCallback(IntPtr hwnd, IntPtr param);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool EnumWindows(EnumCallback callback, IntPtr param);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hwnd, uint command);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint process);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", SetLastError = true)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInformation info);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
    [DllImport("user32.dll")] private static extern bool GetWindowPlacement(IntPtr hwnd, ref Placement placement);
    [DllImport("user32.dll")] private static extern bool SetWindowPlacement(IntPtr hwnd, ref Placement placement);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, uint attribute, out int value, int size);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, uint attribute, out NativeRect value, int size);
}
