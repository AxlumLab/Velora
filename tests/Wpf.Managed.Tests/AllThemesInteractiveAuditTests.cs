using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Wpf.Platform.Dispatching;
using System.Windows.Interop;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Velora;
using System.Windows.Threading;
using Wpf.Platform;
using Wpf.Platform.Input;
using Wpf.Platform.Rendering;
using Wpf.Platform.Windowing;
using Xunit;

namespace Wpf.Managed.Tests;

[Collection("WpfPlatform")]
public sealed class AllThemesInteractiveAuditTests
{
    static AllThemesInteractiveAuditTests()
    {
        if (!UriParser.IsKnownScheme("pack"))
            UriParser.Register(new GenericUriParser(GenericUriParserOptions.GenericAuthority), "pack", -1);
    }
    private static readonly (string Name, string PackUri)[] AllThemes =
    [
        ("Aero2", "pack://application:,,,/PresentationFramework.Aero2;component/themes/aero2.normalcolor.xaml"),
        ("Aero", "pack://application:,,,/PresentationFramework.Aero;component/themes/aero.normalcolor.xaml"),
        ("AeroLite", "pack://application:,,,/PresentationFramework.AeroLite;component/themes/aerolite.normalcolor.xaml"),
        ("Classic", "pack://application:,,,/PresentationFramework.Classic;component/themes/classic.xaml"),
        ("Luna", "pack://application:,,,/PresentationFramework.Luna;component/themes/luna.normalcolor.xaml"),
        ("Luna.Homestead", "pack://application:,,,/PresentationFramework.Luna;component/themes/luna.homestead.xaml"),
        ("Luna.Metallic", "pack://application:,,,/PresentationFramework.Luna;component/themes/luna.metallic.xaml"),
        ("Royale", "pack://application:,,,/PresentationFramework.Royale;component/themes/royale.normalcolor.xaml"),
        ("Fluent", "pack://application:,,,/PresentationFramework.Fluent;component/themes/fluent.light.xaml"),
        ("Fluent.Dark", "pack://application:,,,/PresentationFramework.Fluent;component/themes/fluent.dark.xaml"),
        ("Fluent.HC", "pack://application:,,,/PresentationFramework.Fluent;component/themes/fluent.hc.xaml"),
    ];

