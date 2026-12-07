using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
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
public sealed class PresentationFrameworkTests
{
    [Fact]
    public void Window_Border_StackPanel_TextBlock_Button_LayoutClickAndRender()
    {
        RunOnStaThread(() =>
        {
            var windowBackend = new RecordingWindowBackend();
            var builder = new RecordingDisplayListBuilder();
            var renderBackend = new RecordingRenderBackend(builder);
            var textBackend = new RecordingTextBackend();
            var dispatcherBackend = new PumpDispatcherBackend();

            WpfPlatform.Register(new MockFrameworkPlatformHost(
                dispatcherBackend,
                windowBackend,
                renderBackend,
                textBackend));

            try
            {
                var clicks = 0;
                var label = new TextBlock
                {
                    Text = "Clicked 0 times",
                    FontSize = 20,
                    Foreground = Brushes.Black
                };
                var button = new Button
                {
                    Content = "Click Me",
                    Width = 160,
                    Height = 44
                };
                button.Click += (_, _) => label.Text = $"Clicked {++clicks} times";

                var panel = new StackPanel { Margin = new Thickness(24) };
                panel.Children.Add(label);
                panel.Children.Add(button);

                var border = new Border
                {
                    Padding = new Thickness(16),
                    CornerRadius = new CornerRadius(6),
                    Background = new SolidColorBrush(Color.FromRgb(245, 247, 250)),
                    Child = panel
                };

                var window = new Window
                {
                    Title = "Hello Xplat Window",
                    Width = 800,
                    Height = 600,
                    Background = Brushes.White,
                    Content = border
                };

                var closingCalled = false;
                var closedCalled = false;
                var allowClose = false;
                window.Closing += (_, e) =>
                {
                    closingCalled = true;
                    if (!allowClose) e.Cancel = true;
                };
                window.Closed += (_, _) => closedCalled = true;

                window.Show();

                Assert.Equal("Hello Xplat Window", windowBackend.LastCreatedTitle);
                Assert.True(windowBackend.Shown);
                Assert.Equal(new Size(800, 600), border.RenderSize);
                Assert.Equal(160, button.ActualWidth);
                Assert.Equal(44, button.ActualHeight);
                Assert.True(label.DesiredSize.Width > 0);
                Assert.True(label.DesiredSize.Height > 0);

                var source = PresentationSource.FromVisual(window) as VeloraPresentationSource;
                Assert.NotNull(source);

                source!.RenderFrame();
                Assert.True(builder.RectCalls.Count >= 2);
                Assert.True(builder.RoundedRectCalls.Count >= 1);
                Assert.True(builder.GlyphRunCalls.Count >= 2);

                window.Title = "Updated Title";
                Assert.Equal("Updated Title", windowBackend.LastTitle);

                window.Width = 920;
                Assert.Equal((920, 600), windowBackend.LastSize);

                button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
                Assert.Equal(1, clicks);
                Assert.Equal("Clicked 1 times", label.Text);

                var beforeReRenderGlyphCount = builder.GlyphRunCalls.Count;
                source.RenderFrame();
                Assert.True(builder.GlyphRunCalls.Count > beforeReRenderGlyphCount);

                // First Close cancelled by Closing handler.
                window.Close();
                Assert.True(closingCalled);
                Assert.False(closedCalled);
                Assert.False(source.IsDisposed);

                // Second Close succeeds and disposes VeloraPresentationSource.
                allowClose = true;
                window.Close();
                Assert.True(closedCalled);
                Assert.True(source.IsDisposed);
                Assert.True(windowBackend.Destroyed);
            }
            finally
            {
                WpfPlatform.Reset();
            }
        });
    }

