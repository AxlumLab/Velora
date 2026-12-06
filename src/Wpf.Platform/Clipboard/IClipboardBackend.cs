namespace Wpf.Platform.Clipboard;

public interface IClipboardBackend
{
    string? GetText();
    void SetText(string text);
    void Clear();
}