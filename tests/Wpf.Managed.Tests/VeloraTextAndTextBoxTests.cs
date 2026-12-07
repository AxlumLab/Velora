using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Velora;
using Wpf.Platform;
using Wpf.Platform.Clipboard;
using Wpf.Platform.Dispatching;
using Wpf.Platform.Imaging;
using Wpf.Platform.Input;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using Wpf.Platform.Windowing;
using Xunit;
using PalPointF = Wpf.Platform.Rendering.PointF;

namespace Wpf.Managed.Tests;

[Collection("WpfPlatform")]
public sealed class VeloraTextAndTextBoxTests
{
    [Fact]
    public void VeloraTextLayout_SingleLine_MeasuresCorrectly()
    {
        RunWithMockPlatform((_, _, textBackend, _) =>
        {
            var layout = new VeloraTextLayout("Hello", new Typeface("sans-serif"), 20.0, textBackend: textBackend);

            Assert.Single(layout.Lines);
            Assert.Equal(50.0, layout.Bounds.Width, 3);
            Assert.True(layout.LineHeight >= 20.0);
            Assert.Equal(layout.LineHeight, layout.Bounds.Height, 3);
        });
    }

    [Fact]
    public void VeloraTextLayout_ExplicitNewlines_SplitLinesAndIncreaseBaselineY()
    {
        RunWithMockPlatform((_, _, textBackend, _) =>
        {
            var layout = new VeloraTextLayout("First\nSecond\r\nThird", new Typeface("sans-serif"), 16.0,
                textBackend: textBackend);

            Assert.Equal(3, layout.Lines.Count);
            Assert.Equal("First", layout.Lines[0].Text);
            Assert.Equal("Second", layout.Lines[1].Text);
            Assert.Equal("Third", layout.Lines[2].Text);
            Assert.True(layout.Lines[1].BaselineY > layout.Lines[0].BaselineY);
            Assert.True(layout.Lines[2].BaselineY > layout.Lines[1].BaselineY);
            Assert.Equal(3 * layout.LineHeight, layout.Bounds.Height, 3);
        });
    }

    [Fact]
    public void VeloraTextLayout_Wrapping_WrapsAtWordBoundaryAndLongWords()
    {
        RunWithMockPlatform((_, _, textBackend, _) =>
        {
            // Fixed 10px advance per glyph at fontSize 20 (MockTextBackend uses fontSize * 0.5).
            // "Alpha Beta Gamma": 5+1+4+1+5 = 16 chars => 160px total.
            // With maxWidth = 75px -> "Alpha", "Beta", "Gamma" (3 lines).
            var wordWrapped = new VeloraTextLayout(
                "Alpha Beta Gamma",
                new Typeface("sans-serif"),
                20.0,
                75.0,
                TextWrapping.Wrap,
                textBackend: textBackend);

            Assert.Equal(3, wordWrapped.Lines.Count);
            Assert.Equal("Alpha", wordWrapped.Lines[0].Text);
            Assert.Equal("Beta", wordWrapped.Lines[1].Text);
            Assert.Equal("Gamma", wordWrapped.Lines[2].Text);

            // Long single word breaks across lines when maxWidth = 45px (4 chars = 40px).
            var charWrapped = new VeloraTextLayout(
                "ABCDEFGH",
                new Typeface("sans-serif"),
                20.0,
                45.0,
                TextWrapping.Wrap,
                textBackend: textBackend);

            Assert.Equal(2, charWrapped.Lines.Count);
            Assert.Equal("ABCD", charWrapped.Lines[0].Text);
            Assert.Equal("EFGH", charWrapped.Lines[1].Text);
        });
    }

    [Fact]
    public void VeloraTextLayout_CjkLongSentence_WrapsBetweenCharactersAndSupportsHitTest()
    {
        RunWithMockPlatform((_, _, textBackend, _) =>
        {
            // MockTextBackend uses fontSize * 0.5 = 10px per char.
            // 8 CJK chars without spaces => 80px total; maxWidth = 35px wraps into 3 lines (3+3+2 chars).
            const string cjkText = "你好世界欢迎来到";
            var layout = new VeloraTextLayout(
                cjkText,
                new Typeface("sans-serif"),
                20.0,
                35.0,
                TextWrapping.Wrap,
                textBackend: textBackend);

            Assert.Equal(3, layout.Lines.Count);
            Assert.Equal("你好世", layout.Lines[0].Text);
            Assert.Equal("界欢迎", layout.Lines[1].Text);
            Assert.Equal("来到", layout.Lines[2].Text);

            var caret4 = layout.GetCaretRect(4);
            Assert.Equal(10.0, caret4.X, 3);
            Assert.Equal(layout.LineHeight, caret4.Y, 3);
            Assert.Equal(4, layout.HitTestPoint(new Point(11.0, layout.LineHeight + 4.0)));
        });
    }

