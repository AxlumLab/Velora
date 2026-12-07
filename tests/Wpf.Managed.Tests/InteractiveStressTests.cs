using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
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
using Path = System.Windows.Shapes.Path;

namespace Wpf.Managed.Tests;

[Collection("WpfPlatform")]
public sealed class InteractiveStressTests
{
    private const int VkTab = 0x09;
    private const int VkReturn = 0x0D;
    private const int VkSpace = 0x20;
    private const int VkC = 0x43;

    [Fact]
    public void PointerLifecycle_CursorSync_And_DragOutCancelClick()
    {
        RunStressTest((windowBackend, renderBackend, _) =>
        {
            var clicks = 0;
            var button = new Button
            {
                Content = "Action",
                Width = 140,
                Height = 40,
                Cursor = Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(20, 20, 0, 0)
            };
            button.Click += (_, _) => clicks++;

            var window = new Window
            {
                Title = "Pointer Lifecycle",
                Width = 400,
                Height = 300,
                Content = button
            };

            window.Show();
            var sink = windowBackend.LastSink!;
            WindowId winId = new(1);

            // 1. Full lifecycle: Entered -> Moved (hover + Hand cursor) -> Down -> Up (click) -> Moved out -> Exited
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Entered, PointerButton.None, 10f, 10f, 0f, 0f, KeyModifiers.None, 10));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, 60f, 35f, 0f, 0f, KeyModifiers.None, 20));
            Assert.True(button.IsMouseOver);
            Assert.Equal(CursorKind.Hand, windowBackend.LastCursor);

            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Left, 60f, 35f, 0f, 0f, KeyModifiers.None, 30));
            Assert.True(button.IsPressed);
            Assert.Same(button, Mouse.Captured);

            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonUp, PointerButton.Left, 60f, 35f, 0f, 0f, KeyModifiers.None, 40));
            Assert.Equal(1, clicks);
            Assert.False(button.IsPressed);
            Assert.Null(Mouse.Captured);

            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, 250f, 200f, 0f, 0f, KeyModifiers.None, 50));
            Assert.False(button.IsMouseOver);

            sink.OnRedrawRequested(winId); // drain the coalesced frame request
            var redrawsBeforeExit = windowBackend.RedrawCount;
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Exited, PointerButton.None, 250f, 200f, 0f, 0f, KeyModifiers.None, 60));
            Assert.False(button.IsMouseOver);
            Assert.True(windowBackend.RedrawCount > redrawsBeforeExit);

            // 2. Press inside -> drag outside -> release outside must NOT trigger Click
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, 60f, 35f, 0f, 0f, KeyModifiers.None, 70));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Left, 60f, 35f, 0f, 0f, KeyModifiers.None, 80));
            Assert.True(button.IsPressed);
            Assert.Same(button, Mouse.Captured);

            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, 300f, 250f, 0f, 0f, KeyModifiers.None, 90));
            Assert.Same(button, Mouse.Captured);
            Assert.False(button.IsPressed);

            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonUp, PointerButton.Left, 300f, 250f, 0f, 0f, KeyModifiers.None, 100));
            Assert.Equal(1, clicks); // unchanged
            Assert.Null(Mouse.Captured);

            // Pressing then leaving window cleanly clears hover/pressed/capture and redraws
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, 60f, 35f, 0f, 0f, KeyModifiers.None, 110));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Left, 60f, 35f, 0f, 0f, KeyModifiers.None, 120));
            Assert.True(button.IsPressed);
            sink.OnRedrawRequested(winId); // drain the coalesced frame request
            var redrawsBeforeLeave = windowBackend.RedrawCount;
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Exited, PointerButton.None, 60f, 35f, 0f, 0f, KeyModifiers.None, 130));
            Assert.False(button.IsMouseOver);
            Assert.False(button.IsPressed);
            Assert.Null(Mouse.Captured);
            Assert.Equal(MouseButtonState.Released, Mouse.LeftButton);
            Assert.True(windowBackend.RedrawCount > redrawsBeforeLeave);

            window.Close();
        });
    }

    [Fact]
    public void DoubleClick_RightMiddleButtons_Wheel_And_FocusToggle()
    {
        RunStressTest((windowBackend, _, _) =>
        {
            var doubleClicks = 0;
            var rightDowns = 0;
            var rightUps = 0;
            var middleDowns = 0;
            var wheelDeltaSum = 0;

            var button = new Button
            {
                Content = "MultiButton",
                Width = 200,
                Height = 80,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };
            button.MouseDoubleClick += (_, _) => doubleClicks++;
            button.PreviewMouseRightButtonDown += (_, _) => rightDowns++;
            button.PreviewMouseRightButtonUp += (_, _) => rightUps++;
            button.PreviewMouseDown += (_, e) =>
            {
                if (e.ChangedButton == MouseButton.Middle) middleDowns++;
            };
            button.PreviewMouseWheel += (_, e) => wheelDeltaSum += e.Delta;

            var window = new Window
            {
                Title = "Buttons & Wheel",
                Width = 400,
                Height = 300,
                Content = button
            };
            window.Show();

            var sink = windowBackend.LastSink!;
            WindowId winId = new(1);

            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, 40f, 40f, 0f, 0f, KeyModifiers.None, 100));

            // Double click within double-click window (500ms)
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Left, 40f, 40f, 0f, 0f, KeyModifiers.None, 110));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonUp, PointerButton.Left, 40f, 40f, 0f, 0f, KeyModifiers.None, 120));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Left, 40f, 40f, 0f, 0f, KeyModifiers.None, 160));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonUp, PointerButton.Left, 40f, 40f, 0f, 0f, KeyModifiers.None, 170));
            Assert.Equal(1, doubleClicks);

            // Right & Middle clicks
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Right, 40f, 40f, 0f, 0f, KeyModifiers.None, 200));
            Assert.Equal(MouseButtonState.Pressed, Mouse.RightButton);
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonUp, PointerButton.Right, 40f, 40f, 0f, 0f, KeyModifiers.None, 210));
            Assert.Equal(1, rightDowns);
            Assert.Equal(1, rightUps);
            Assert.Equal(MouseButtonState.Released, Mouse.RightButton);

            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Middle, 40f, 40f, 0f, 0f, KeyModifiers.None, 220));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonUp, PointerButton.Middle, 40f, 40f, 0f, 0f, KeyModifiers.None, 230));
            Assert.Equal(1, middleDowns);

            // Wheel
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Wheel, PointerButton.None, 40f, 40f, 0f, 1.0f, KeyModifiers.None, 240));
            Assert.Equal(120, wheelDeltaSum);

            // Focus toggle: press down then blur (OnFocusChanged(false)) cleanly resets hover/pressed + redraws
            var xplatSource = Assert.IsType<VeloraPresentationSource>(PresentationSource.FromVisual(window));
            sink.OnFocusChanged(winId, true);
            Assert.True(xplatSource.IsFocused);
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Left, 40f, 40f, 0f, 0f, KeyModifiers.None, 250));
            Assert.True(button.IsPressed);
            sink.OnRedrawRequested(winId); // drain the coalesced frame request
            var redrawsBeforeBlur = windowBackend.RedrawCount;
            sink.OnFocusChanged(winId, false);
            Assert.False(xplatSource.IsFocused);
            Assert.False(button.IsMouseOver);
            Assert.False(button.IsPressed);
            Assert.Null(Mouse.Captured);
            Assert.True(windowBackend.RedrawCount > redrawsBeforeBlur);

            sink.OnFocusChanged(winId, true);
            Assert.True(xplatSource.IsFocused);

            window.Close();
        });
    }

    [Fact]
    public void Keyboard_Tab_SpaceEnter_CtrlC_TextInput_And_InputLanguage()
    {
        RunStressTest((windowBackend, _, _) =>
        {
            var btn1Clicks = 0;
            var btn2Clicks = 0;
            var sawCtrlC = false;
            var receivedText = string.Empty;

            var btn1 = new Button { Content = "First", Width = 120, Height = 36 };
            var btn2 = new Button { Content = "Second", Width = 120, Height = 36 };
            btn1.Click += (_, _) => btn1Clicks++;
            btn2.Click += (_, _) => btn2Clicks++;

            var panel = new StackPanel();
            panel.Children.Add(btn1);
            panel.Children.Add(btn2);

            var window = new Window
            {
                Title = "Keyboard Test",
                Width = 400,
                Height = 300,
                Content = panel
            };
            window.PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.C && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control &&
                    Keyboard.IsKeyDown(Key.C)) sawCtrlC = true;
            };
            window.AddHandler(TextCompositionManager.TextInputEvent,
                new TextCompositionEventHandler((_, e) => { receivedText += e.Text; }));

            window.Show();
            var sink = windowBackend.LastSink!;
            WindowId winId = new(1);

            sink.OnFocusChanged(winId, true);
            btn1.Focus();
            Assert.True(btn1.IsKeyboardFocused);

            // Space activates btn1
            sink.OnKeyEvent(winId, new KeyInputEvent(KeyEventKind.Down, VkSpace, 57, false, KeyModifiers.None, 10));
            sink.OnKeyEvent(winId, new KeyInputEvent(KeyEventKind.Up, VkSpace, 57, false, KeyModifiers.None, 20));
            Assert.Equal(1, btn1Clicks);

            // Tab moves focus to btn2, Enter activates btn2
            sink.OnKeyEvent(winId, new KeyInputEvent(KeyEventKind.Down, VkTab, 15, false, KeyModifiers.None, 30));
            sink.OnKeyEvent(winId, new KeyInputEvent(KeyEventKind.Up, VkTab, 15, false, KeyModifiers.None, 40));
            Assert.True(btn2.IsKeyboardFocused);

            sink.OnKeyEvent(winId, new KeyInputEvent(KeyEventKind.Down, VkReturn, 28, false, KeyModifiers.None, 50));
            sink.OnKeyEvent(winId, new KeyInputEvent(KeyEventKind.Up, VkReturn, 28, false, KeyModifiers.None, 60));
            Assert.Equal(1, btn2Clicks);

            // Ctrl+C reports Control modifier and key down state
            sink.OnKeyEvent(winId, new KeyInputEvent(KeyEventKind.Down, VkC, 46, false, KeyModifiers.Control, 70));
            Assert.True(sawCtrlC);
            Assert.True(Keyboard.IsKeyDown(Key.C));
            sink.OnKeyEvent(winId, new KeyInputEvent(KeyEventKind.Up, VkC, 46, false, KeyModifiers.None, 80));
            Assert.False(Keyboard.IsKeyDown(Key.C));
            Assert.Equal(ModifierKeys.None, Keyboard.Modifiers);

            // TextInput routing
            sink.OnTextInput(winId, "Hi");
            Assert.Equal("Hi", receivedText);

            // InputLanguageManager works without Win32 HKL handles
            Assert.NotNull(InputLanguageManager.Current.CurrentInputLanguage);
            Assert.IsType<CultureInfo>(InputLanguageManager.Current.CurrentInputLanguage);

            window.Close();
        });
    }

    [Fact]
    public void WindowResize_HighDpi_MinimizeZeroSize_And_RestoreRedraw()
    {
        RunStressTest((windowBackend, renderBackend, builder) =>
        {
            var window = new Window
            {
                Title = "Resize Stress",
                Width = 600,
                Height = 400,
                Content = new Border
                {
                    Background = Brushes.LightBlue,
                    Child = new TextBlock { Text = "Scaling", FontSize = 18 }
                }
            };

            window.Show();
            var xplatSource = Assert.IsType<VeloraPresentationSource>(PresentationSource.FromVisual(window));
            var sink = windowBackend.LastSink!;
            WindowId winId = new(1);

            // 1024x768 @ 1.5x DPI
            sink.OnResized(winId, new WindowMetrics(1024, 768, 1.5f, 1.5f));
            sink.OnRedrawRequested(winId); // ResizeSurface is coalesced into the next frame
            Assert.Equal((1024, 768), renderBackend.LastResize);
            Assert.True(Math.Abs(xplatSource.LogicalSize.Width - 1024.0 / 1.5) < 0.01);
            Assert.True(Math.Abs(xplatSource.LogicalSize.Height - 768.0 / 1.5) < 0.01);

            // Minimize 0x0 must NOT call ResizeSurface(0, 0) or divide by 0
            var resizeCountBeforeMinimize = renderBackend.ResizeCalls.Count;
            sink.OnResized(winId, new WindowMetrics(0, 0, 1.5f, 1.5f));
            Assert.Equal(resizeCountBeforeMinimize, renderBackend.ResizeCalls.Count);
            Assert.All(renderBackend.ResizeCalls, sz => Assert.True(sz.Width > 0 && sz.Height > 0));

            // Restore 800x600 @ 1.0x DPI + OnRedrawRequested
            sink.OnResized(winId, new WindowMetrics(800, 600, 1.0f, 1.0f));
            Assert.Equal(new Size(800, 600), xplatSource.LogicalSize);

            var rectCountBefore = builder.RectCalls.Count;
            sink.OnRedrawRequested(winId);
            Assert.Equal((800, 600), renderBackend.LastResize);
            Assert.True(builder.RectCalls.Count > rectCountBefore);
            Assert.True(renderBackend.PresentCount > 0);

            window.Close();
        });
    }

    [Fact]
    public void TwelveStandardControls_LayoutRenderAndInteract_WithoutWin32()
    {
        RunStressTest((windowBackend, renderBackend, builder) =>
        {
            var button = new Button { Content = "Btn", Width = 100, Height = 30, ToolTip = "Button tip" };
            var checkBox = new CheckBox { Content = "Chk", Width = 100, Height = 30 };
            var radioButton = new RadioButton { Content = "Rad", Width = 100, Height = 30 };
            var slider = new Slider { Minimum = 0, Maximum = 100, Value = 25, Width = 120, Height = 24 };
            var progressBar = new ProgressBar { Minimum = 0, Maximum = 100, Value = 50, Width = 120, Height = 20 };
            var scrollViewer = new ScrollViewer
            {
                Width = 140,
                Height = 50,
                Content = new TextBlock { Text = "Line 1\nLine 2\nLine 3\nLine 4" }
            };
            var listBox = new ListBox { Width = 120, Height = 60 };
            listBox.Items.Add("Item A");
            listBox.Items.Add("Item B");
            var textBox = new TextBox { Text = "Hello", Width = 140, Height = 28 };
            var comboBox = new ComboBox { Width = 120, Height = 28 };
            comboBox.Items.Add("Choice 1");
            comboBox.Items.Add("Choice 2");
            comboBox.SelectedIndex = 0;

            var rect = new Rectangle { Width = 40, Height = 20, Fill = Brushes.Coral };
            var ellipse = new Ellipse { Width = 40, Height = 20, Fill = Brushes.Teal };
            var path = new Path
            {
                Width = 40,
                Height = 20,
                Stroke = Brushes.Navy,
                StrokeThickness = 2,
                Data = Geometry.Parse("M 0,10 L 20,0 L 40,10 Z")
            };

            var canvas = new Canvas { Width = 150, Height = 40 };
            Canvas.SetLeft(rect, 0);
            Canvas.SetLeft(ellipse, 45);
            Canvas.SetLeft(path, 90);
            canvas.Children.Add(rect);
            canvas.Children.Add(ellipse);
            canvas.Children.Add(path);

            var dock = new DockPanel { Width = 300, LastChildFill = true };
            DockPanel.SetDock(progressBar, Dock.Top);
            dock.Children.Add(progressBar);
            dock.Children.Add(slider);

            var grid = new Grid { Width = 760, Height = 560 };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var row0 = new StackPanel { Orientation = Orientation.Horizontal };
            row0.Children.Add(button);
            row0.Children.Add(checkBox);
            row0.Children.Add(radioButton);
            Grid.SetRow(row0, 0);

            var row1 = new StackPanel { Orientation = Orientation.Horizontal };
            row1.Children.Add(dock);
            row1.Children.Add(scrollViewer);
            row1.Children.Add(listBox);
            Grid.SetRow(row1, 1);

            var row2 = new StackPanel { Orientation = Orientation.Horizontal };
            row2.Children.Add(textBox);
            row2.Children.Add(comboBox);
            row2.Children.Add(canvas);
            Grid.SetRow(row2, 2);

            grid.Children.Add(row0);
            grid.Children.Add(row1);
            grid.Children.Add(row2);

            var window = new Window
            {
                Title = "12 Controls Smoke",
                Width = 800,
                Height = 600,
                Content = grid
            };

            window.Show();
            var sink = windowBackend.LastSink!;
            WindowId winId = new(1);

            // Render frame cleanly across all 12 control types + shapes + layout panels
            sink.OnRedrawRequested(winId);
            Assert.True(renderBackend.PresentCount > 0);
            Assert.True(builder.RectCalls.Count > 0);

            // Hover Button with ToolTip (exercises PopupControlService without GetCapture crash)
            var buttonCenter =
                button.TranslatePoint(new Point(button.ActualWidth / 2, button.ActualHeight / 2), window);
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, (float)buttonCenter.X, (float)buttonCenter.Y, 0f, 0f,
                KeyModifiers.None, 10));
            Assert.True(button.IsMouseOver);

            // Click CheckBox -> toggles IsChecked == true
            var checkCenter =
                checkBox.TranslatePoint(new Point(checkBox.ActualWidth / 2, checkBox.ActualHeight / 2), window);
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, (float)checkCenter.X, (float)checkCenter.Y, 0f, 0f,
                KeyModifiers.None, 20));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Left, (float)checkCenter.X, (float)checkCenter.Y, 0f, 0f,
                KeyModifiers.None, 30));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonUp, PointerButton.Left, (float)checkCenter.X, (float)checkCenter.Y, 0f, 0f,
                KeyModifiers.None, 40));
            Assert.Equal(true, checkBox.IsChecked);

            // Click RadioButton -> IsChecked == true
            var radioCenter =
                radioButton.TranslatePoint(new Point(radioButton.ActualWidth / 2, radioButton.ActualHeight / 2),
                    window);
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, (float)radioCenter.X, (float)radioCenter.Y, 0f, 0f,
                KeyModifiers.None, 50));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Left, (float)radioCenter.X, (float)radioCenter.Y, 0f, 0f,
                KeyModifiers.None, 60));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonUp, PointerButton.Left, (float)radioCenter.X, (float)radioCenter.Y, 0f, 0f,
                KeyModifiers.None, 70));
            Assert.Equal(true, radioButton.IsChecked);

            // Hover & focus TextBox
            var textBoxCenter =
                textBox.TranslatePoint(new Point(textBox.ActualWidth / 2, textBox.ActualHeight / 2), window);
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.Moved, PointerButton.None, (float)textBoxCenter.X, (float)textBoxCenter.Y, 0f, 0f,
                KeyModifiers.None, 80));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonDown, PointerButton.Left, (float)textBoxCenter.X, (float)textBoxCenter.Y, 0f, 0f,
                KeyModifiers.None, 90));
            sink.OnPointerEvent(winId, new PointerInputEvent(
                PointerEventKind.ButtonUp, PointerButton.Left, (float)textBoxCenter.X, (float)textBoxCenter.Y, 0f, 0f,
                KeyModifiers.None, 100));
            Assert.True(textBox.IsKeyboardFocused);

            window.Close();
        });
    }

    [Fact]
    public void ConsecutiveResizes_AreCoalescedIntoSingleRedrawAndSurfaceResize()
    {
        RunStressTest((windowBackend, renderBackend, _) =>
        {
            var window = new Window { Title = "Coalesce", Width = 400, Height = 300, Content = new Border() };
            window.Show();
            var sink = windowBackend.LastSink!;
            WindowId winId = new(1);
            sink.OnRedrawRequested(winId); // drain pending frame from Show()

            var redrawBefore = windowBackend.RedrawCount;
            var resizeBefore = renderBackend.ResizeCalls.Count;

            for (var i = 1; i <= 20; i++)
                sink.OnResized(winId, new WindowMetrics(400 + i * 10, 300 + i * 5, 1.0f, 1.0f));

            Assert.Equal(1, windowBackend.RedrawCount - redrawBefore);
            Assert.Equal(resizeBefore, renderBackend.ResizeCalls.Count);

            sink.OnRedrawRequested(winId);
            Assert.Equal(1, renderBackend.ResizeCalls.Count - resizeBefore);
            Assert.Equal((600, 400), renderBackend.LastResize);

            // A further frame without new resizes must not resize again.
            sink.OnRedrawRequested(winId);
            Assert.Equal(1, renderBackend.ResizeCalls.Count - resizeBefore);

            window.Close();
        });
    }

    [Fact]
    public void PointerMoveOnBlankArea_DoesNotRequestRedraw_ButHoverChangeDoes()
    {
        RunStressTest((windowBackend, renderBackend, _) =>
        {
            var button = new Button
            {
                Content = "Hover",
                Width = 140,
                Height = 40,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(20, 20, 0, 0)
            };
            var window = new Window { Title = "Hover", Width = 400, Height = 300, Content = button };
            window.Show();
            var sink = windowBackend.LastSink!;
            WindowId winId = new(1);

            static PointerInputEvent Move(float x, float y, uint t)
            {
                return new PointerInputEvent(PointerEventKind.Moved, PointerButton.None, x, y, 0f, 0f,
                    KeyModifiers.None, t);
            }

            // Establish hover on the blank area, then drain the pending frame.
            sink.OnPointerEvent(winId, Move(300f, 250f, 1));
            sink.OnRedrawRequested(winId);
            Assert.False(button.IsMouseOver);

            var redrawBefore = windowBackend.RedrawCount;
            for (var i = 0; i < 10; i++) sink.OnPointerEvent(winId, Move(300f + i, 250f - i, (uint)(10 + i)));
            Assert.Equal(redrawBefore, windowBackend.RedrawCount);

            // Entering the button changes IsMouseOver and must trigger exactly one redraw request.
            sink.OnPointerEvent(winId, Move(60f, 35f, 100));
            Assert.True(button.IsMouseOver);
            Assert.Equal(1, windowBackend.RedrawCount - redrawBefore);

            // Moving inside the same element after the frame drained requests nothing.
            sink.OnRedrawRequested(winId);
            var afterDrain = windowBackend.RedrawCount;
            sink.OnPointerEvent(winId, Move(62f, 36f, 110));
            sink.OnPointerEvent(winId, Move(64f, 37f, 120));
            Assert.Equal(afterDrain, windowBackend.RedrawCount);

            window.Close();
        });
    }

    private static void RunStressTest(Action<StressWindowBackend, StressRenderBackend, StressDisplayListBuilder> body)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            var windowBackend = new StressWindowBackend();
            var builder = new StressDisplayListBuilder();
            var renderBackend = new StressRenderBackend(builder);
            var textBackend = new StressTextBackend();
            var dispatcherBackend = new StressDispatcherBackend();

            WpfPlatform.Register(new StressPlatformHost(
                dispatcherBackend,
                windowBackend,
                renderBackend,
                textBackend));

            try
            {
                body(windowBackend, renderBackend, builder);
            }
            catch (Exception ex)
            {
                captured = ex;
            }
            finally
            {
                WpfPlatform.Reset();
            }
        })
        {
            IsBackground = true
        };
        thread.Start();
        Assert.True(thread.Join(15_000), "Stress test STA thread timed out.");
        if (captured != null) throw new Exception("InteractiveStressTests failure", captured);
    }

    private sealed class StressDispatcherBackend : IDispatcherBackend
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

    private sealed class StressWindowBackend : IWindowBackend
    {
        public IWindowEventSink? LastSink { get; private set; }
        public CursorKind LastCursor { get; private set; } = CursorKind.Default;
        public int RedrawCount { get; private set; }
        public (int Width, int Height) LastSize { get; private set; }

        public WindowId CreateWindow(in WindowCreateOptions options, IWindowEventSink sink)
        {
            LastSink = sink;
            LastSize = (options.Width, options.Height);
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
            LastSize = (logicalWidth, logicalHeight);
        }

        public void Show(WindowId window)
        {
        }

        public void Hide(WindowId window)
        {
        }

        public void RequestRedraw(WindowId window)
        {
            RedrawCount++;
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

    private sealed class StressDisplayListBuilder : IDisplayListBuilder
    {
        public List<(RectF Rect, PaintDesc Paint)> RectCalls { get; } = [];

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
            RectCalls.Add((rrect.Rect, paint));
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
        }

        public DisplayListId Build()
        {
            return new DisplayListId(1);
        }

        public void Dispose()
        {
        }
    }

    private sealed class StressRenderBackend(StressDisplayListBuilder builder) : IRenderBackend
    {
        public List<(int Width, int Height)> ResizeCalls { get; } = [];
        public (int Width, int Height) LastResize { get; private set; }
        public int PresentCount { get; private set; }

        public SurfaceId CreateSurfaceForWindow(WindowId window)
        {
            return new SurfaceId(1);
        }

        public void ResizeSurface(SurfaceId surface, int physicalWidth, int physicalHeight)
        {
            LastResize = (physicalWidth, physicalHeight);
            ResizeCalls.Add(LastResize);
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
            PresentCount++;
        }
    }

    private sealed class StressTextBackend : ITextBackend
    {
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
            var glyphs = new PositionedGlyph[text.Length];
            for (var i = 0; i < text.Length; i++)
                glyphs[i] = new PositionedGlyph((uint)(text[i] + 100), fontSize * 0.55f, 0f, 0f);
            return glyphs;
        }
    }

    private sealed class StressPlatformHost(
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