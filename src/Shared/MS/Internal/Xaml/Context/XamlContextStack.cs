// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Text;

namespace MS.Internal.Xaml.Context;

// This stack has the following features:
//  1) it recycles frames
//  2) it is <T>, and avoids activator.createinstance with the creationDelegate
internal class XamlContextStack<T> where T : XamlFrame
{
    private readonly Func<T> _creationDelegate;
    private T _recycledFrame;

    public XamlContextStack(Func<T> creationDelegate)
    {
        _creationDelegate = creationDelegate;
        Grow();
        Depth = 0;
        Debug.Assert(CurrentFrame is not null);
        Debug.Assert(CurrentFrame.Depth == Depth);
    }

    public XamlContextStack(XamlContextStack<T> source, bool copy)
    {
        _creationDelegate = source._creationDelegate;
        Depth = source.Depth;
        if (!copy)
        {
            CurrentFrame = source.CurrentFrame;
        }
        else
        {
            var iteratorFrame = source.CurrentFrame;
            T lastFrameInNewStack = null;
            while (iteratorFrame is not null)
            {
                var newFrame = (T)iteratorFrame.Clone();
                CurrentFrame ??= newFrame;

                lastFrameInNewStack?.Previous = newFrame;

                lastFrameInNewStack = newFrame;
                iteratorFrame = (T)iteratorFrame.Previous;
            }
        }
    }

    public T CurrentFrame { get; private set; }

    public T PreviousFrame => (T)CurrentFrame.Previous;

    public T PreviousPreviousFrame => (T)CurrentFrame.Previous.Previous;

    public int Depth { get; set; }

    public string Frames
    {
        get
        {
            StringBuilder sb = new();
            var iteratorFrame = CurrentFrame;
            sb.AppendLine(CultureInfo.InvariantCulture,
                $"Stack: {(CurrentFrame is null ? -1 : CurrentFrame.Depth + 1)} frames");
            ShowFrame(sb, CurrentFrame);
            return sb.ToString();
        }
    }

    // allocate a new frame as the new currentFrame;
    private void Grow()
    {
        var lastFrame = CurrentFrame;
        CurrentFrame = _creationDelegate();
        CurrentFrame.Previous = lastFrame;
    }

    public T GetFrame(int depth)
    {
        var iteratorFrame = CurrentFrame;
        Debug.Assert(iteratorFrame is not null);
        while (iteratorFrame.Depth > depth) iteratorFrame = (T)iteratorFrame.Previous;

        return iteratorFrame;
    }

    // Consumers of this stack call PushScope, and we'll either allocate a new frame
    // or we'll grab one from our recycled linked list.
    public void PushScope()
    {
        if (_recycledFrame is null)
        {
            Grow();
        }
        else // use recycled frame
        {
            var lastFrame = CurrentFrame;
            CurrentFrame = _recycledFrame;
            _recycledFrame = (T)_recycledFrame.Previous;
            CurrentFrame.Previous = lastFrame;
        }

        Depth++;
        Debug.Assert(CurrentFrame.Depth == Depth);
    }

    // Consumers of this stack call PopScope, and we'll move the currentFrame from the main
    // linked list to the recylced linked list and call .Reset
    public void PopScope()
    {
        Depth--;
        var frameToRecycle = CurrentFrame;
        CurrentFrame = (T)CurrentFrame.Previous;
        frameToRecycle.Previous = _recycledFrame;
        _recycledFrame = frameToRecycle;
        frameToRecycle.Reset();
        Debug.Assert(CurrentFrame.Depth == Depth);
    }

    // In case the stack needs to survive and you don't want to keep the recylced frames around.
    public void Trim()
    {
        _recycledFrame = null;
    }

    private void ShowFrame(StringBuilder sb, T iteratorFrame)
    {
        if (iteratorFrame is null)
            return;
        if (iteratorFrame.Previous is not null)
            ShowFrame(sb, (T)iteratorFrame.Previous);
        sb.AppendLine($"  {iteratorFrame.Depth} {iteratorFrame}");
    }
}