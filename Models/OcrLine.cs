using System.Drawing;

namespace SubLingo.Models;

public sealed record OcrLine(string Text, Rectangle Bounds, float Confidence);
