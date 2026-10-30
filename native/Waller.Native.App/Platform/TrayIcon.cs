using System.Runtime.InteropServices;

namespace Waller.Native.App.Platform;

/// <summary>
/// Notification-area icon on the main window's HWND (WinUI has no tray API).
/// Left click opens Waller; right click shows Open and Quit.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private const uint CallbackMessage = 0x8000 + 1; // WM_APP + 1
    private const uint NimAdd = 0;
    private const uint NimDelete = 2;
    private const uint NifMessage = 0x1;
    private const uint NifIcon = 0x2;
    private const uint NifTip = 0x4;
    private const uint WmLButtonUp = 0x202;
    private const uint WmRButtonUp = 0x205;
    private const uint WmContextMenu = 0x7B;
    private const uint MfString = 0;
    private const uint TpmReturnCmd = 0x100;
    private const uint TpmRightButton = 0x2;
    private const uint ImageIcon = 1;
    private const uint LrLoadFromFile = 0x10;
    private const uint LrDefaultSize = 0x40;
    private const nuint SubclassId = 0x5741;
    private const int OpenCommand = 1;
    private const int QuitCommand = 2;

    private readonly nint window;
    private readonly nint icon;
    private readonly uint taskbarCreatedMessage;
    private readonly string tooltip;
    private readonly Action open;
    private readonly Action quit;
    private readonly Func<(string Open, string Quit)> labels;
    private readonly SubclassProc subclassProc;

    public TrayIcon(
        nint window,
        string iconPath,
        string tooltip,
        Action open,
        Action quit,
        Func<(string Open, string Quit)> labels)
    {
        this.window = window;
        this.tooltip = tooltip;
        this.open = open;
        this.quit = quit;
        this.labels = labels;
        icon = LoadImage(0, iconPath, ImageIcon, 0, 0, LrLoadFromFile | LrDefaultSize);
        taskbarCreatedMessage = RegisterWindowMessage("TaskbarCreated");
        subclassProc = OnWindowMessage;
        SetWindowSubclass(window, subclassProc, SubclassId, 0);
        Add();
    }

    public void Dispose()
    {
        var data = NewData();
        Shell_NotifyIcon(NimDelete, ref data);
        RemoveWindowSubclass(window, subclassProc, SubclassId);
        if (icon != 0)
        {
            DestroyIcon(icon);
        }
    }

    private void Add()
    {
        var data = NewData();
        data.Flags = NifMessage | NifIcon | NifTip;
        data.CallbackMessage = CallbackMessage;
        data.Icon = icon;
        data.Tip = tooltip;
        Shell_NotifyIcon(NimAdd, ref data);
    }

    private NotifyIconData NewData() => new()
    {
        Size = (uint)Marshal.SizeOf<NotifyIconData>(),
        Window = window,
        Id = 1,
        Tip = string.Empty,
        Info = string.Empty,
        InfoTitle = string.Empty,
    };

    private nint OnWindowMessage(nint hwnd, uint message, nint wParam, nint lParam, nuint id, nuint data)
    {
        if (message == taskbarCreatedMessage)
        {
            // Explorer restarted and dropped every notification icon.
            Add();
        }
        else if (message == CallbackMessage)
        {
            switch ((uint)(lParam & 0xFFFF))
            {
                case WmLButtonUp:
                    open();
                    break;
                case WmRButtonUp or WmContextMenu:
                    ShowMenu();
                    break;
            }

            return 0;
        }

        return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    private void ShowMenu()
    {
        var (openText, quitText) = labels();
        var menu = CreatePopupMenu();
        AppendMenu(menu, MfString, OpenCommand, openText);
        AppendMenu(menu, MfString, QuitCommand, quitText);
        GetCursorPos(out var point);
        SetForegroundWindow(window);
        var command = TrackPopupMenuEx(menu, TpmReturnCmd | TpmRightButton, point.X, point.Y, window, 0);
        DestroyMenu(menu);
        if (command == OpenCommand)
        {
            open();
        }
        else if (command == QuitCommand)
        {
            quit();
        }
    }

    private delegate nint SubclassProc(nint hwnd, uint message, nint wParam, nint lParam, nuint id, nuint data);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint Size;
        public nint Window;
        public uint Id;
        public uint Flags;
        public uint CallbackMessage;
        public nint Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Tip;
        public uint State;
        public uint StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string Info;
        public uint TimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string InfoTitle;
        public uint InfoFlags;
        public Guid Item;
        public nint BalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorPoint
    {
        public int X;
        public int Y;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "Shell_NotifyIconW")]
    private static extern bool Shell_NotifyIcon(uint message, ref NotifyIconData data);

    [DllImport("comctl32.dll")]
    private static extern bool SetWindowSubclass(nint hwnd, SubclassProc proc, nuint id, nuint data);

    [DllImport("comctl32.dll")]
    private static extern bool RemoveWindowSubclass(nint hwnd, SubclassProc proc, nuint id);

    [DllImport("comctl32.dll")]
    private static extern nint DefSubclassProc(nint hwnd, uint message, nint wParam, nint lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "RegisterWindowMessageW")]
    private static extern uint RegisterWindowMessage(string name);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "LoadImageW")]
    private static extern nint LoadImage(nint instance, string name, uint type, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(nint icon);

    [DllImport("user32.dll")]
    private static extern nint CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "AppendMenuW")]
    private static extern bool AppendMenu(nint menu, uint flags, nuint id, string text);

    [DllImport("user32.dll")]
    private static extern bool DestroyMenu(nint menu);

    [DllImport("user32.dll")]
    private static extern int TrackPopupMenuEx(nint menu, uint flags, int x, int y, nint window, nint parameters);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out CursorPoint point);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint window);
}
