// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description:
//             PageFunctions are the "atom" of Structured Navigation, 
//             this is the base element class from which the developer derives 
//             from to enable returning results to a caller.  
//

using System.Windows.Controls;
using MS.Internal.AppModel;

namespace System.Windows.Navigation;

public abstract class PageFunctionBase : Page
{
    protected PageFunctionBase()
    {
        // Make a new GUID for this ID, set the parent ID to 0-0-0-0-0
        PageFunctionId = Guid.NewGuid();
        ParentPageFunctionId = Guid.Empty;
    }

    public bool RemoveFromJournal { get; set; } = true;


    internal Guid PageFunctionId { get; set; }

    internal Guid ParentPageFunctionId { get; set; }

    internal Delegate _Return { get; private set; }

    internal bool _Resume { get; set; }

    internal ReturnEventSaver _Saver { get; set; }


    //
    // The FinishEventHandler is used to communicate between the NavigationService and the ending Pagefunction
    //
    internal FinishEventHandler FinishHandler { get; set; }


    protected virtual void Start()
    {
    }

    /*
    // protected abstract void RaiseTypedReturnEvent(Delegate d, object returnEventArgs);
    */


    // An internal method which is used to invoke the protected Start() method by
    // other parts of the PageFunction code base.
    internal void CallStart()
    {
        Start();
    }

    internal void _OnReturnUnTyped(object o)
    {
        if (FinishHandler != null) FinishHandler(this, o);
    }

    internal void _AddEventHandler(Delegate d)
    {
        // This is where the parent-child relationship is established. If 
        // PageFunction A attaches one of its methods to PageFunction B's
        // Return event, then A must be B's parent.
        if (d.Target is PageFunctionBase parent) ParentPageFunctionId = parent.PageFunctionId;
        _Return = Delegate.Combine(_Return, d);
    }

    internal void _RemoveEventHandler(Delegate d)
    {
        _Return = Delegate.Remove(_Return, d);
    }

    internal void _DetachEvents()
    {
        _Return = null;
    }

    //
    // Raise the event on the _returnHandler
    //
    internal void _OnFinish(object returnEventArgs)
    {
        RaiseTypedEventArgs args = new(_Return, returnEventArgs);
        RaiseTypedEvent(this, args);
        //RaiseTypedReturnEvent(_returnHandler, returnEventArgs);
    }

    internal event EventToRaiseTypedEvent RaiseTypedEvent;
}

internal delegate void EventToRaiseTypedEvent(PageFunctionBase sender, RaiseTypedEventArgs args);

internal class RaiseTypedEventArgs : EventArgs
{
    internal Delegate D;
    internal object O;

    internal RaiseTypedEventArgs(Delegate d, object o)
    {
        D = d;
        O = o;
    }
}

public delegate void ReturnEventHandler<T>(object sender, ReturnEventArgs<T> e);

public class PageFunction<T> : PageFunctionBase
{
    public PageFunction()
    {
        RaiseTypedEvent += RaiseTypedReturnEvent;
    }

    protected virtual void OnReturn(ReturnEventArgs<T> e)
    {
        _OnReturnUnTyped(e);
    }

    internal void RaiseTypedReturnEvent(PageFunctionBase b, RaiseTypedEventArgs args)
    {
        var d = args.D;
        var returnEventArgs = args.O;

        if (d != null)
        {
            var ra = returnEventArgs as ReturnEventArgs<T>;

            Debug.Assert(returnEventArgs == null || ra != null);

            var eh = d as ReturnEventHandler<T>;

            Debug.Assert(eh != null);

            eh(this, ra);
        }
    }


    public event ReturnEventHandler<T> Return
    {
        // We need to provide a way to surface out
        // the listeners to the event
        // So we override add/remove and keep track of it here. 
        add => _AddEventHandler(value);
        remove => _RemoveEventHandler(value);
    }
}