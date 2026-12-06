// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Windows.Threading;
using MS.Internal;
using MS.Utility;

namespace System.Windows.Media;

public abstract partial class DrawingContext : DispatcherObject, IDisposable
{
    internal DrawingContext()
    {
        // Nothing to do here
    }

    void IDisposable.Dispose()
    {
        // Call a virtual method for derived Dispose implementations
        //
        // Attempting to override a explicit interface member implementation causes
        // the most-derived implementation to always be called, and the base
        // implementation becomes uncallable.  But FxCop requires the base Dispose
        // method is always be called.  To avoid this situation, we use the *Core
        // pattern for derived classes, instead of attempting to override
        // IDisposable.Dispose.

        VerifyAccess();

        DisposeCore();
        GC.SuppressFinalize(this);
    }


    public void DrawText(FormattedText formattedText,
        Point origin)
    {
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGeneral, EventTrace.Level.Verbose,
            EventTrace.Event.WClientStringBegin, "DrawingContext.DrawText Start");

        VerifyApiNonstructuralChange();
#if DEBUG
        MediaTrace.DrawingContextOp.Trace("DrawText(const)");
#endif
        if (formattedText == null) return;

        formattedText.Draw(this, origin);

        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordGeneral, EventTrace.Level.Verbose,
            EventTrace.Event.WClientStringEnd, "DrawingContext.DrawText End");
    }

    public abstract void Close();


    protected abstract void DisposeCore();

    protected virtual void VerifyApiNonstructuralChange()
    {
        VerifyAccess();
    }
}