    [Fact]
    public void MediaContext_VeloraTickAnimations_AdvancesDoubleAnimation_ViaRenderFrame()
    {
        RunOnDispatcherThread(() =>
        {
            using var timing = new AnimationDriver();
            var timers = new ManualDispatcherBackend();
            var border = new Border { Width = 100, Height = 40, Background = Brushes.Blue, Opacity = 0.0 };
            using var source = new VeloraPresentationSource(
                new WindowCreateOptions("AnimTest", 200, 100),
                new HeadlessWindowBackend(), new CountingRenderBackend(), timers);
            source.RootVisual = border;
            border.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0.0, 1.0, new Duration(TimeSpan.FromMilliseconds(40))));
            Settle(timing, source, timers, "DoubleAnimation");
            Assert.Equal(1.0, border.Opacity, 6);
        });
    }

    [Fact]
    public void VeloraVisualRenderer_DoesNotCullOverflowingChild_WhenClipToBoundsIsFalse()
    {
        var canvas = new Canvas
        {
            Width = 10,
            Height = 10,
            ClipToBounds = false
        };
        var child = new Border
        {
            Width = 40,
            Height = 40,
            Background = Brushes.Red
        };
        Canvas.SetLeft(child, 50);
        Canvas.SetTop(child, 50);
        canvas.Children.Add(child);

        canvas.Measure(new Size(200, 200));
        canvas.Arrange(new Rect(0, 0, 10, 10));
        canvas.UpdateLayout();

        var recorder = new CountingRenderBackend();
        // Viewport covers (40..100, 40..100): does NOT intersect canvas's (0..10, 0..10) RenderSize,
        // but DOES intersect child at (50..90, 50..90). Since ClipToBounds is false, child MUST be rendered.
        VeloraVisualRenderer.RenderToDisplayList(canvas, recorder, null, 1f, 1f, new Rect(40, 40, 60, 60));

        Assert.True(recorder.DrawRectCount > 0, "Overflowing child inside ClipToBounds=false parent was wrongly culled.");
    }

    [Theory]
    [MemberData(nameof(GetAllThemeCases))]
    public void AllElevenThemes_CoreControls_RespondToClicksAndRenderWithoutException(string name, string packUri)
        => RunOnDispatcherThread(() => AuditTheme(name, packUri));

    private static void AuditTheme(string name, string packUri)
    {
        if (!UriParser.IsKnownScheme("pack"))
            UriParser.Register(new GenericUriParser(GenericUriParserOptions.GenericAuthority), "pack", -1);
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        _ = System.Reflection.Assembly.Load($"PresentationFramework.{name.Split('.')[0]}");
        var dict = new ResourceDictionary { Source = new Uri(packUri, UriKind.Absolute) };

        using var timing = new AnimationDriver();
        var timers = new ManualDispatcherBackend();
        var host = new Border
        {
            Width = 600,
            Height = 420,
            Background = Brushes.White
        };
        host.Resources.MergedDictionaries.Add(dict);

        var panel = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(10) };

        var clicks = 0;
        var button = new Button { Content = $"Btn-{name}", Width = 160, Height = 32, HorizontalAlignment = HorizontalAlignment.Left };
        button.Click += (_, _) => clicks++;

        var checkBox = new CheckBox { Content = $"Chk-{name}", IsChecked = false, IsThreeState = true, HorizontalAlignment = HorizontalAlignment.Left };
        var textBox = new TextBox { Text = "abc", Width = 200, Height = 28, HorizontalAlignment = HorizontalAlignment.Left };
        var listBox = new ListBox { Width = 200, Height = 90, HorizontalAlignment = HorizontalAlignment.Left };
        for (var i = 0; i < 15; i++) listBox.Items.Add($"Item {i}");

        var slider = new Slider { Width = 200, Height = 30, Minimum = 0, Maximum = 100, Value = 20, HorizontalAlignment = HorizontalAlignment.Left };
        panel.Children.Add(slider);
        panel.Children.Add(button);
        panel.Children.Add(checkBox);
        panel.Children.Add(textBox);
        panel.Children.Add(listBox);
        host.Child = panel;

        var fakeWindow = new HeadlessWindowBackend();
        var fakeRender = new CountingRenderBackend();
        using var source = new VeloraPresentationSource(
            new WindowCreateOptions($"Test-{name}", 600, 420),
            fakeWindow,
            fakeRender,
            timers);

        source.RootVisual = host;
        source.Show();
        Settle(timing, source, timers, $"{name}: initial");

        // Click Button center
        var btnPt = button.TranslatePoint(new Point(button.ActualWidth * 0.5, button.ActualHeight * 0.5), host);
        SendClick(source, (float)btnPt.X, (float)btnPt.Y);
        source.RenderFrame();
        if (clicks != 1)
        {
            var hit = VisualTreeHelper.HitTest(host, btnPt);
            var bg = button.Background?.ToString() ?? "null";
            var tmpl = button.Template != null;
            Assert.Fail($"[{name}] Button click failed! btnPt={btnPt}, size=({button.ActualWidth},{button.ActualHeight}), bg={bg}, hasTemplate={tmpl}, hit={hit?.VisualHit?.GetType().Name ?? "null"}, over={System.Windows.Input.Mouse.DirectlyOver?.GetType().Name ?? "null"}");
        }

        // Click CheckBox center
        var chkPt = checkBox.TranslatePoint(new Point(Math.Min(10, checkBox.ActualWidth * 0.5), checkBox.ActualHeight * 0.5), host);
        SendClick(source, (float)chkPt.X, (float)chkPt.Y);
        source.RenderFrame();
        Assert.True(checkBox.IsChecked == true, $"[{name}] CheckBox did not toggle to checked on click.");

        // Click TextBox & type text
        var tbPt = textBox.TranslatePoint(new Point(textBox.ActualWidth * 0.5, textBox.ActualHeight * 0.5), host);
        SendClick(source, (float)tbPt.X, (float)tbPt.Y);
        source.OnTextInput(source.WindowId, "Z");
        source.RenderFrame();

        // Wheel scroll over ListBox
        var lbPt = listBox.TranslatePoint(new Point(listBox.ActualWidth * 0.5, listBox.ActualHeight * 0.5), host);
        source.OnPointerEvent(source.WindowId, new PointerInputEvent(
            PointerEventKind.Moved, PointerButton.None, (float)lbPt.X, (float)lbPt.Y, 0, 0, KeyModifiers.None, 100));
        source.OnPointerEvent(source.WindowId, new PointerInputEvent(
            PointerEventKind.Wheel, PointerButton.None, (float)lbPt.X, (float)lbPt.Y, 0, -1f, KeyModifiers.None, 110));
        source.RenderFrame();

        Assert.True(fakeRender.TotalCommands > 0, $"[{name}] Expected non-empty draw commands.");

        Move(source, btnPt);
        Settle(timing, source, timers, $"{name}: MouseOver");
        Assert.True(button.IsMouseOver);
        AssertNativeState(button, "MouseOver");
        Pointer(source, PointerEventKind.ButtonDown, btnPt);
        Settle(timing, source, timers, $"{name}: Pressed");
        Assert.True(button.IsPressed);
        AssertNativeState(button, "Pressed");
        Pointer(source, PointerEventKind.ButtonUp, btnPt);
        button.IsEnabled = false;
        Settle(timing, source, timers, $"{name}: Disabled");
        Assert.False(button.IsEnabled);
        AssertNativeState(button, "Disabled");
        button.IsEnabled = true;
        Move(source, new Point(590, 410));
        Settle(timing, source, timers, $"{name}: Normal");
        AssertNativeState(button, "Normal");

        checkBox.IsChecked = true;
        Settle(timing, source, timers, $"{name}: Checked");
        Assert.True(checkBox.IsChecked);
        AssertNativeState(checkBox, "Checked");
        checkBox.IsChecked = null;
        Settle(timing, source, timers, $"{name}: Indeterminate");
        Assert.Null(checkBox.IsChecked);
        AssertNativeState(checkBox, "Indeterminate");
        checkBox.IsChecked = false;
        Settle(timing, source, timers, $"{name}: Unchecked");

        var track = Assert.IsType<Track>(slider.Template.FindName("PART_Track", slider));
        var thumb = Assert.IsType<Thumb>(track.Thumb);
        var start = thumb.TranslatePoint(new Point(thumb.ActualWidth / 2, thumb.ActualHeight / 2), host);
        var before = slider.Value;
        var expected = Math.Clamp(before + track.ValueFromDistance(30, 0), slider.Minimum, slider.Maximum);
        Move(source, start);
        Pointer(source, PointerEventKind.ButtonDown, start);
        Assert.True(thumb.IsDragging, $"[{name}] Thumb failed to capture a drag.");
        foreach (var dx in new[] { 10, 20, 30 })
        {
            Move(source, new Point(start.X + dx, start.Y));
            timing.Advance(16);
            source.RenderFrame();
        }
        Pointer(source, PointerEventKind.ButtonUp, new Point(start.X + 30, start.Y));
        Move(source, new Point(590, 410));
        Settle(timing, source, timers, $"{name}: Thumb drag");
        Assert.False(thumb.IsDragging);
        Assert.True(slider.Value > before, $"[{name}] Drag did not increase Slider.Value.");
        Assert.Equal(expected, slider.Value, 4);
        var settledValue = slider.Value;
        timing.Advance(1000); source.RenderFrame();
        Assert.Equal(settledValue, slider.Value, 6);

        AssertNativeAnimationEndpoints(button);
        AssertNativeAnimationEndpoints(checkBox);
        AssertNativeAnimationEndpoints(slider);
        VerifyStateMachineTimelines(panel, timing, source, timers, name);
        Settle(timing, source, timers, $"{name}: final");
    }

    [Fact]
    public void HiddenAndMinimizedWindows_CancelTimersAndRejectStaleCallbacks()
        => RunOnDispatcherThread(() =>
        {
            using var timing = new AnimationDriver();
            var timers = new ManualDispatcherBackend();
            var windows = new HeadlessWindowBackend();
            var rendering = new CountingRenderBackend();
            using var source = new VeloraPresentationSource(new WindowCreateOptions("pause", 200, 100), windows, rendering, timers);
            var border = new Border { Width = 100, Height = 40, Background = Brushes.Blue };
            source.RootVisual = border;
            source.Show(); source.RenderFrame();
            var clock = (AnimationClock)new DoubleAnimation(.2, 1, TimeSpan.FromMilliseconds(200))
                { RepeatBehavior = RepeatBehavior.Forever }.CreateClock(true);
            border.ApplyAnimationClock(UIElement.OpacityProperty, clock);
            source.RenderFrame();
            Assert.Equal(1, timers.ActiveCount);
            var stale = timers.PeekCallback();
            source.Hide();
            Assert.Equal(0, timers.ActiveCount);
            var redraws = windows.RedrawCount; var frames = rendering.PresentCount;
            stale(); timing.Advance(50); timing.Tick();
            source.OnRedrawRequested(source.WindowId); source.RenderFrame();
            Assert.Equal(redraws, windows.RedrawCount);
            Assert.Equal(frames, rendering.PresentCount);
            source.Show();
            Assert.Equal(1, timers.ActiveCount);
            var resumed = timers.PeekCallback();
            stale();
            Assert.Equal(1, timers.ActiveCount); // old generation cannot clear a new timer
            source.OnRenderabilityChanged(source.WindowId, false);
            Assert.Equal(0, timers.ActiveCount);
            redraws = windows.RedrawCount; frames = rendering.PresentCount;
            resumed(); timing.Advance(50); timing.Tick(); source.RenderFrame();
            Assert.Equal(redraws, windows.RedrawCount);
            Assert.Equal(frames, rendering.PresentCount);
            source.OnResized(source.WindowId, new WindowMetrics(200, 100, 1, 1));
            Assert.Equal(1, timers.ActiveCount);
            source.Hide();
            clock.Controller!.Remove();
            border.ApplyAnimationClock(UIElement.OpacityProperty, null);
            timing.Tick();
            source.Show(); source.RenderFrame();
            Assert.True(timing.NextTick < TimeSpan.Zero);
            Assert.Equal(0, timers.ActiveCount);
            source.Dispose();
            resumed();
            Assert.Equal(0, timers.ActiveCount);
        });

    [Fact]
    public void TwoDispatchers_HaveIndependentInvalidationAndAnimationTimers()
    {
        using var first = new AnimationWindowThread("first");
        using var second = new AnimationWindowThread("second");
        first.Invoke(worker =>
        {
            var animationEvent = worker.Timing.Context.GetType().GetEvent("VeloraAnimationInvalidated", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(animationEvent);
            Assert.False(animationEvent!.GetAddMethod(true)!.IsStatic);
            worker.StartAnimation();
            Assert.Equal(1, worker.Timers.ActiveCount);
        });
        second.Invoke(worker =>
        {
            Assert.Equal(worker.InitialRedraws, worker.Windows.RedrawCount);
            Assert.Equal(0, worker.Timers.ActiveCount);
            worker.StartAnimation();
            Assert.Equal(1, worker.Timers.ActiveCount);
        });
        first.Invoke(worker =>
        {
            worker.Source.Hide();
            Assert.Equal(0, worker.Timers.ActiveCount);
            worker.Timing.Advance(1000); worker.Timing.Tick();
        });
        second.Invoke(worker =>
        {
            var frames = worker.Rendering.PresentCount;
            worker.Timing.Advance(80); worker.Source.RenderFrame();
            Assert.Equal(frames + 1, worker.Rendering.PresentCount);
            Assert.Equal(1, worker.Timers.ActiveCount);
            Assert.InRange(worker.Border.Opacity, .2, 1);
        });
    }

    private static void Settle(AnimationDriver timing, VeloraPresentationSource source,
        ManualDispatcherBackend timers, string site)
    {
        for (var i = 0; i < 160; i++)
        {
            timing.Advance(16);
            timing.Tick();
            source.RenderFrame();
            if (timing.NextTick >= TimeSpan.Zero) continue;
            // Re-query after one extra frame to catch transition-completion callbacks
            // which start the steady-state storyboard on the following tick.
            timing.Advance(16); source.RenderFrame();
            Assert.True(timing.NextTick < TimeSpan.Zero, $"[{site}] Clock restarted after reaching idle.");
            Assert.Equal(0, timers.ActiveCount);
            return;
        }
        Assert.Fail($"[{site}] Animation failed to reach idle within 2.56 virtual seconds; next={timing.NextTick}.");
    }

    private static void Move(VeloraPresentationSource source, Point point)
        => source.OnPointerEvent(source.WindowId, new PointerInputEvent(PointerEventKind.Moved,
            PointerButton.None, (float)point.X, (float)point.Y, 0, 0, KeyModifiers.None, 100));

    private static void Pointer(VeloraPresentationSource source, PointerEventKind kind, Point point)
        => source.OnPointerEvent(source.WindowId, new PointerInputEvent(kind,
            PointerButton.Left, (float)point.X, (float)point.Y, 0, 0, KeyModifiers.None, 110));

    private static IEnumerable<FrameworkElement> Elements(DependencyObject root)
    {
        if (root is FrameworkElement element) yield return element;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var child in Elements(VisualTreeHelper.GetChild(root, i))) yield return child;
    }

    private static void AssertNativeState(Control control, string state)
    {
        // Aero/Classic/Luna templates use property triggers rather than VSM.
        // For templates that declare this state, it must actually be current.
        foreach (var element in Elements(control).Where(e => ReferenceEquals(e.TemplatedParent, control)))
        foreach (VisualStateGroup group in VisualStateManager.GetVisualStateGroups(element))
            if (group.States.Cast<VisualState>().Any(s => s.Name == state))
                Assert.Equal(state, group.CurrentState?.Name);
        AssertNativeAnimationEndpoints(control);
    }

    private static void AssertNativeAnimationEndpoints(Control control)
    {
        foreach (var element in Elements(control))
        foreach (VisualStateGroup group in VisualStateManager.GetVisualStateGroups(element))
        {
            if (group.CurrentState?.Storyboard is not { } storyboard) continue;
            foreach (var timeline in AnimationLeaves(storyboard))
            {
                object? expected = timeline switch
                {
                    DoubleAnimation a when !a.AutoReverse && a.To.HasValue => a.To.Value,
                    ColorAnimation a when !a.AutoReverse && a.To.HasValue => a.To.Value,
                    ObjectAnimationUsingKeyFrames a when !a.AutoReverse && a.KeyFrames.Count > 0 => a.KeyFrames[^1].Value,
                    DoubleAnimationUsingKeyFrames a when !a.AutoReverse && a.KeyFrames.Count > 0 => a.KeyFrames[^1].Value,
                    ColorAnimationUsingKeyFrames a when !a.AutoReverse && a.KeyFrames.Count > 0 => a.KeyFrames[^1].Value,
                    _ => null
                };
                if (expected == null) continue;
                var target = Storyboard.GetTarget(timeline);
                var targetName = Storyboard.GetTargetName(timeline);
                var owner = element.TemplatedParent as Control ?? control;
                if (target == null && !string.IsNullOrEmpty(targetName))
                    target = owner.Template?.FindName(targetName, owner) as DependencyObject ?? element.FindName(targetName) as DependencyObject;
                target ??= element;
                var path = Storyboard.GetTargetProperty(timeline);
                Assert.NotNull(path);
                var probe = new ValueProbe();
                System.Windows.Data.BindingOperations.SetBinding(probe, ValueProbe.ValueProperty,
                    new System.Windows.Data.Binding { Source = target, Path = path, Mode = System.Windows.Data.BindingMode.OneWay });
                var actual = probe.GetValue(ValueProbe.ValueProperty);
                Assert.NotSame(DependencyProperty.UnsetValue, actual);
                Assert.NotNull(actual);
                if (expected is double number) Assert.Equal(number, Assert.IsType<double>(actual), 5);
                else Assert.Equal(expected, actual);
                System.Windows.Data.BindingOperations.ClearBinding(probe, ValueProbe.ValueProperty);
            }
        }
    }

    private static IEnumerable<Timeline> AnimationLeaves(Timeline timeline)
    {
        if (timeline is TimelineGroup group)
            foreach (var child in group.Children)
                foreach (var leaf in AnimationLeaves(child)) yield return leaf;
        else yield return timeline;
    }

    private sealed class ValueProbe : DependencyObject
    {
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value", typeof(object), typeof(ValueProbe), new PropertyMetadata((object?)null));
    }

    private static void VerifyStateMachineTimelines(Panel panel, AnimationDriver timing,
        VeloraPresentationSource source, ManualDispatcherBackend timers, string theme)
    {
        // Exercise the complete VSM pipeline even under trigger-only themes, without
        // replacing the official templates used by the real controls above.
        var brush = new SolidColorBrush(Colors.Blue);
        var marker = new Border { Width = 8, Height = 8, Background = Brushes.White };
        var probe = new Border { Width = 20, Height = 20, Background = brush, Child = marker };
        panel.Children.Add(probe);
        source.UpdateRootLayout(); source.RenderFrame();
        var group = new VisualStateGroup { Name = "AnimationContract" };
        var explicitTransition = new Storyboard { Duration = TimeSpan.FromMilliseconds(24) };
        var transitionAlpha = new DoubleAnimation(1, TimeSpan.FromMilliseconds(24));
        Storyboard.SetTarget(transitionAlpha, marker);
        Storyboard.SetTargetProperty(transitionAlpha, new PropertyPath(UIElement.OpacityProperty));
        explicitTransition.Children.Add(transitionAlpha);
        group.Transitions.Add(new VisualTransition
        {
            GeneratedDuration = new Duration(TimeSpan.FromMilliseconds(40)),
            Storyboard = explicitTransition
        });
        var cases = new[]
        {
            ("Normal", 1.0, Colors.Blue, Visibility.Hidden),
            ("MouseOver", .8, Colors.Green, Visibility.Visible),
            ("Pressed", .6, Colors.Red, Visibility.Visible),
            ("Disabled", .4, Colors.Gray, Visibility.Hidden),
            ("Checked", .9, Colors.Purple, Visibility.Visible),
            ("Indeterminate", .7, Colors.Orange, Visibility.Visible),
            ("Dragging", .5, Colors.Yellow, Visibility.Visible)
        };
        foreach (var (name, opacity, color, visibility) in cases)
        {
            var storyboard = new Storyboard();
            var alpha = new DoubleAnimation(opacity, TimeSpan.FromMilliseconds(60));
            Storyboard.SetTarget(alpha, probe); Storyboard.SetTargetProperty(alpha, new PropertyPath(UIElement.OpacityProperty));
            storyboard.Children.Add(alpha);
            var tint = new ColorAnimation(color, TimeSpan.FromMilliseconds(60));
            Storyboard.SetTarget(tint, probe);
            Storyboard.SetTargetProperty(tint, new PropertyPath("(0).(1)", Border.BackgroundProperty, SolidColorBrush.ColorProperty));
            storyboard.Children.Add(tint);
            var show = new ObjectAnimationUsingKeyFrames();
            show.KeyFrames.Add(new DiscreteObjectKeyFrame(visibility, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(60))));
            Storyboard.SetTarget(show, marker); Storyboard.SetTargetProperty(show, new PropertyPath(UIElement.VisibilityProperty));
            storyboard.Children.Add(show);
            group.States.Add(new VisualState { Name = name, Storyboard = storyboard });
        }
        VisualStateManager.GetVisualStateGroups(probe).Add(group);
        var completedTransitions = 0;
        group.CurrentStateChanged += (_, _) => completedTransitions++;
        foreach (var (name, opacity, color, visibility) in cases)
        {
            var before = completedTransitions;
            Assert.True(VisualStateManager.GoToElementState(probe, name, true));
            Settle(timing, source, timers, $"{theme}: VSM {name}");
            Assert.Equal(name, group.CurrentState.Name);
            Assert.Equal(before + 1, completedTransitions);
            Assert.Equal(opacity, probe.Opacity, 6);
            Assert.Equal(color, Assert.IsType<SolidColorBrush>(probe.Background).Color);
            Assert.Equal(visibility, marker.Visibility);
        }
        panel.Children.Remove(probe);
    }

    private sealed class AnimationDriver : IDisposable
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        internal object Context { get; }
        private readonly object _manager;
        private readonly object _clock;
        private readonly object _originalClock;
        private readonly PropertyInfo _clockProperty;
        private readonly PropertyInfo _now;
        private readonly MethodInfo _tick;
        private readonly MethodInfo _next;
        internal AnimationDriver()
        {
            var type = typeof(Visual).Assembly.GetType("System.Windows.Media.MediaContext", true)!;
            Context = type.GetMethod("From", BindingFlags.Static | BindingFlags.NonPublic, [typeof(Dispatcher)])!
                .Invoke(null, [Dispatcher.CurrentDispatcher])!;
            _manager = type.GetProperty("TimeManager", Instance)!.GetValue(Context)!;
            _clockProperty = _manager.GetType().GetProperty("Clock", Instance)!;
            _originalClock = _clockProperty.GetValue(_manager)!;
            var current = (TimeSpan)_clockProperty.PropertyType.GetProperty("CurrentTime")!.GetValue(_originalClock)!;
            _clock = Activator.CreateInstance(_manager.GetType().GetNestedType("TestTimingClock", BindingFlags.NonPublic)!, nonPublic: true)!;
            _now = _clock.GetType().GetProperty("CurrentTime")!;
            _now.SetValue(_clock, current);
            _clockProperty.SetValue(_manager, _clock);
            _tick = type.GetMethod("VeloraTickAnimations", Instance)!;
            _next = _manager.GetType().GetMethod("GetNextTickNeeded", Instance)!;
            Tick();
        }
        internal TimeSpan NextTick => (TimeSpan)_next.Invoke(_manager, null)!;
        internal void Advance(int milliseconds) => _now.SetValue(_clock, (TimeSpan)_now.GetValue(_clock)! + TimeSpan.FromMilliseconds(milliseconds));
        internal void Tick() => _tick.Invoke(Context, null);
        public void Dispose() => _clockProperty.SetValue(_manager, _originalClock);
    }

    private static void RunOnDispatcherThread(Action body)
    {
        ExceptionDispatchInfo? error = null;
        var thread = new Thread(() =>
        {
            try { body(); }
            catch (Exception exception) { error = ExceptionDispatchInfo.Capture(exception); }
            finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
        }) { IsBackground = true };
        if (OperatingSystem.IsWindows()) thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "Theme audit dispatcher timed out.");
        error?.Throw();
    }

    private sealed class ManualDispatcherBackend : IDispatcherBackend
    {
        private ulong _next;
        private readonly Dictionary<ulong, Action> _active = new();
        internal int ActiveCount => _active.Count;
        internal Action PeekCallback() => Assert.Single(_active).Value;
        public ulong ScheduleTimer(ulong delayMs, Action callback) { var id = ++_next; _active.Add(id, callback); return id; }
        public void CancelTimer(ulong timerId) => _active.Remove(timerId);
        public void RunEventLoop(Action onTick) => throw new NotSupportedException();
        public void RequestExit() { }
        public void WakeUp() { }
    }

    private sealed class AnimationWindowThread : IDisposable
    {
        private readonly BlockingCollection<Action> _queue = new();
        private readonly Thread _thread;
        internal AnimationDriver Timing = null!;
        internal readonly ManualDispatcherBackend Timers = new();
        internal readonly HeadlessWindowBackend Windows = new();
        internal readonly CountingRenderBackend Rendering = new();
        internal Border Border = null!;
        internal VeloraPresentationSource Source = null!;
        internal int InitialRedraws;
        internal AnimationWindowThread(string name)
        {
            _thread = new Thread(() =>
            {
                try { foreach (var action in _queue.GetConsumingEnumerable()) action(); }
                finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
            }) { IsBackground = true };
            if (OperatingSystem.IsWindows()) _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();
            Invoke(worker =>
            {
                worker.Timing = new AnimationDriver();
                worker.Source = new VeloraPresentationSource(new WindowCreateOptions(name, 200, 100), Windows, Rendering, Timers);
                worker.Border = new Border { Width = 100, Height = 40, Background = Brushes.Blue };
                worker.Source.RootVisual = worker.Border; worker.Source.RenderFrame();
                worker.InitialRedraws = Windows.RedrawCount;
            });
        }
        internal void StartAnimation()
        {
            Border.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(.2, 1, TimeSpan.FromMilliseconds(200)) { RepeatBehavior = RepeatBehavior.Forever });
            Source.RenderFrame();
        }
        internal void Invoke(Action<AnimationWindowThread> action)
        {
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _queue.Add(() => { try { action(this); completion.SetResult(); } catch (Exception e) { completion.SetException(e); } });
            completion.Task.WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
        }
        public void Dispose()
        {
            try { Invoke(worker => { worker.Source?.Dispose(); worker.Timing?.Dispose(); }); }
            finally { _queue.CompleteAdding(); Assert.True(_thread.Join(TimeSpan.FromSeconds(10))); _queue.Dispose(); }
        }
    }

    public static IEnumerable<object[]> GetAllThemeCases()
    {
        foreach (var t in AllThemes) yield return [t.Name, t.PackUri];
    }

    private static void SendClick(VeloraPresentationSource source, float x, float y)
    {
        source.OnPointerEvent(source.WindowId, new PointerInputEvent(
            PointerEventKind.Moved, PointerButton.None, x, y, 0, 0, KeyModifiers.None, 10));
        source.OnPointerEvent(source.WindowId, new PointerInputEvent(
            PointerEventKind.ButtonDown, PointerButton.Left, x, y, 0, 0, KeyModifiers.None, 20));
        source.OnPointerEvent(source.WindowId, new PointerInputEvent(
            PointerEventKind.ButtonUp, PointerButton.Left, x, y, 0, 0, KeyModifiers.None, 30));
    }

    private sealed class HeadlessWindowBackend : IWindowBackend
    {
        private ulong _nextId;
        public int RedrawCount { get; private set; }
        public WindowId CreateWindow(in WindowCreateOptions options, IWindowEventSink sink) => new(++_nextId);
        public void DestroyWindow(WindowId window) { }
        public void SetTitle(WindowId window, string title) { }
        public void SetSize(WindowId window, int logicalWidth, int logicalHeight) { }
        public void Show(WindowId window) { }
        public void Hide(WindowId window) { }
        public void RequestRedraw(WindowId window) { RedrawCount++; }
        public void SetCursor(WindowId window, CursorKind cursor) { }
        public WindowMetrics GetMetrics(WindowId window) => new(600, 420, 1f, 1f);
    }

    private sealed class CountingRenderBackend : IRenderBackend
    {
        public int PresentCount { get; private set; }
        public int DrawRectCount { get; private set; }
        public int TotalCommands { get; private set; }

        public SurfaceId CreateSurfaceForWindow(WindowId window) => new(1);
        public void ResizeSurface(SurfaceId surface, int physicalWidth, int physicalHeight) { }
        public void DestroySurface(SurfaceId surface) { }
        public IDisplayListBuilder CreateDisplayListBuilder() => new Builder(this);
        public void DestroyDisplayList(DisplayListId displayList) { }
        public PathId CreatePath() => new(1);
        public void DestroyPath(PathId path) { }
        public void Present(SurfaceId surface, DisplayListId displayList) { PresentCount++; }

        private sealed class Builder(CountingRenderBackend owner) : IDisplayListBuilder
        {
            public void Dispose() { }
            public void Save() { }
            public void SaveLayer(in RectF bounds, float opacity) { }
            public void Restore() { }
            public void Translate(float dx, float dy) { }
            public void Scale(float sx, float sy) { }
            public void Transform(in Matrix3x2F matrix) { }
            public void ClipRect(in RectF rect, ClipOp op = ClipOp.Intersect) { }
            public void ClipRoundedRect(in RoundedRectF rrect, ClipOp op = ClipOp.Intersect) { }
            public void ClipPath(ReadOnlySpan<PathVerb> verbs, FillRuleKind fillRule = FillRuleKind.NonZero, ClipOp op = ClipOp.Intersect) { }
            public void Clear(in ColorF color) { }
            public void DrawRect(in RectF rect, in PaintDesc paint) { owner.DrawRectCount++; owner.TotalCommands++; }
            public void DrawRoundedRect(in RoundedRectF rrect, in PaintDesc paint) { owner.TotalCommands++; }
            public void DrawLine(in PointF p0, in PointF p1, in PaintDesc paint) { owner.TotalCommands++; }
            public void DrawPath(PathId path, in PaintDesc paint) { owner.TotalCommands++; }
            public void DrawPath(ReadOnlySpan<PathVerb> verbs, FillRuleKind fillRule, in PaintDesc paint) { owner.TotalCommands++; }
            public void DrawImage(Wpf.Platform.Imaging.ImageId image, in RectF srcRect, in RectF dstRect, float opacity) { owner.TotalCommands++; }
            public void DrawGlyphRun(in Wpf.Platform.Text.GlyphRunDesc glyphRun, in PaintDesc paint) { owner.TotalCommands++; }
            public DisplayListId Build() => new(1);
        }
    }
}
