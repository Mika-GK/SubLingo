# SubLingo — Live Subtitle Translator (MVP)

A Windows WPF prototype that:
- captures a configurable rectangle on the **primary monitor**
- detects English text with Tesseract OCR
- translates it to Persian through a LibreTranslate-compatible HTTP endpoint
- draws a click-through, always-on-top overlay over the detected subtitle position

## Requirements
- Windows 10/11
- .NET 8 SDK
- Internet access if your translation server is online
- English Tesseract trained data (`eng.traineddata`)

## Setup
1. Install the .NET 8 SDK.
2. Download `eng.traineddata` from the official Tesseract tessdata repository:
   `https://github.com/tesseract-ocr/tessdata/raw/main/eng.traineddata`
3. Create a folder named `tessdata` beside `SubLingo.csproj` and place `eng.traineddata` inside it.
4. Configure a LibreTranslate-compatible endpoint. The default is `http://localhost:5000/translate`.
   You can use a self-hosted LibreTranslate server, or enter another compatible endpoint in the app.
5. Build and run:
   ```powershell
   dotnet restore
   dotnet build -c Release
   dotnet run
   ```

## How to use
1. Start the app.
2. Set the capture rectangle around the subtitle strip. Coordinates are relative to the primary monitor.
3. Set the translation endpoint and optional API key.
4. Press Start. The overlay will cover detected English lines and display Persian translations.
5. Press Stop to remove the overlay.

## Current MVP limitations
- Captures the primary monitor only; multi-monitor selection UI is not implemented yet.
- Capture coordinates are manually entered; drag-to-select region is planned.
- OCR runs periodically, so first-time subtitles can appear with a short delay.
- The overlay currently uses a dark cover rectangle. Exact background reconstruction is impossible for arbitrary video frames; the cover is optimized for typical subtitle strips with dark/letterboxed backgrounds.
- Some exclusive-fullscreen games may block desktop overlays. Use borderless/windowed mode.
- Protected video/DRM surfaces may appear black to screen capture.
- The app currently handles English text burned into the image. Extracting selectable soft-subtitle tracks directly is a future optimization.
- Translation endpoint must implement the LibreTranslate `/translate` request/response format.
- The prototype does not yet have a dedicated local/offline translation model.

## Privacy
Captured frames are processed locally by Tesseract. Only recognized subtitle text is sent to the configured translation endpoint. Use a trusted endpoint or self-hosted translator if privacy matters.

## Next development milestones
1. Drag-to-select capture region and multi-monitor support.
2. Better subtitle tracking, duplicate suppression, and line grouping.
3. Adjustable cover opacity, font, size, outline, and vertical alignment.
4. Hotkeys and pause/resume.
5. Local translation provider and optional soft-subtitle extraction.
