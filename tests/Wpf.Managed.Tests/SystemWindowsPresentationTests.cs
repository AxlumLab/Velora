using System.Windows.Threading;
using Xunit;

namespace Wpf.Managed.Tests;

public sealed class SystemWindowsPresentationTests
{
    [Fact]
    public void DispatcherExtensions_InvokeAndBeginInvoke_ExecuteOnDispatcher()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var invoked = false;
        DispatcherExtensions.Invoke(dispatcher, () => invoked = true);
        Assert.True(invoked);

        var beginInvoked = false;
        var op = DispatcherExtensions.BeginInvoke(dispatcher, () => beginInvoked = true);
        Assert.NotNull(op);
        Assert.True(op.Task.IsDispatcherOperationTask());

        var frame = new DispatcherFrame();
        op.Completed += (_, _) => frame.Continue = false;
        if (op.Status != DispatcherOperationStatus.Completed)
        {
            Dispatcher.PushFrame(frame);
        }

        Assert.True(beginInvoked);
        Assert.Equal(DispatcherOperationStatus.Completed, op.Task.DispatcherOperationWait());
    }
}
