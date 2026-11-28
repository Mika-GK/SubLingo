using System.Drawing;
using Tesseract;
using SubLingo.Models;

namespace SubLingo.Services;

public sealed class OcrService : IDisposable
{
    private readonly TesseractEngine _engine;

    public OcrService(string dataPath)
    {
        _engine = new TesseractEngine(dataPath, "eng", EngineMode.LstmOnly);
        _engine.SetVariable("preserve_interword_spaces", "1");
        _engine.SetVariable("tessedit_pageseg_mode", "11");
    }

    public IReadOnlyList<OcrLine> Read(Bitmap bitmap)
    {
        using var pix = PixConverter.ToPix(bitmap);
        using var page = _engine.Process(pix);
        var lines = new List<OcrLine>();
        using var iterator = page.GetIterator();
        iterator.Begin();
        do
        {
            var text = iterator.GetText(PageIteratorLevel.TextLine);
            if (string.IsNullOrWhiteSpace(text)) continue;
            if (iterator.TryGetBoundingBox(PageIteratorLevel.TextLine, out var box))
            {
                lines.Add(new OcrLine(text.Trim(),
                    new Rectangle(box.X1, box.Y1, box.Width, box.Height),
                    iterator.GetConfidence(PageIteratorLevel.TextLine) * 100f));
            }
        } while (iterator.Next(PageIteratorLevel.TextLine));
        return lines;
    }

    public void Dispose() => _engine.Dispose();
}
