using System.IO;
using System.Windows;
using System.Windows.Threading;
using SubLingo.Services;

namespace SubLingo;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer;
    private readonly ScreenCaptureService _capture = new();
    private readonly OverlayWindow _overlay = new();
    private OcrService? _ocr;
    private TranslationService? _translator;
    private bool _busy;
    private string _lastText = "";
    private readonly Dictionary<string, string> _cache = new();

    public MainWindow()
    {
        InitializeComponent();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(650) };
        _timer.Tick += async (_, _) => await ProcessFrameAsync();
        Loaded += (_, _) => UpdateDefaultCaptureSize();
        Closed += (_, _) => { _timer.Stop(); _overlay.Close(); _ocr?.Dispose(); };
    }

    private void UpdateDefaultCaptureSize()
    {
        var bounds = System.Windows.Forms.Screen.PrimaryScreen?.Bounds;
        if (bounds is null) return;
        WidthBox.Text = bounds.Width.ToString();
        HeightBox.Text = bounds.Height.ToString();
    }

    private async void StartButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var tessPath = Path.Combine(AppContext.BaseDirectory, "tessdata");
            if (!File.Exists(Path.Combine(tessPath, "eng.traineddata")))
            {
                MessageBox.Show("Missing tessdata/eng.traineddata. Follow the README setup steps.", "OCR data missing",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _ocr?.Dispose();
            _ocr = new OcrService(tessPath);
            _translator = new TranslationService(EndpointBox.Text.Trim(), ApiKeyBox.Password);
            if (!Uri.TryCreate(EndpointBox.Text.Trim(), UriKind.Absolute, out _))
                throw new InvalidOperationException("Translation endpoint URL is invalid.");

            _overlay.Show();
            _timer.Start();
            StartButton.IsEnabled = false;
            StopButton.IsEnabled = true;
            EngineStatus.Text = "OCR: ready | Translation: configured";
            StatusText.Text = "Running. Keep the subtitle area inside the selected capture rectangle.";
            await ProcessFrameAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "SubLingo", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void StopButton_Click(object sender, RoutedEventArgs e) => StopTranslation();

    private void StopTranslation()
    {
        _timer.Stop();
        _overlay.Clear();
        _overlay.Hide();
        StartButton.IsEnabled = true;
        StopButton.IsEnabled = false;
        StatusText.Text = "Stopped.";
    }

    private async Task ProcessFrameAsync()
    {
        if (_busy || _ocr is null || _translator is null) return;
        _busy = true;
        try
        {
            if (!TryReadRect(out var rect))
            {
                StatusText.Text = "Invalid capture rectangle.";
                return;
            }

            // Hide overlay during capture so the translated text is not OCR'd again.
            _overlay.Hide();
            await Task.Delay(35);
            using var bitmap = _capture.Capture(rect);
            _overlay.Show();
            var items = await Task.Run(() => _ocr.Read(bitmap));
            var subtitleItems = items
                .Where(x => !string.IsNullOrWhiteSpace(x.Text) && x.Confidence >= 35)
                .OrderBy(x => x.Bounds.Y)
                .ToList();

            if (subtitleItems.Count == 0)
            {
                _overlay.SetItems(Array.Empty<OverlayItem>());
                StatusText.Text = "Listening for on-screen English subtitles…";
                return;
            }

            var overlayItems = new List<OverlayItem>();
            foreach (var item in subtitleItems)
            {
                var source = Normalize(item.Text);
                if (source.Length < 2) continue;
                string translated;
                if (!_cache.TryGetValue(source, out translated!))
                {
                    translated = await _translator.TranslateAsync(source);
                    if (!string.IsNullOrWhiteSpace(translated))
                    {
                        _cache[source] = translated;
                        if (_cache.Count > 500) _cache.Clear();
                    }
                }
                if (string.IsNullOrWhiteSpace(translated)) continue;
                overlayItems.Add(new OverlayItem(
                    item.Bounds.X + rect.X, item.Bounds.Y + rect.Y,
                    item.Bounds.Width, item.Bounds.Height, translated));
                DetectedTextBox.Text = source;
                TranslationTextBox.Text = translated;
                _lastText = source;
            }

            _overlay.SetItems(overlayItems);
            StatusText.Text = $"Detected {overlayItems.Count} subtitle line(s).";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Error: {ex.Message}";
        }
        finally
        {
            _overlay.Show();
            _busy = false;
        }
    }

    private bool TryReadRect(out System.Drawing.Rectangle rect)
    {
        rect = System.Drawing.Rectangle.Empty;
        if (!int.TryParse(XBox.Text, out var x) || !int.TryParse(YBox.Text, out var y) ||
            !int.TryParse(WidthBox.Text, out var w) || !int.TryParse(HeightBox.Text, out var h) ||
            w <= 0 || h <= 0) return false;
        var screen = System.Windows.Forms.Screen.PrimaryScreen?.Bounds;
        if (screen is null) return false;
        x = Math.Clamp(x, 0, screen.Width - 1);
        y = Math.Clamp(y, 0, screen.Height - 1);
        w = Math.Clamp(w, 1, screen.Width - x);
        h = Math.Clamp(h, 1, screen.Height - y);
        rect = new System.Drawing.Rectangle(x, y, w, h);
        return true;
    }

    private static string Normalize(string text) =>
        string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Trim();
}
