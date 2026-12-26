using MixerCore.DataModel;

using MixerCore.Interop;
using MixerCore.Interop.Helpers;
using MixerCore.UI.ViewModels;
using System;
using System.Diagnostics;
using System.Drawing;


namespace MixerCore.UI.Helpers
{
    public class TaskbarIconSource : IShellNotifyIconSource
    {
        enum IconKind
        {
            MixerCore,
            MixerCore_LightTheme,
            Muted,
            SpeakerZeroBars,
            SpeakerOneBar,
            SpeakerTwoBars,
            SpeakerThreeBars,
            NoDevice,
        }

        public event Action<IShellNotifyIconSource> Changed;

        public Icon Current { get; private set; }

        private readonly DeviceCollectionViewModel _collection;
        private bool _isMouseOver;
        private bool _showUpdateBadge;
        private (IconKind, uint, bool, bool, bool)? _state;

        public TaskbarIconSource(DeviceCollectionViewModel collection, AppSettings settings)
        {
            _collection = collection;
            collection.TrayPropertyChanged += CheckForUpdate;
            CheckForUpdate();
        }

        public bool ShowUpdateBadge
        {
            get => _showUpdateBadge;
            set { _showUpdateBadge = value; CheckForUpdate(); }
        }

        public void OnMouseOverChanged(bool isMouseOver)
        {
            _isMouseOver = isMouseOver;
            if (System.Windows.SystemParameters.HighContrast) CheckForUpdate();
        }

        public void CheckForUpdate()
        {
            var kind = IconKindFromDeviceCollection(_collection);
            var dpi = WindowsTaskbar.Dpi;
            bool hc = System.Windows.SystemParameters.HighContrast;
            var next = (kind, dpi, hc, hc && _isMouseOver, _showUpdateBadge);
            if (_state == next) return;
            var color = hc
                ? (_isMouseOver ? System.Windows.SystemColors.HighlightTextColor : System.Windows.SystemColors.WindowTextColor)
                : System.Windows.Media.Colors.White;
            Icon icon;
            try {
                icon = hc || kind == IconKind.Muted || kind == IconKind.NoDevice
                    ? CreateSystemIcon(kind, color, User32.GetSystemMetricsForDpi(User32.SystemMetrics.SM_CXSMICON, dpi))
                    : LoadIcon(IconKind.MixerCore);
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"System volume icon unavailable: {ex.Message}");
                icon = LoadIcon(SystemSettings.IsSystemLightTheme ? IconKind.MixerCore_LightTheme : IconKind.MixerCore);
            }
            var old = Current;
            Current = ApplyUpdateBadge(icon);
            _state = next;
            try { Changed?.Invoke(this); }
            finally { old?.Dispose(); }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        private static Icon TakeIcon(IntPtr handle)
        {
            try { using var wrapper = Icon.FromHandle(handle); return (Icon)wrapper.Clone(); }
            finally { DestroyIcon(handle); }
        }

        // Pixel-hinted coverage for the 16-DIP shell slot at 100% scaling.
        // Each row stores the top half. Reflect it to keep the curves symmetrical.
        private static Icon DrawSmallSpeaker(int bars, System.Windows.Media.Color ink)
        {
            ReadOnlySpan<byte> horn = new byte[]
            {
                0,0,0,0,0,0,0,
                0,0,0,0,0,0,0,
                0,0,0,0,0,145,236,
                0,0,0,0,145,255,255,
                0,0,0,145,255,255,255,
                225,255,255,255,255,255,255,
                255,255,255,255,255,255,255,
                255,255,255,255,255,255,255
            };
            ReadOnlySpan<byte> near = new byte[] { 250,155, 194,245, 16,255 };
            ReadOnlySpan<byte> mid = new byte[] { 248,138,0, 160,255,65, 0,236,227, 0,138,249, 0,12,255 };
            ReadOnlySpan<byte> far = new byte[] {
                217,120,0,0, 167,248,44,0, 0,197,232,0, 0,0,240,146,
                0,0,167,217, 0,0,75,248, 0,0,0,255
            };
            using var bmp = new Bitmap(16, 16, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            for (int y = 0; y < 16; y++)
            {
                int row = Math.Min(y, 15 - y);
                for (int x = 0; x < 16; x++)
                {
                    int a = x < 7 ? horn[row * 7 + x] : 0;
                    if (x >= 8 && x < 10 && row >= 5 && bars >= 1) a = near[(row - 5) * 2 + x - 8];
                    if (x >= 10 && x < 13 && row >= 3 && bars >= 2) a = mid[(row - 3) * 3 + x - 10];
                    if (x >= 12 && row >= 1 && bars >= 2)
                    {
                        int outer = far[(row - 1) * 4 + x - 12];
                        a = Math.Max(a, bars >= 3 ? outer : (int)Math.Round(Math.Sqrt(outer * 52.0)));
                    }
                    if (a != 0) bmp.SetPixel(x, y, Color.FromArgb(a, ink.R, ink.G, ink.B));
                }
            }
            return TakeIcon(bmp.GetHicon());
        }

        private static Icon CreateSystemIcon(IconKind kind, System.Windows.Media.Color ink, int size)
        {
            if (size == 16 && (int)kind >= (int)IconKind.SpeakerZeroBars && (int)kind <= (int)IconKind.SpeakerThreeBars)
                return DrawSmallSpeaker((int)kind - (int)IconKind.SpeakerZeroBars, ink);
            const int factor = 6;
            using var bitmap = new Bitmap(size * factor, size * factor, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.ScaleTransform(size * factor / 16f, size * factor / 16f);
                using var pen = new Pen(Color.FromArgb(ink.R, ink.G, ink.B), 1.48f);
                pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                pen.StartCap = pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                // Leave a margin even at 16px. Never stretch a raster icon past its edges.
                var horn = new PointF[] {
                    new(1.5f, 5.5f), new(3.65f, 5.5f), new(6.5f, 2.45f),
                    new(6.5f, 13.55f), new(3.65f, 10.5f), new(1.5f, 10.5f)
                };
                using var fill = new SolidBrush(pen.Color);
                g.FillPolygon(fill, horn);
                g.DrawPolygon(pen, horn);
                if (kind == IconKind.Muted || kind == IconKind.NoDevice)
                {
                    if (kind == IconKind.NoDevice && !System.Windows.SystemParameters.HighContrast)
                        pen.Color = Color.FromArgb(255, 90, 90);
                    g.DrawLine(pen, 9.65f, 5.85f, 13.95f, 10.15f);
                    g.DrawLine(pen, 9.65f, 10.15f, 13.95f, 5.85f);
                }
                else
                {
                    int count = (int)kind - (int)IconKind.SpeakerZeroBars;
                    if (count >= 1) g.DrawArc(pen, 5.25f, 5.75f, 4.5f, 4.5f, -40, 80);
                    if (count >= 2) g.DrawArc(pen, 2.75f, 3.25f, 9.5f, 9.5f, -43, 86);
                    if (count >= 3) g.DrawArc(pen, 0.4f, 0.9f, 14.2f, 14.2f, -46, 92);
                }
            }
            // Resolve subpixel strokes before creating the native icon.
            using var resolved = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int sum = 0;
                Color tint = Color.Transparent;
                for (int v = 0; v < factor; v++)
                for (int u = 0; u < factor; u++)
                {
                    Color sample = bitmap.GetPixel(x * factor + u, y * factor + v);
                    sum += sample.A;
                    if (sample.A > tint.A) tint = sample;
                }
                if (sum == 0) continue;
                int alpha = Math.Min(255, (int)Math.Round(sum * 1.12 / (factor * factor)));
                resolved.SetPixel(x, y, Color.FromArgb(alpha, tint));
            }
            return TakeIcon(resolved.GetHicon());
        }