    [Fact]
    public void VeloraTextLayout_MixedScriptRuns_EmitsDistinctDrawGlyphRuns()
    {
        RunWithMockPlatform((_, builder, textBackend, _) =>
        {
            textBackend.UseSplitCjkRun = true;
            var layout = new VeloraTextLayout("你好Hi", new Typeface("sans-serif"), 20.0, textBackend: textBackend);

            builder.Clear();
            layout.Render(builder, new Point(4, 8), new PaintDesc(new ColorF(1f, 1f, 1f, 1f)));

            Assert.Equal(2, builder.GlyphRuns.Count);
            Assert.Equal(2UL, builder.GlyphRuns[0].FontFace.Value);
            Assert.Equal(1UL, builder.GlyphRuns[1].FontFace.Value);
            Assert.True(builder.GlyphRuns[1].OriginX > builder.GlyphRuns[0].OriginX);
        });
    }

    [Fact]
    public void VeloraTextLayout_Alignment_OffsetsCenterAndRight()
    {
        RunWithMockPlatform((_, _, textBackend, _) =>
        {
            var centered = new VeloraTextLayout(
                "Hi\nWorld",
                new Typeface("sans-serif"),
                20.0,
                100.0,
                TextWrapping.Wrap,
                TextAlignment.Center,
                textBackend: textBackend);

            // "Hi" = 20px inside 100px => offsetX = 40px.
            Assert.Equal(40.0, centered.Lines[0].OffsetX, 3);
            Assert.Equal(25.0, centered.Lines[1].OffsetX, 3);

            var right = new VeloraTextLayout(
                "Hi",
                new Typeface("sans-serif"),
                20.0,
                100.0,
                TextWrapping.Wrap,
                TextAlignment.Right,
                textBackend: textBackend);

            Assert.Equal(80.0, right.Lines[0].OffsetX, 3);
        });
    }

    [Fact]
    public void VeloraTextLayout_CaretRectAndHitTestPoint_RoundTrip()
    {
        RunWithMockPlatform((_, _, textBackend, _) =>
        {
            var layout = new VeloraTextLayout("ABC\nDEF", new Typeface("sans-serif"), 20.0, textBackend: textBackend);
            // Each char advance = 10px. "ABC" indices 0..3, '\n' at 3, "DEF" starts at index 4..7.
            var c0 = layout.GetCaretRect(0);
            var c2 = layout.GetCaretRect(2);
            var c4 = layout.GetCaretRect(4);

            Assert.Equal(0.0, c0.X, 3);
            Assert.Equal(20.0, c2.X, 3);
            Assert.Equal(0.0, c2.Y, 3);
            Assert.Equal(0.0, c4.X, 3);
            Assert.Equal(layout.LineHeight, c4.Y, 3);

            Assert.Equal(2, layout.HitTestPoint(new Point(21.0, 4.0)));
            Assert.Equal(5, layout.HitTestPoint(new Point(11.0, layout.LineHeight + 4.0)));
            Assert.Equal(7, layout.HitTestPoint(new Point(999.0, layout.LineHeight * 3)));
        });
    }

    [Fact]
    public void TextBlock_MultiLineAndWrap_RendersMultipleGlyphRuns()
    {
        RunWithMockPlatform((_, builder, _, _) =>
        {
            var tb = new TextBlock
            {
                Text = "Line1\nLine2 wraps further",
                FontSize = 20,
                TextWrapping = TextWrapping.Wrap,
                Width = 80
            };

            tb.Measure(new Size(80, 200));
            tb.Arrange(new Rect(0, 0, 80, 200));

            Assert.True(tb.DesiredSize.Height >= 40);

            builder.Clear();
            VeloraVisualRenderer.RenderRoot(tb, new MockRenderBackend(builder), new SurfaceId(1),
                new ColorF(1f, 1f, 1f, 1f));

            Assert.True(builder.GlyphRuns.Count >= 3, $"Expected >= 3 glyph runs, got {builder.GlyphRuns.Count}");
        });
    }