    [Fact]
    public void Application_RunAndShutdown_DrivesDispatcherAndClosesWindow()
    {
        RunOnStaThread(() =>
        {
            var windowBackend = new RecordingWindowBackend();
            var builder = new RecordingDisplayListBuilder();
            var renderBackend = new RecordingRenderBackend(builder);
            var textBackend = new RecordingTextBackend();
            var dispatcherBackend = new PumpDispatcherBackend();

            WpfPlatform.Register(new MockFrameworkPlatformHost(
                dispatcherBackend,
                windowBackend,
                renderBackend,
                textBackend));

            try
            {
                var app = new Application
                {
                    ShutdownMode = ShutdownMode.OnLastWindowClose
                };

                var appExited = false;
                app.Exit += (_, _) => appExited = true;

                var label = new TextBlock { Text = "Initial", FontSize = 18 };
                var button = new Button { Content = "Quit", Width = 120, Height = 36 };
                var panel = new StackPanel();
                panel.Children.Add(label);
                panel.Children.Add(button);

                var window = new Window
                {
                    Title = "App Lifecycle",
                    Width = 640,
                    Height = 480,
                    Content = new Border { Child = panel }
                };

                var windowClosed = false;
                window.Closed += (_, _) => windowClosed = true;
                button.Click += (_, _) =>
                {
                    label.Text = "Closing";
                    window.Close();
                };

                Dispatcher.CurrentDispatcher.BeginInvoke(
                    DispatcherPriority.ApplicationIdle,
                    new Action(() => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button))));

                var exitCode = app.Run(window);

                Assert.Equal(0, exitCode);
                Assert.Equal("Closing", label.Text);
                Assert.True(windowClosed);
                Assert.True(appExited);
                Assert.True(dispatcherBackend.ExitRequested);
            }
            finally
            {
                WpfPlatform.Reset();
                RestorePreloadedResourcePackage();
            }
        });
    }

    private static void RestorePreloadedResourcePackage()
    {
        var presentationCore = typeof(UIElement).Assembly;
        var presentationFramework = typeof(Application).Assembly;
        var baseUriHelper = presentationCore.GetType("System.Windows.Navigation.BaseUriHelper", throwOnError: true)!;
        var preloadedPackages = presentationCore.GetType("MS.Internal.IO.Packaging.PreloadedPackages", throwOnError: true)!;
        var resourceContainerType = presentationFramework.GetType("MS.Internal.AppModel.ResourceContainer", throwOnError: true)!;
        var packAppBaseUri = (Uri)baseUriHelper.GetProperty("PackAppBaseUri", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!.GetValue(null)!;
        var packageUri = System.IO.Packaging.PackUriHelper.GetPackageUri(packAppBaseUri);
        var getPackage = preloadedPackages.GetMethod("GetPackage", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic, [typeof(Uri)])!;
        if (getPackage.Invoke(null, [packageUri]) is null)
        {
            var addPackage = preloadedPackages.GetMethod("AddPackage", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic, [typeof(Uri), typeof(System.IO.Packaging.Package), typeof(bool)])!;
            var container = Activator.CreateInstance(resourceContainerType, nonPublic: true)!;
            addPackage.Invoke(null, [packageUri, container, true]);
        }
    }

    [Fact]
    public void VeloraPresentationSource_PointerMoveDownUp_TriggersButtonClickWithoutWin32()
    {
        RunOnStaThread(() =>
        {
            var windowBackend = new RecordingWindowBackend();
            var builder = new RecordingDisplayListBuilder();
            var renderBackend = new RecordingRenderBackend(builder);
            var textBackend = new RecordingTextBackend();
            var dispatcherBackend = new PumpDispatcherBackend();

            WpfPlatform.Register(new MockFrameworkPlatformHost(
                dispatcherBackend,
                windowBackend,
                renderBackend,
                textBackend));

            try
            {
                var clicks = 0;
                var button = new Button
                {
                    Content = "Hit Me",
                    Width = 200,
                    Height = 60,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top
                };
                button.Click += (_, _) => clicks++;

                var window = new Window
                {
                    Title = "Pointer Test",
                    Width = 400,
                    Height = 300,
                    Content = button
                };

                window.Show();
                Assert.NotNull(windowBackend.LastSink);

                var sink = windowBackend.LastSink!;
                WindowId windowId = new(1);

                sink.OnPointerEvent(windowId, new PointerInputEvent(
                    PointerEventKind.Moved, PointerButton.None, 50f, 30f, 0f, 0f, KeyModifiers.None, 10));
                sink.OnPointerEvent(windowId, new PointerInputEvent(
                    PointerEventKind.ButtonDown, PointerButton.Left, 50f, 30f, 0f, 0f, KeyModifiers.None, 20));
                sink.OnPointerEvent(windowId, new PointerInputEvent(
                    PointerEventKind.ButtonUp, PointerButton.Left, 50f, 30f, 0f, 0f, KeyModifiers.None, 30));

                Assert.Equal(1, clicks);
                window.Close();
            }
            finally
            {
                WpfPlatform.Reset();
            }
        });
    }

    [Fact]
    public void SystemParameters_SystemColors_SystemFonts_AndStubDialogs_WorkWithoutWin32()
    {
        Assert.True(SystemParameters.PrimaryScreenWidth >= 1920);
        Assert.True(SystemParameters.PrimaryScreenHeight >= 1080);
        Assert.Equal(new Thickness(0), SystemParameters.WindowNonClientFrameThickness);
        Assert.Equal("sans-serif", SystemFonts.MessageFontFamily.Source);
        Assert.Equal(Colors.White, SystemColors.WindowColor);
        Assert.Equal(Colors.Black, SystemColors.WindowTextColor);
        Assert.Equal(MessageBoxResult.OK, MessageBox.Show("Headless test message"));

        var openDialog = new OpenFileDialog();
        Assert.Equal(false, openDialog.ShowDialog());
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        })
        {
            IsBackground = true
        };
        thread.Start();
        Assert.True(thread.Join(10_000), "STA UI test thread timed out.");
        if (captured != null) throw new Exception("UI thread test failed", captured);
    }

    private sealed class PumpDispatcherBackend : IDispatcherBackend
    {
        private readonly object _lock = new();
        private bool _exiting;
        private ulong _nextTimerId = 1;

        public bool ExitRequested { get; private set; }

        public void RunEventLoop(Action onTick)
        {
            _exiting = false;
            while (true)
            {
                onTick();

                lock (_lock)
                {
                    if (_exiting) break;

                    Monitor.Wait(_lock, 15);
                }
            }
        }

        public void RequestExit()
        {
            lock (_lock)
            {
                ExitRequested = true;
                _exiting = true;
                Monitor.PulseAll(_lock);
            }
        }

        public void WakeUp()
        {
            lock (_lock)
            {
                Monitor.PulseAll(_lock);
            }
        }

        public ulong ScheduleTimer(ulong delayMs, Action callback)
        {
            var id = _nextTimerId++;
            _ = Task.Delay((int)Math.Min(delayMs, int.MaxValue)).ContinueWith(_ => callback());
            return id;
        }

        public void CancelTimer(ulong timerId)
        {
        }
    }

    private sealed class RecordingWindowBackend : IWindowBackend
    {
        public IWindowEventSink? LastSink { get; private set; }
        public string? LastCreatedTitle { get; private set; }
        public string? LastTitle { get; private set; }
        public (int Width, int Height) LastSize { get; private set; }
        public bool Shown { get; private set; }
        public bool Destroyed { get; private set; }

        public CursorKind LastCursor { get; private set; }

        public WindowId CreateWindow(in WindowCreateOptions options, IWindowEventSink sink)
        {
            LastSink = sink;
            LastCreatedTitle = options.Title;
            LastTitle = options.Title;
            LastSize = (options.Width, options.Height);
            return new WindowId(1);
        }

        public void DestroyWindow(WindowId window)
        {
            Destroyed = true;
        }

        public void SetTitle(WindowId window, string title)
        {
            LastTitle = title;
        }

        public void SetSize(WindowId window, int logicalWidth, int logicalHeight)
        {
            LastSize = (logicalWidth, logicalHeight);
        }

        public void Show(WindowId window)
        {
            Shown = true;
        }

        public void Hide(WindowId window)
        {
            Shown = false;
        }

        public void RequestRedraw(WindowId window)
        {
        }

        public void SetCursor(WindowId window, CursorKind cursor)
        {
            LastCursor = cursor;
        }

        public WindowMetrics GetMetrics(WindowId window)
        {
            return new WindowMetrics(LastSize.Width, LastSize.Height, 1.0f, 1.0f);
        }
    }

    private sealed class RecordingDisplayListBuilder : IDisplayListBuilder
    {
        public List<(RectF Rect, PaintDesc Paint)> RectCalls { get; } = [];
        public List<(RoundedRectF Rect, PaintDesc Paint)> RoundedRectCalls { get; } = [];
        public List<(GlyphRunDesc Run, PaintDesc Paint)> GlyphRunCalls { get; } = [];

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
            RectCalls.Add((rect, paint));
        }

        public void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint)
        {
            RoundedRectCalls.Add((rrect, paint));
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
            GlyphRunCalls.Add((glyphRun, paint));
        }

        public DisplayListId Build()
        {
            return new DisplayListId(1);
        }

        public void Dispose()
        {
        }
    }

    private sealed class RecordingRenderBackend(RecordingDisplayListBuilder builder) : IRenderBackend
    {
        public SurfaceId CreateSurfaceForWindow(WindowId window)
        {
            return new SurfaceId(1);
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
            return new PathId(1);
        }

        public void DestroyPath(PathId path)
        {
        }

        public void Present(SurfaceId surface, DisplayListId displayList)
        {
        }
    }

    private sealed class RecordingTextBackend : ITextBackend
    {
        public FontFaceId ResolveFont(in FontRequest request)
        {
            return new FontFaceId(99);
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
            var glyphs = new PositionedGlyph[text.Length];
            for (var i = 0; i < text.Length; i++)
                glyphs[i] = new PositionedGlyph((uint)(text[i] + 100), fontSize * 0.55f, 0f, 0f);
            return glyphs;
        }
    }

    private sealed class MockFrameworkPlatformHost(
        IDispatcherBackend dispatcher,
        IWindowBackend windows,
        IRenderBackend rendering,
        ITextBackend text) : IPlatformHost
    {
        public uint AbiVersion => 1;
        public IDispatcherBackend Dispatcher => dispatcher;
        public IWindowBackend Windows => windows;
        public IRenderBackend Rendering => rendering;
        public ITextBackend Text => text;
        public IImageBackend Imaging => throw new NotSupportedException();
        public IClipboardBackend Clipboard => throw new NotSupportedException();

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
}