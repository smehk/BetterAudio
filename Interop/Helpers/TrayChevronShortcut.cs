using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Threading;

namespace MixerCore.Interop.Helpers
{
    // The Windows 11 overflow button is a XAML element, not a separate HWND.
    // Resolve it outside the mouse callback. All other buttons go straight to Windows.
    internal sealed class TrayChevronShortcut : IDisposable
    {
        private sealed record Target(IntPtr Shell, RECT Bar, Rectangle Button);
        private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
        private readonly Action _toggle, _dismiss;
        private readonly IntPtr _flyout;
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        private readonly uint _pid = (uint)Environment.ProcessId;
        private readonly User32.HookProc _callback;
        private volatile Target _target;
        private volatile Dispatcher _pump;
        private volatile bool _closed;
        private volatile bool _enabled = true;
        public void SetEnabled(bool enabled){ if(_enabled==enabled)return; _enabled=enabled; if(enabled) Refresh(); }
        private int _loading;
        private AutomationElement _button;
        private delegate void ForegroundCallback(IntPtr hook, uint evt, IntPtr window,
            int objectId, int childId, uint thread, uint time);
        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr module,
            ForegroundCallback callback, uint process, uint thread, uint flags);
        [DllImport("user32.dll")]
        private static extern bool UnhookWinEvent(IntPtr hook);
        private readonly ForegroundCallback _foregroundCallback;
        private IntPtr _foregroundHook;
        private IntPtr _hook;
        private bool _pressed, _insideBar;
        private long _nextRefresh;

        [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window, uint flags);

        public TrayChevronShortcut(IntPtr flyout, Action toggle, Action dismiss)
        {
            _flyout = flyout;
            _toggle = toggle;
            _dismiss = dismiss;
            _callback = OnMouse;
            _foregroundCallback = OnForeground;
            var thread = new Thread(Run) { IsBackground = true, Name = "Tray shortcut" };
            thread.Start();
        }

        private void Run()
        {
            _pump = Dispatcher.CurrentDispatcher;
            if (_closed) return;
            try
            {
                _hook = User32.SetWindowsHookEx(14, _callback, IntPtr.Zero, 0);
                if (_hook == 0) return;
                const uint EventSystemForeground = 3, SkipOwnProcess = 2;
                _foregroundHook = SetWinEventHook(EventSystemForeground, EventSystemForeground,
                    IntPtr.Zero, _foregroundCallback, 0, 0, SkipOwnProcess);
                Refresh();
                Dispatcher.Run();
            }
            finally
            {
                if (_foregroundHook != 0) UnhookWinEvent(_foregroundHook);
                if (_hook != 0) User32.UnhookWindowsHookEx(_hook);
            }
        }

        private void OnForeground(IntPtr hook, uint evt, IntPtr window,
            int objectId, int childId, uint thread, uint time)
        {
            // Start can reveal the taskbar under a stationary pointer. Resolve
            // the button before the click, with all UI Automation off this thread.
            _nextRefresh = 0;
            _insideBar = false;
            Refresh();
        }

        public void Refresh()
        {
            if (_closed || Interlocked.Exchange(ref _loading, 1) != 0) return;
            _ = Task.Run(() =>
            {
                try
                {
                    var shell = WindowsTaskbar.GetHwnd();
                    if (shell == IntPtr.Zero || !User32.GetWindowRect(shell, out RECT bar))
                    {
                        _target = null;
                        return;
                    }
                    // While Start covers a full-screen app, UIA can omit the entire tray
                    // from descendants. The existing provider still reports live bounds.
                    var previous = _target;
                    var hit = previous?.Shell == shell ? ReadButton(_button) : Rectangle.Empty;
                    if (hit.IsEmpty)
                    {
                        _button = null;
                        var root = AutomationElement.FromHandle(shell);
                        var buttons = root.FindAll(TreeScope.Descendants,
                            new PropertyCondition(AutomationElement.ClassNameProperty, "SystemTray.NormalButton"));
                        foreach (AutomationElement button in buttons)
                        {
                            hit = ReadButton(button);
                            if (hit.IsEmpty) continue;
                            _button = button;
                            break;
                        }
                    }
                    if (hit.IsEmpty && previous?.Shell == shell && previous.Bar.Equals(bar))
                        hit = previous.Button;
                    if (previous?.Shell != shell || !previous.Bar.Equals(bar) || previous.Button != hit)
                        _target = new Target(shell, bar, hit);
                }
                catch (Exception ex)
                {
                    Trace.WriteLine($"Tray shortcut unavailable: {ex.Message}");
                }
                finally { Volatile.Write(ref _loading, 0); }
            });
        }

