using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Wpf.Platform;
using Wpf.Platform.Clipboard;
using Wpf.Platform.Dispatching;
using Wpf.Platform.Imaging;
using Wpf.Platform.Rendering;
using Wpf.Platform.Text;
using Wpf.Platform.Windowing;
using Xunit;

namespace Wpf.Managed.Tests;

[CollectionDefinition("WpfPlatform", DisableParallelization = true)]
public sealed class WpfPlatformCollection;

[Collection("WpfPlatform")]
public sealed class WindowsBaseTests
{
    [Fact]
    public void DependencyObject_SupportsDefaultChangedAndCoerceCallbacks()
    {
        var obj = new SampleDependencyObject();
        Assert.Equal(10, obj.Value);
        Assert.Empty(obj.Changes);

        obj.Value = 25;
        Assert.Equal(25, obj.Value);
        Assert.Equal([(10, 25)], obj.Changes);

        // CoerceValueCallback clamps above 100 to 100.
        obj.Value = 250;
        Assert.Equal(100, obj.Value);

        obj.ClearValue(SampleDependencyObject.ValueProperty);
        Assert.Equal(10, obj.Value);
    }

    [Fact]
    public void GeometryPrimitives_ComputeExpectedTransformsAndIntersections()
    {
        var rectA = new Rect(10, 20, 100, 50);
        var rectB = new Rect(60, 40, 80, 60);
        var intersection = Rect.Intersect(rectA, rectB);
        Assert.Equal(new Rect(60, 40, 50, 30), intersection);
        Assert.True(rectA.Contains(new Point(15, 25)));

        var matrix = Matrix.Identity;
        matrix.Scale(2, 3);
        matrix.Translate(5, -4);
        var transformed = matrix.Transform(new Point(4, 10));
        Assert.Equal(new Point(13, 26), transformed);
    }

    [Fact]
    public async Task Dispatcher_CrossThreadInvokeAndTimer_WorkViaPlatformBackend()
    {
        var mockDispatcher = new MockDispatcherBackend();
        var mockHost = new MockPlatformHost(mockDispatcher);
        WpfPlatform.Register(mockHost);

        try
        {
            using var ready = new ManualResetEventSlim(false);
            Dispatcher? uiDispatcher = null;
            Exception? uiException = null;

            var uiThread = new Thread(() =>
            {
                try
                {
                    uiDispatcher = Dispatcher.CurrentDispatcher;
                    ready.Set();
                    Dispatcher.Run();
                }
                catch (Exception ex)
                {
                    uiException = ex;
                    ready.Set();
                }
            })
            {
                IsBackground = true
            };
            uiThread.Start();

            Assert.True(ready.Wait(3000));
            Assert.Null(uiException);
            Assert.NotNull(uiDispatcher);

            // Cross-thread BeginInvoke & Invoke from background Task.Run.
            using var beginInvoked = new ManualResetEventSlim(false);
            var executedThreadId = -1;

            await Task.Run(() =>
            {
                uiDispatcher!.BeginInvoke(DispatcherPriority.Normal, () =>
                {
                    executedThreadId = Environment.CurrentManagedThreadId;
                    beginInvoked.Set();
                });

                var invokeThreadId = uiDispatcher.Invoke(() => Environment.CurrentManagedThreadId);
                Assert.Equal(uiThread.ManagedThreadId, invokeThreadId);
            });

            Assert.True(beginInvoked.Wait(3000));
            Assert.Equal(uiThread.ManagedThreadId, executedThreadId);
            Assert.True(mockDispatcher.WakeUpCount >= 1);

            // DispatcherTimer scheduled on UI dispatcher fires via IDispatcherBackend.ScheduleTimer.
            using var timerFired = new ManualResetEventSlim(false);
            uiDispatcher!.Invoke(() =>
            {
                var timer = new DispatcherTimer(DispatcherPriority.Normal, uiDispatcher)
                {
                    Interval = TimeSpan.FromMilliseconds(20)
                };
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    timerFired.Set();
                };
                timer.Start();
            });

            Assert.True(timerFired.Wait(3000));
            Assert.True(mockDispatcher.ScheduledTimerCount >= 1);

            uiDispatcher.InvokeShutdown();
            Assert.True(uiThread.Join(3000));
            Assert.Null(uiException);
            Assert.True(uiDispatcher.HasShutdownFinished);
        }
        finally
        {
            WpfPlatform.Reset();
        }
    }

    private sealed class SampleDependencyObject : DependencyObject
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(int),
            typeof(SampleDependencyObject),
            new PropertyMetadata(
                10,
                static (d, e) => ((SampleDependencyObject)d).Changes.Add(((int)e.OldValue, (int)e.NewValue)),
                static (_, baseValue) => Math.Clamp((int)baseValue, 0, 100)));

        public List<(int Old, int New)> Changes { get; } = [];

        public int Value
        {
            get => (int)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }
    }

    private sealed class MockPlatformHost(IDispatcherBackend dispatcher) : IPlatformHost
    {
        public uint AbiVersion => 1;
        public IDispatcherBackend Dispatcher { get; } = dispatcher;
        public IWindowBackend Windows => throw new NotSupportedException();
        public IRenderBackend Rendering => throw new NotSupportedException();
        public ITextBackend Text => throw new NotSupportedException();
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

    private sealed class MockDispatcherBackend : IDispatcherBackend
    {
        private readonly Lock _timerLock = new();
        private readonly Dictionary<ulong, (long DueMs, Action Callback)> _timers = [];
        private readonly AutoResetEvent _wake = new(false);
        private volatile bool _exitRequested;
        private ulong _nextTimerId;
        private int _scheduledTimerCount;
        private int _wakeUpCount;

        public int WakeUpCount => Volatile.Read(ref _wakeUpCount);
        public int ScheduledTimerCount => Volatile.Read(ref _scheduledTimerCount);

        public void RunEventLoop(Action onTick)
        {
            _exitRequested = false;
            while (!_exitRequested)
            {
                onTick();
                if (_exitRequested) break;

                List<Action>? due = null;
                var waitMs = 50;
                var nowMs = Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;

                lock (_timerLock)
                {
                    if (_timers.Count > 0)
                    {
                        var earliest = long.MaxValue;
                        foreach (var kv in _timers.ToArray())
                            if (kv.Value.DueMs <= nowMs)
                            {
                                due ??= [];
                                due.Add(kv.Value.Callback);
                                _timers.Remove(kv.Key);
                            }
                            else if (kv.Value.DueMs < earliest)
                            {
                                earliest = kv.Value.DueMs;
                            }

                        if (earliest < long.MaxValue) waitMs = (int)Math.Clamp(earliest - nowMs, 1, 50);
                    }
                }

                if (due is not null)
                {
                    foreach (var cb in due)
                    {
                        cb();
                        if (_exitRequested) break;
                    }

                    continue;
                }

                _wake.WaitOne(waitMs);
            }
        }

        public void WakeUp()
        {
            Interlocked.Increment(ref _wakeUpCount);
            _wake.Set();
        }

        public void RequestExit()
        {
            _exitRequested = true;
            _wake.Set();
        }

        public ulong ScheduleTimer(ulong delayMs, Action callback)
        {
            Interlocked.Increment(ref _scheduledTimerCount);
            var nowMs = Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;
            var dueMs = nowMs + (long)delayMs;
            ulong id;
            lock (_timerLock)
            {
                id = ++_nextTimerId;
                _timers[id] = (dueMs, callback);
            }

            _wake.Set();
            return id;
        }

        public void CancelTimer(ulong timerId)
        {
            lock (_timerLock)
            {
                _timers.Remove(timerId);
            }
        }
    }
}