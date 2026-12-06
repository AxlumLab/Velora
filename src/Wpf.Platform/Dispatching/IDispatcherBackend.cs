namespace Wpf.Platform.Dispatching;

public interface IDispatcherBackend
{
    void RunEventLoop(Action onTick);

    void WakeUp();

    void RequestExit();

    ulong ScheduleTimer(ulong delayMs, Action callback);

    void CancelTimer(ulong timerId);
}