    [Fact]
    public void TextBox_FocusTypingBackspaceNavigationClipboardAndRender_WorkEndToEnd()
    {
        RunWithMockPlatform((windowBackend, builder, _, clipboard) =>
        {
            var textBox = new TextBox
            {
                Width = 220,
                Height = 32,
                FontSize = 16,
                Padding = new Thickness(6, 4, 6, 4)
            };

            var root = new StackPanel { Margin = new Thickness(12) };
            root.Children.Add(textBox);

            var window = new Window
            {
                Title = "TextBox Edit Test",
                Width = 320,
                Height = 200,
                Content = root
            };

            window.Show();
            var sink = windowBackend.LastSink!;
            WindowId winId = new(1);
            sink.OnFocusChanged(winId, true);

            // Click TextBox to focus
            var center = textBox.TranslatePoint(new Point(textBox.ActualWidth / 2, textBox.ActualHeight / 2), window);
            sink.OnPointerEvent(winId,
                new PointerInputEvent(PointerEventKind.ButtonDown, PointerButton.Left, (float)center.X, (float)center.Y,
                    0f, 0f, KeyModifiers.None, 10));
            sink.OnPointerEvent(winId,
                new PointerInputEvent(PointerEventKind.ButtonUp, PointerButton.Left, (float)center.X, (float)center.Y,
                    0f, 0f, KeyModifiers.None, 20));
            Assert.True(textBox.IsKeyboardFocused);

            // Type "Hello"
            sink.OnTextInput(winId, "Hello");
            Assert.Equal("Hello", textBox.Text);
            Assert.Equal(5, textBox.CaretIndex);

            // Backspace -> "Hell"
            SendKey(sink, winId, Key.Back, KeyModifiers.None, 30);
            Assert.Equal("Hell", textBox.Text);
            Assert.Equal(4, textBox.CaretIndex);

            // Left + '!' -> "Hel!l"
            SendKey(sink, winId, Key.Left, KeyModifiers.None, 40);
            Assert.Equal(3, textBox.CaretIndex);
            sink.OnTextInput(winId, "!");
            Assert.Equal("Hel!l", textBox.Text);
            Assert.Equal(4, textBox.CaretIndex);

            // Delete removes trailing 'l' -> "Hel!"
            SendKey(sink, winId, Key.Delete, KeyModifiers.None, 50);
            Assert.Equal("Hel!", textBox.Text);

            // Home -> caret 0, End -> caret 4
            SendKey(sink, winId, Key.Home, KeyModifiers.None, 60);
            Assert.Equal(0, textBox.CaretIndex);
            SendKey(sink, winId, Key.End, KeyModifiers.None, 70);
            Assert.Equal(4, textBox.CaretIndex);

            // Ctrl+A + Ctrl+C + End + Ctrl+V -> "Hel!Hel!"
            SendKey(sink, winId, Key.A, KeyModifiers.Control, 80);
            SendKey(sink, winId, Key.C, KeyModifiers.Control, 90);
            Assert.Equal("Hel!", clipboard.GetText());
            SendKey(sink, winId, Key.End, KeyModifiers.None, 100);
            SendKey(sink, winId, Key.V, KeyModifiers.Control, 110);
            Assert.Equal("Hel!Hel!", textBox.Text);

            // Click near start -> CaretIndex moves back to 0 via HitTestPoint
            var leftClick = textBox.TranslatePoint(new Point(2, textBox.ActualHeight / 2), window);
            sink.OnPointerEvent(winId,
                new PointerInputEvent(PointerEventKind.ButtonDown, PointerButton.Left, (float)leftClick.X,
                    (float)leftClick.Y, 0f, 0f, KeyModifiers.None, 120));
            sink.OnPointerEvent(winId,
                new PointerInputEvent(PointerEventKind.ButtonUp, PointerButton.Left, (float)leftClick.X,
                    (float)leftClick.Y, 0f, 0f, KeyModifiers.None, 130));
            Assert.Equal(0, textBox.CaretIndex);

            // Render visual tree -> records both DrawGlyphRun (text) and DrawRect (focus caret)
            window.UpdateLayout();
            builder.Clear();
            VeloraVisualRenderer.RenderRoot(window, new MockRenderBackend(builder), new SurfaceId(2),
                new ColorF(1f, 1f, 1f, 1f));
            Assert.NotEmpty(builder.GlyphRuns);
            Assert.Contains(builder.Rects, r => r.Width > 0 && r.Width <= 3f && r.Height > 4f);

            window.Close();
        });
    }

