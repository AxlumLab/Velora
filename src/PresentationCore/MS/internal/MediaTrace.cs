// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;

namespace MS.Internal;

#if DEBUG

internal class MediaTrace : IDisposable
{
    public static MediaTrace NodeFlag = new("Node Flags");
    public static MediaTrace NodeOp = new("Node Operations");
    public static MediaTrace NodeCreation = new("Node creation");
    public static MediaTrace DrawingContextOp = new("Drawing Context Op");
    public static MediaTrace ContainerOp = new("Drawing Visual Operations Operations");
    public static MediaTrace Precompute = new("Precompute");
    public static MediaTrace Render = new("Render");
    public static MediaTrace RenderClipRectangle = new("Render red clip rectangle around Visual");
    public static MediaTrace GraphWalker = new("GraphWalker");
    public static MediaTrace DirtyRegion = new("DirtyRegion");
    public static MediaTrace DirtyRegionStacks = new("DirtyRegionStacks");
    public static MediaTrace RenderPass = new("RenderPass");
    public static MediaTrace AnimationThread = new("AnimationThread");
    public static MediaTrace ShowDirtyRegion = new("ShowDirtyRegion");
    public static MediaTrace HwndTarget = new("HwndTarget");
    public static MediaTrace QueueItems = new("MILQueueItems");
    public static MediaTrace Statistics = new("Statistics");

    public static MediaTrace ValidationQueue = new("Validate queue");


    private readonly BooleanSwitch _switch;

    // Note:
    // If you want to enable trace tags without recompiling. This is a good place to put a break point
    // during start-up.

    static MediaTrace()
    {
        // NodeFlag.Enable();
        // NodeOp.Enable();
        // NodeCreation.Enable();
        // DrawingContextOp.Enable();
        // ContainerOp.Enable();
        // ChangeQueue.ApplyChange.Enable();
        // ValidationQueue.Enable();
        // RenderClipRectangle.Enable();
        // GraphWalker.Enable();
        // DirtyRegion.Enable();
        // Render.Enable();
        // RenderPass.Enable();
        // AnimationThread.Enable();
        // Precompute.Enable();
        // HwndTarget.Enable();
        // QueueItems.Enable();
        Statistics.Enable();

#if DEBUG

        System.Diagnostics.Trace.Listeners.Add(new TextWriterTraceListener(Console.Out));
#endif
    }

    public MediaTrace(string switchName)
    {
        _switch = new BooleanSwitch(switchName, "[PresentationCore]");
    }

    public MediaTrace(string switchName, bool initialState) : this(switchName)
    {
        _switch.Enabled = initialState;
    }

    public bool IsEnabled => _switch.Enabled;

    void IDisposable.Dispose()
    {
        System.Diagnostics.Trace.Unindent();
        GC.SuppressFinalize(this);
    }

    public void Trace(string message)
    {
        if (_switch.Enabled)
            System.Diagnostics.Trace.WriteLine(_switch.Description + " " + _switch.DisplayName + " : " + message);
    }

    public void TraceCallers(int Depth)
    {
        if (_switch.Enabled)
        {
            StackTrace st = new(1);
            if (Depth < 0)
                Depth = st.FrameCount;

            Indent();

            for (var i = 0; i < st.FrameCount && i < Depth; i++)
            {
                var sf = st.GetFrame(i);
                Trace(sf.GetMethod() + "+" + sf.GetILOffset().ToString(CultureInfo.InvariantCulture));
            }

            Unindent();
        }
    }

    public void Indent()
    {
        System.Diagnostics.Trace.Indent();
    }

    public void Unindent()
    {
        System.Diagnostics.Trace.Unindent();
    }

    public IDisposable Indented()
    {
        System.Diagnostics.Trace.Indent();
        return this;
    }

    public IDisposable Indented(string message)
    {
        System.Diagnostics.Trace.WriteLine(_switch.Description + " " + _switch.DisplayName + " : " + message);
        System.Diagnostics.Trace.Indent();
        return this;
    }

    public void Enable()
    {
        _switch.Enabled = true;
    }

    public void Disable()
    {
        _switch.Enabled = false;
    }

    public class ChangeQueue
    {
        public static MediaTrace ApplyChange = new("Change queue: Apply Change");
        public static MediaTrace Enqueue = new("Change queue: Enqueue");
    }
}

#endif