        private static Rectangle ReadButton(AutomationElement button)
        {
            if (button == null) return Rectangle.Empty;
            try
            {
                var info = button.Current;
                string name = info.Name ?? "";
                if (!name.Contains("icônes cachées", StringComparison.OrdinalIgnoreCase) &&
                    !name.Contains("icônes masquées", StringComparison.OrdinalIgnoreCase) &&
                    !name.Contains("hidden icons", StringComparison.OrdinalIgnoreCase)) return Rectangle.Empty;
                var r = info.BoundingRectangle;
                if (!r.IsEmpty && r.Width >= 8 && r.Height >= 8 && r.Width <= 180 && r.Height <= 200)
                    return Rectangle.FromLTRB((int)r.Left, (int)r.Top, (int)r.Right, (int)r.Bottom);
            }
            catch (ElementNotAvailableException) { }
            catch (COMException) { }
            return Rectangle.Empty;
        }

        private IntPtr OnMouse(int code, IntPtr message, IntPtr data)
        {
            const int Move = 0x200, LeftDown = 0x201, RightDown = 0x204, RightUp = 0x205;
            int msg = (int)message;
            if (code >= 0 && !_closed && (msg == Move || msg == LeftDown || msg == RightDown || msg == RightUp))
            {
                var target = _target;
                var pt = new Point(Marshal.ReadInt32(data), Marshal.ReadInt32(data, 4));
                if (msg == Move)
                {
                    bool missing = target == null || target.Button.IsEmpty;
                    bool inside = target != null && target.Bar.Contains(pt);
                    // When there is no overflow button, avoid searching the entire
                    // taskbar during unrelated mouse movement in games.
                    if ((target == null || (inside && (missing || !_insideBar))) &&
                        Environment.TickCount64 >= _nextRefresh)
                    {
                        _nextRefresh = Environment.TickCount64 + (missing ? 750 : 200);
                        Refresh();
                    }
                    _insideBar = inside;
                }
                else if (msg == RightUp)
                {
                    if (_pressed)
                    {
                        _pressed = false;
                        return 1;
                    }
                }
                else
                {
                    if (msg == RightDown)
                    {
                        _pressed = false;
                        if (_enabled && target != null && target.Button.Contains(pt) &&
                            GetAncestor(WindowFromPoint(pt), 2) == target.Shell)
                        {
                            // Act once on press. Waiting for release used to race deactivation
                            // and could lose the whole click if the cursor moved a few pixels.
                            _pressed = true;
                            if (!_ui.HasShutdownStarted) _ui.BeginInvoke(DispatcherPriority.Input, _toggle);
                            return 1;
                        }
                    }
                    if (IsWindowVisible(_flyout) && !_ui.HasShutdownStarted)
                    {
                        var window = WindowFromPoint(pt);
                        GetWindowThreadProcessId(window, out uint owner);
                        // Keep sliders, menus and popups interactive. Never eat the outside click.
                        if (owner != _pid)
                            _ui.BeginInvoke(DispatcherPriority.Input, _dismiss);
                    }
                }
            }
            return User32.CallNextHookEx(_hook, code, message, data);
        }

        public void Dispose()
        {
            _closed = true;
            _pump?.BeginInvokeShutdown(DispatcherPriority.Send);
        }
    }
}

