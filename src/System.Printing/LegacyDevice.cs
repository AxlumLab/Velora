using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace System.Printing { public interface ILegacyDevice {
void PopClip();
void PopTransform();
void PushClip(Geometry clipGeometry);
void PushTransform(Matrix transform);
int StartDocument(string printerName, string jobName, string filename, byte[] devmode);
void StartDocumentWithoutCreatingDC(string printerName, string jobName, string filename);
void EndDocument();
void CreateDeviceContext(string printerName, string jobName, byte[] devmode);
void DeleteDeviceContext();
String ExtEscGetName();
bool ExtEscMXDWPassThru();
void StartPage(byte[] devmode, int rasterizationDPI);
void DrawGeometry(Brush brush, Pen pen, Brush strokeBrush, Geometry geometry);
void DrawImage(BitmapSource source, Byte[] buffer, Rect rc);
void DrawGlyphRun(Brush foreground, GlyphRun glyphRun);
void Comment(string message);
void EndPage();
} }