    private static void SendKey(IWindowEventSink sink, WindowId winId, Key key, KeyModifiers modifiers, uint timestamp)
    {
        var vk = KeyInterop.VirtualKeyFromKey(key);
        sink.OnKeyEvent(winId, new KeyInputEvent(KeyEventKind.Down, (uint)vk, 0, false, modifiers, timestamp));
        sink.OnKeyEvent(winId,
            new KeyInputEvent(KeyEventKind.Up, (uint)vk, 0, false, KeyModifiers.None, timestamp + 1));
    }

    private static void RunWithMockPlatform(
        Action<MockWindowBackend, RecordingDisplayListBuilder, MockTextBackend, MockClipboardBackend> body)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            var windowBackend = new MockWindowBackend();
            var builder = new RecordingDisplayListBuilder();
            var renderBackend = new MockRenderBackend(builder);
            var textBackend = new MockTextBackend();
            var clipboardBackend = new MockClipboardBackend();
            var dispatcherBackend = new MockDispatcherBackend();

            WpfPlatform.Register(new MockPlatformHost(
                dispatcherBackend,
                windowBackend,
                renderBackend,
                textBackend,
                clipboardBackend));

            try
            {
                body(windowBackend, builder, textBackend, clipboardBackend);
            }
            catch (Exception ex)
            {
                captured = ex;
            }
            finally
            {
                WpfPlatform.Reset();
            }
        });
        thread.Start();
        Assert.True(thread.Join(15_000), "Text test STA thread timed out.");

        if (captured != null) ExceptionDispatchInfo.Capture(captured).Throw();
    }

    private sealed class MockPlatformHost(
        IDispatcherBackend dispatcher,
        IWindowBackend windows,
        IRenderBackend rendering,
        ITextBackend text,
        IClipboardBackend clipboard) : IPlatformHost
    {
        public uint AbiVersion => 1;
        public IDispatcherBackend Dispatcher => dispatcher;
        public IWindowBackend Windows => windows;
        public IRenderBackend Rendering => rendering;
        public ITextBackend Text => text;
        public IImageBackend Imaging => throw new NotSupportedException();
        public IClipboardBackend Clipboard => clipboard;

        public void Initialize()
        {
        }

        public void Shutdown()
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class MockClipboardBackend : IClipboardBackend
    {
        private string? _text;

        public string? GetText()
        {
            return _text;
        }

        public void SetText(string text)
        {
            _text = text;
        }

        public void Clear()
        {
            _text = null;
        }
    }

    private sealed class MockDispatcherBackend : IDispatcherBackend
    {
        public void RunEventLoop(Action onTick)
        {
            onTick();
        }

        public void RequestExit()
        {
        }

        public void WakeUp()
        {
        }

        public ulong ScheduleTimer(ulong delayMs, Action callback)
        {
            return 1;
        }

        public void CancelTimer(ulong timerId)
        {
        }
    }

    private sealed class MockWindowBackend : IWindowBackend
    {
        public IWindowEventSink? LastSink { get; private set; }

        public WindowId CreateWindow(in WindowCreateOptions options, IWindowEventSink eventSink)
        {
            LastSink = eventSink;
            return new WindowId(1);
        }

        public void DestroyWindow(WindowId window)
        {
        }

        public void SetTitle(WindowId window, string title)
        {
        }

        public void SetSize(WindowId window, int logicalWidth, int logicalHeight)
        {
        }

        public void Show(WindowId window)
        {
        }

        public void Hide(WindowId window)
        {
        }

        public void RequestRedraw(WindowId window)
        {
        }

        public void SetCursor(WindowId window, CursorKind cursor)
        {
        }

        public WindowMetrics GetMetrics(WindowId window)
        {
            return new WindowMetrics(800, 600, 1.0f, 1.0f);
        }
    }

    private sealed class MockTextBackend : ITextBackend
    {
        public bool UseSplitCjkRun { get; set; }

        public FontFaceId ResolveFont(in FontRequest request)
        {
            return new FontFaceId(1);
        }

        public void ReleaseFont(FontFaceId fontFace)
        {
        }

        public FontMetrics GetFontMetrics(FontFaceId fontFace)
        {
            return new FontMetrics(800, 200, 100, 700, 500, 1000);
        }

        public PositionedGlyph[] ShapeText(FontFaceId fontFace, float fontSize, ReadOnlySpan<char> text)
        {
            var advance = fontSize * 0.5f;
            var glyphs = new PositionedGlyph[text.Length];
            for (var i = 0; i < text.Length; i++) glyphs[i] = new PositionedGlyph(text[i], advance, 0f, 0f);
            return glyphs;
        }

        public ShapedTextRun[] ShapeTextRuns(FontFaceId primaryFontFace, float fontSize, ReadOnlySpan<char> text)
        {
            if (!UseSplitCjkRun || text.IsEmpty)
                return [new ShapedTextRun(primaryFontFace, ShapeText(primaryFontFace, fontSize, text))];

            var advance = fontSize * 0.5f;
            var runs = new List<ShapedTextRun>();
            var start = 0;
            while (start < text.Length)
            {
                var isCjk = text[start] is >= (char)0x4E00 and <= (char)0x9FFF;
                var face = isCjk ? new FontFaceId(2) : primaryFontFace;
                var end = start + 1;
                while (end < text.Length && (text[end] >= 0x4E00 && text[end] <= 0x9FFF) == isCjk) end++;

                var glyphs = new PositionedGlyph[end - start];
                for (var i = 0; i < glyphs.Length; i++)
                    glyphs[i] = new PositionedGlyph(text[start + i], advance, 0f, 0f);
                runs.Add(new ShapedTextRun(face, glyphs));
                start = end;
            }

            return [.. runs];
        }
    }

    private sealed class MockRenderBackend(RecordingDisplayListBuilder builder) : IRenderBackend
    {
        private ulong _nextId = 1;

        public SurfaceId CreateSurfaceForWindow(WindowId window)
        {
            return new SurfaceId(_nextId++);
        }

        public void ResizeSurface(SurfaceId surface, int physicalWidth, int physicalHeight)
        {
        }

        public void DestroySurface(SurfaceId surface)
        {
        }

        public IDisplayListBuilder CreateDisplayListBuilder()
        {
            return builder;
        }

        public void DestroyDisplayList(DisplayListId displayList)
        {
        }

        public PathId CreatePath()
        {
            return new PathId(_nextId++);
        }

        public void DestroyPath(PathId path)
        {
        }

        public void Present(SurfaceId surface, DisplayListId displayList)
        {
        }
    }

    private sealed class RecordingDisplayListBuilder : IDisplayListBuilder
    {
        public List<GlyphRunDesc> GlyphRuns { get; } = new();
        public List<RectF> Rects { get; } = new();

        public void Save()
        {
        }

        public void SaveLayer(in RectF bounds, float opacity)
        {
        }

        public void Restore()
        {
        }

        public void Translate(float dx, float dy)
        {
        }

        public void Scale(float sx, float sy)
        {
        }

        public void Transform(in Matrix3x2F matrix)
        {
        }

        public void ClipRect(in RectF rect, ClipOp op = ClipOp.Intersect)
        {
        }

        public void ClipRoundedRect(in RoundedRectF rrect, ClipOp op = ClipOp.Intersect)
        {
        }

        public void Clear(in ColorF color)
        {
        }

        public void DrawRect(in RectF rect, in PaintDesc paint)
        {
            Rects.Add(rect);
        }

        public void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint)
        {
            Rects.Add(rrect.Rect);
        }

        public void DrawLine(in PalPointF p0, in PalPointF p1, in PaintDesc paint)
        {
        }

        public void DrawPath(PathId path, in PaintDesc paint)
        {
        }

        public void DrawImage(ImageId image, in RectF srcRect, in RectF dstRect, float opacity)
        {
        }

        public void DrawGlyphRun(in GlyphRunDesc glyphRun, in PaintDesc paint)
        {
            GlyphRuns.Add(glyphRun);
        }

        public DisplayListId Build()
        {
            return new DisplayListId(1);
        }

        public void Dispose()
        {
        }

        public void Clear()
        {
            GlyphRuns.Clear();
            Rects.Clear();
        }
    }
}