        private static Icon LoadIcon(IconKind kind)
        {
            uint dpi = WindowsTaskbar.Dpi;
            switch (kind)
            {
                case IconKind.MixerCore:
                    return IconHelper.LoadIconForTaskbar((string)System.Windows.Application.Current.Resources["MixerCoreIconDark"], dpi);
                case IconKind.MixerCore_LightTheme:
                    return IconHelper.LoadIconForTaskbar((string)System.Windows.Application.Current.Resources["MixerCoreIconLight"], dpi);
                case IconKind.Muted:
                    return IconHelper.LoadIconForTaskbar(SndVolSSO.GetPath(SndVolSSO.IconId.Muted), dpi);
                case IconKind.NoDevice:
                    return IconHelper.LoadIconForTaskbar(SndVolSSO.GetPath(SndVolSSO.IconId.NoDevice), dpi);
                case IconKind.SpeakerZeroBars:
                    return IconHelper.LoadIconForTaskbar(SndVolSSO.GetPath(SndVolSSO.IconId.SpeakerZeroBars), dpi);
                case IconKind.SpeakerOneBar:
                    return IconHelper.LoadIconForTaskbar(SndVolSSO.GetPath(SndVolSSO.IconId.SpeakerOneBar), dpi);
                case IconKind.SpeakerTwoBars:
                    return IconHelper.LoadIconForTaskbar(SndVolSSO.GetPath(SndVolSSO.IconId.SpeakerTwoBars), dpi);
                case IconKind.SpeakerThreeBars:
                    return IconHelper.LoadIconForTaskbar(SndVolSSO.GetPath(SndVolSSO.IconId.SpeakerThreeBars), dpi);
                default: throw new NotImplementedException();
            }
        }

        private Icon ApplyUpdateBadge(Icon icon)
        {
            if (!_showUpdateBadge || icon == null) return icon;

            try
            {
                using (var bmp = icon.ToBitmap())
                {
                    using (var g = System.Drawing.Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                        int dotSize = Math.Max(4, bmp.Width / 4);
                        int x = bmp.Width - dotSize - 1;
                        int y = 1;
                        using (var brush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 220, 50, 50)))
                        {
                            g.FillEllipse(brush, x, y, dotSize, dotSize);
                        }
                    }
                    var newIcon = TakeIcon(bmp.GetHicon());
                    icon.Dispose();
                    return newIcon;
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"TaskbarIconSource: Badge overlay failed — {ex.Message}");
                return icon;
            }
        }

        private static IconKind IconKindFromDeviceCollection(DeviceCollectionViewModel collectionViewModel)
        {
            if (collectionViewModel.Default != null)
            {
                switch (collectionViewModel.Default.IconKind)
                {
                    case DeviceViewModel.DeviceIconKind.Mute:
                        return IconKind.Muted;
                    case DeviceViewModel.DeviceIconKind.Bar0:
                        return IconKind.SpeakerZeroBars;
                    case DeviceViewModel.DeviceIconKind.Bar1:
                        return IconKind.SpeakerOneBar;
                    case DeviceViewModel.DeviceIconKind.Bar2:
                        return IconKind.SpeakerTwoBars;
                    case DeviceViewModel.DeviceIconKind.Bar3:
                        return IconKind.SpeakerThreeBars;
                    default: throw new NotImplementedException();
                }
            }
            return IconKind.NoDevice;
        }
    }
}
