using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SubLingo;

public sealed record OverlayItem(int X, int Y, int Width, int Height, string Translation);

public partial class OverlayWindow : Window
{
    public OverlayWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => MakeClickThrough();
        WindowState = WindowState.Maximized;
    }

    public void SetItems(IEnumerable<OverlayItem> items)
    {
        Dispatcher.Invoke(() =>
        {
            OverlayCanvas.Children.Clear();
            foreach (var item in items)
            {
                var x = Math.Max(0, item.X);
                var y = Math.Max(0, item.Y);
                var width = Math.Max(70, item.Width);
                var height = Math.Max(24, item.Height + 8);

                var cover = new Border
                {
                    Width = width + 12,
                    Height = height,
                    Background = new SolidColorBrush(Color.FromArgb(245, 8, 8, 8)),
                    CornerRadius = new CornerRadius(3)
                };
                Canvas.SetLeft(cover, x - 6);
                Canvas.SetTop(cover, y - 4);
                OverlayCanvas.Children.Add(cover);

                var text = new TextBlock
                {
                    Text = item.Translation,
                    Foreground = Brushes.White,
                    FontSize = Math.Clamp(height * 0.68, 15, 34),
                    FontWeight = FontWeights.SemiBold,
                    TextAlignment = TextAlignment.Center,
                    FlowDirection = FlowDirection.RightToLeft,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                var host = new Border
                {
                    Width = width + 8,
                    Height = height,
                    Child = text,
                    Padding = new Thickness(2, 0, 2, 0),
                    Background = Brushes.Transparent
                };
                Canvas.SetLeft(host, x - 4);
                Canvas.SetTop(host, y - 4);
                OverlayCanvas.Children.Add(host);
            }
        });
    }

    public void Clear() => SetItems(Array.Empty<OverlayItem>());

    private void MakeClickThrough()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW);
    }

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x20;
    private const int WS_EX_LAYERED = 0x80000;
    private const int WS_EX_TOOLWINDOW = 0x80;

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll", EntryPoint = "SetWindowLong")] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}
