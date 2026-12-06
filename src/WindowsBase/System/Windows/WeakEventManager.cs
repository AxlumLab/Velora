// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Base class for event managers in the "weak event listener"
//              pattern.
//

/***************************************************************************\
    The standard mechanism for listening to events contains an inherent
    potential memory leak.  This class (and its derived classes) and the
    related class WeakEventTable provide a workaround.

    The leak occurs when all the following conditions hold:
        a. Object A wants to listen to an event Foo from object B.
        b. A uses an instance method (not a static method) as its event handler.
        c. A's lifetime should not depend on B's.
        d. A does not know when to stop listening (or A should keep listening
            as long as it lives).

    Normally, A listens by adding an event handler to B's Foo event:
                B.Foo += new FooEventHandler(OnFoo);
    but the handler contains a strong reference to A, and thus B now effectively
    has a strong reference to A.  Because of (d), this reference keeps A
    alive at least as long as B, which is a leak because of (c).

    The solution to this kind of leak is to introduce an intermediate "proxy"
    object P with the following properties:
        1. P does the actual listening to B.
        2. P maintains a list of "real listeners" such as A, using weak references.
        3. When P receives an event, it forwards it to the real listeners that
            are still alive.
        4. P's lifetime is expected to be as long as the app (or Dispatcher).

    This replaces the strong reference from B to A by a strong reference from
    B to P and a weak reference from P to A.  Thus B's lifetime will not affect A's.
    The only object that can leak is P, but this is OK because of (d).

    In the implementation of this idea, the role of P is played by a singleton
    instance of a class derived from WeakEventManager.  There is one such class
    for each event declaration.  The global WeakEventTable keeps track of the
    manager instances.

    The implementation also fulfills the following additional requirements:
        5. Events can be raised (and hence delivered) on any thread.
        6. Each event is delivered to all the listeners present at the time
            P receives the event, even if a listener modifies the list (e.g.
            by removing itself or another listener, or adding a new listener).
        7. P does not hold a strong reference to the event source B.
        8. P automatically purges its list of dead entries (where either the
            source or the listener has died and been GC'd).  This is done
            frequently enough to avoid large "leaks" of entries that are
            dead but not yet discovered, but not so frequently that the cost
            of purging becomes a noticeable perf hit.
        9. New events can be easily added to the system, by defining a new
            derived class and implementing a few simple methods.

\***************************************************************************/

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Threading;
using MS.Internal;
using MS.Utility;
// MethodInfo
// Interlocked
// DispatcherObject
// FrugalList

// Invariant

namespace System.Windows;

//
//  See WeakEventManagerTemplate.cs for instructions on how to subclass
//  this abstract base class.
//

public abstract class WeakEventManager : DispatcherObject
{
    //
    //  Constructors
    //

    protected WeakEventManager()
    {
        Table = WeakEventTable.CurrentWeakEventTable;
    }

    // initialize static fields
    static WeakEventManager()
    {
        DeliverEventMethodInfo =
            typeof(WeakEventManager).GetMethod("DeliverEvent", BindingFlags.NonPublic | BindingFlags.Instance);
    }


    //
    //  Protected Properties
    //

    protected IDisposable ReadLock => Table.ReadLock;

    protected IDisposable WriteLock => Table.WriteLock;

    protected object this[object source]
    {
        get => Table[this, source];
        set => Table[this, source] = value;
    }

    internal static MethodInfo DeliverEventMethodInfo { get; }


    //
    //  Protected Methods
    //

    protected virtual ListenerList NewListenerList()
    {
        return new ListenerList();
    }

    protected abstract void StartListening(object source);

    protected abstract void StopListening(object source);

    protected static WeakEventManager GetCurrentManager(Type managerType)
    {
        var table = WeakEventTable.CurrentWeakEventTable;
        return table[managerType];
    }

    protected static void SetCurrentManager(Type managerType, WeakEventManager manager)
    {
        var table = WeakEventTable.CurrentWeakEventTable;
        table[managerType] = manager;
    }

    internal static WeakEventManager GetCurrentManager(Type eventSourceType, string eventName)
    {
        var table = WeakEventTable.CurrentWeakEventTable;
        return table[eventSourceType, eventName];
    }

    internal static void SetCurrentManager(Type eventSourceType, string eventName, WeakEventManager manager)
    {
        var table = WeakEventTable.CurrentWeakEventTable;
        table[eventSourceType, eventName] = manager;
    }

    protected void Remove(object source)
    {
        Table.Remove(this, source);
    }

    protected void ProtectedAddListener(object source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);

        AddListener(source, listener, null);
    }

    protected void ProtectedRemoveListener(object source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);

        RemoveListener(source, listener, null);
    }

    protected void ProtectedAddHandler(object source, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        AddListener(source, null, handler);
    }

    protected void ProtectedRemoveHandler(object source, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        RemoveListener(source, null, handler);
    }

    private void AddListener(object source, IWeakEventListener listener, Delegate handler)
    {
        var sourceKey = source ?? StaticSource;

        using (Table.WriteLock)
        {
            var list = (ListenerList)Table[this, sourceKey];

            if (list == null)
            {
                // no entry in the table - add a new one
                list = NewListenerList();
                Table[this, sourceKey] = list;

                // listen for the desired event
                StartListening(source);
            }

            // make sure list is ready for writing
            if (ListenerList.PrepareForWriting(ref list)) Table[this, source] = list;

            // add a target to the list of listeners
            if (handler != null)
                list.AddHandler(handler);
            else
                list.Add(listener);

            // schedule a cleanup pass (heuristic (b) described above)
            ScheduleCleanup();
        }
    }

    private void RemoveListener(object source, object target, Delegate handler)
    {
        var sourceKey = source ?? StaticSource;

        using (Table.WriteLock)
        {
            var list = (ListenerList)Table[this, sourceKey];

            if (list != null)
            {
                // make sure list is ready for writing
                if (ListenerList.PrepareForWriting(ref list)) Table[this, sourceKey] = list;

                // remove the target from the list of listeners
                if (handler != null)
                    list.RemoveHandler(handler);
                else
                    list.Remove((IWeakEventListener)target);

                // after removing the last listener, stop listening
                if (list.IsEmpty)
                {
                    Table.Remove(this, sourceKey);

                    StopListening(source);
                }
            }
        }
    }

    protected void DeliverEvent(object sender, EventArgs args)
    {
        ListenerList list;
        var sourceKey = sender ?? StaticSource;

        // get the list of listeners
        using (Table.ReadLock)
        {
            list = (ListenerList)Table[this, sourceKey];
            list ??= ListenerList.Empty;

            // mark the list "in use", even outside the read lock,
            // so that any writers will know not to modify it (they'll
            // modify a clone intead).
            list.BeginUse();
        }

        // deliver the event, being sure to undo the effect of BeginUse().
        try
        {
            DeliverEventToList(sender, args, list);
        }
        finally
        {
            list.EndUse();
        }
    }

    protected void DeliverEventToList(object sender, EventArgs args, ListenerList list)
    {
        var foundStaleEntries = list.DeliverEvent(sender, args, GetType());

        // if we found stale entries, schedule a cleanup (heuristic b)
        if (foundStaleEntries) ScheduleCleanup();
    }

    protected void ScheduleCleanup()
    {
        Table.ScheduleCleanup();
    }

    protected virtual bool Purge(object source, object data, bool purgeAll)
    {
        var foundDirt = false;

        var removeList = purgeAll || source == null;

        // remove dead entries from the list
        if (!removeList)
        {
            var list = (ListenerList)data;

            if (ListenerList.PrepareForWriting(ref list) && source != null) Table[this, source] = list;

            if (list.Purge())
                foundDirt = true;

            removeList = list.IsEmpty;
        }

        // if the list is no longer needed, stop listening to the event
        if (removeList)
            if (source != null) // source may have been GC'd
            {
                StopListening(source);

                // remove the list completely (in the purgeAll case, we'll do it later)
                if (!purgeAll)
                {
                    Table.Remove(this, source);
                    foundDirt = true;
                }
            }

        return foundDirt;
    }

#if WeakEventTelemetry
    protected void LogAllocation(Type type, int count, int bytes)
    {
        Table.LogAllocation(type, count, bytes);
    }
#endif


    //
    //  Internal Methods
    //

    // this should only be called by WeakEventTable
    internal bool PurgeInternal(object source, object data, bool purgeAll)
    {
        return Purge(source, data, purgeAll);
    }

    // for use by test programs (e.g. leak detectors) that want to force
    // a cleanup pass.
    internal static bool Cleanup()
    {
        return WeakEventTable.Cleanup();
    }

    // for use by test programs (e.g. perf tests) that want to disable
    // cleanup passes temporarily.
    internal static void SetCleanupEnabled(bool value)
    {
        WeakEventTable.CurrentWeakEventTable.IsCleanupEnabled = value;
    }


    //
    //  Private Properties
    //

    private WeakEventTable Table { get; }


    //
    //  Private Fields
    //

    private static readonly object StaticSource = new NamedObject("StaticSource");


    internal struct Listener
    {
        public Listener(object target)
        {
            target ??= StaticSource;
            _target = new WeakReference(target);
            _handler = null;
        }

        public Listener(object target, Delegate handler)
        {
            _target = new WeakReference(target);
            _handler = new WeakReference(handler);
        }

        public bool Matches(object target, Delegate handler)
        {
            return ReferenceEquals(target, Target) &&
                   Equals(handler, Handler);
        }

        public object Target => _target.Target;
        public Delegate Handler => _handler != null ? (Delegate)_handler.Target : null;
        public bool HasHandler => _handler != null;

        private readonly WeakReference _target;
        private readonly WeakReference _handler;
    }

    protected class ListenerList
    {
        private readonly ConditionalWeakTable<object, object>
            _cwt = new();

        private readonly FrugalObjectList<Listener> _list; // list of listeners
        private int _users; // number of active users

        public ListenerList()
        {
            _list = new FrugalObjectList<Listener>();
        }

        public ListenerList(int capacity)
        {
            _list = new FrugalObjectList<Listener>(capacity);
        }

        public IWeakEventListener this[int index] => (IWeakEventListener)_list[index].Target;

        public int Count => _list.Count;

        public bool IsEmpty => _list.Count == 0;

        public static ListenerList Empty { get; } = new();

        internal Listener GetListener(int index)
        {
            return _list[index];
        }

        public void Add(IWeakEventListener listener)
        {
            Invariant.Assert(_users == 0, "Cannot modify a ListenerList that is in use");
            _list.Add(new Listener(listener));
        }

        public void Remove(IWeakEventListener listener)
        {
            Invariant.Assert(_users == 0, "Cannot modify a ListenerList that is in use");
            for (var i = _list.Count - 1; i >= 0; --i)
                if (_list[i].Target == listener)
                {
                    _list.RemoveAt(i);
                    break;
                }
        }

        public void AddHandler(Delegate handler)
        {
            Invariant.Assert(_users == 0, "Cannot modify a ListenerList that is in use");

            var target = handler.Target;
            target ??= StaticSource;

            // add a record to the main list
            _list.Add(new Listener(target, handler));

            AddHandlerToCWT(target, handler);
        }

        private void AddHandlerToCWT(object target, Delegate handler)
        {
            // add the handler to the CWT - this keeps the handler alive throughout
            // the lifetime of the target, without prolonging the lifetime of
            // the target
            if (!_cwt.TryGetValue(target, out var value))
            {
                // 99% case - the target only listens once
                _cwt.Add(target, handler);
            }
            else
            {
                // 1% case - the target listens multiple times
                // we store the delegates in a list
                if (value is not List<Delegate> list)
                {
                    // lazily allocate the list, and add the old handler
                    var oldHandler = value as Delegate;
                    list = new List<Delegate>();
                    list.Add(oldHandler);

                    // install the list as the CWT value
                    _cwt.Remove(target);
                    _cwt.Add(target, list);
                }

                // add the new handler to the list
                list.Add(handler);
            }
        }

        public void RemoveHandler(Delegate handler)
        {
            Invariant.Assert(_users == 0, "Cannot modify a ListenerList that is in use");

            var target = handler.Target;
            target ??= StaticSource;

            // remove the record from the main list
            for (var i = _list.Count - 1; i >= 0; --i)
                if (_list[i].Matches(target, handler))
                {
                    _list.RemoveAt(i);
                    break;
                }

            // remove the handler from the CWT
            if (_cwt.TryGetValue(target, out var value))
            {
                if (value is not List<Delegate> list)
                {
                    // 99% case - the target is removing its single handler
                    _cwt.Remove(target);
                }
                else
                {
                    // 1% case - the target had multiple handlers, and is removing one
                    list.Remove(handler);
                    if (list.Count == 0) _cwt.Remove(target);
                }
            }
            // target has been GC'd.  This probably can't happen, since the
            // target initiates the Remove.  But if it does, there's nothing
            // to do - the target is removed from the CWT automatically,
            // and the weak-ref in the main list will be removed
            // at the next Purge.
        }

        internal void Add(Listener listener)
        {
            Invariant.Assert(_users == 0, "Cannot modify a ListenerList that is in use");

            // no need to add if the listener has been GC'd
            var target = listener.Target;
            if (target == null)
                return;

            _list.Add(listener);
            if (listener.HasHandler) AddHandlerToCWT(target, listener.Handler);
        }

        public static bool PrepareForWriting(ref ListenerList list)
        {
            var inUse = list.BeginUse();
            list.EndUse();

            if (inUse) list = list.Clone();

            return inUse;
        }

        public virtual bool DeliverEvent(object sender, EventArgs args, Type managerType)
        {
            var foundStaleEntries = false;

            for (int k = 0, n = Count; k < n; ++k)
            {
                var listener = GetListener(k);
                foundStaleEntries |= DeliverEvent(ref listener, sender, args, managerType);
            }

            return foundStaleEntries;
        }

        internal bool DeliverEvent(ref Listener listener, object sender, EventArgs args, Type managerType)
        {
            var target = listener.Target;
            var entryIsStale = target == null;

            if (!entryIsStale)
            {
                if (listener.HasHandler)
                {
                    var handler = (EventHandler)listener.Handler;
                    if (handler != null) handler(sender, args);
                }
                else
                {
                    // legacy (4.0)
                    if (target is IWeakEventListener iwel)
                    {
                        var handled = iwel.ReceiveWeakEvent(managerType, sender, args);

                        // if the event isn't handled, something is seriously wrong.  This
                        // means a listener registered to receive the event, but refused to
                        // handle it when it was delivered.  Such a listener is coded incorrectly.
                        if (!handled)
                            Invariant.Assert(handled,
                                SR.ListenerDidNotHandleEvent,
                                SR.Format(SR.ListenerDidNotHandleEventDetail, iwel.GetType(), managerType));
                    }
                }
            }

            return entryIsStale;
        }

        public bool Purge()
        {
            Invariant.Assert(_users == 0, "Cannot modify a ListenerList that is in use");
            var foundDirt = false;

            for (var j = _list.Count - 1; j >= 0; --j)
                if (_list[j].Target == null)
                {
                    _list.RemoveAt(j);
                    foundDirt = true;
                }

            return foundDirt;
        }

        public virtual ListenerList Clone()
        {
            ListenerList result = new();
            CopyTo(result);
            return result;
        }

        protected void CopyTo(ListenerList newList)
        {
            for (int k = 0, n = Count; k < n; ++k)
            {
                var listener = GetListener(k);
                if (listener.Target != null)
                {
                    if (listener.HasHandler)
                    {
                        var handler = listener.Handler;
                        if (handler != null) newList.AddHandler(handler);
                    }
                    else if (listener.Target is IWeakEventListener iwel)
                    {
                        newList.Add(iwel);
                    }
                }
            }
        }

        public bool BeginUse()
        {
            return Interlocked.Increment(ref _users) != 1;
        }

        public void EndUse()
        {
            Interlocked.Decrement(ref _users);
        }
    }

    protected class ListenerList<TEventArgs> : ListenerList
        where TEventArgs : EventArgs
    {
        public ListenerList()
        {
        }

        public ListenerList(int capacity) : base(capacity)
        {
        }

        public override bool DeliverEvent(object sender, EventArgs e, Type managerType)
        {
            var args = (TEventArgs)e;
            var foundStaleEntries = false;

            for (int k = 0, n = Count; k < n; ++k)
            {
                var listener = GetListener(k);
                if (listener.Target != null)
                {
                    var handler = (EventHandler<TEventArgs>)listener.Handler;
                    if (handler != null)
                        handler(sender, args);
                    else
                        // legacy (4.0)
                        foundStaleEntries |= base.DeliverEvent(ref listener, sender, e, managerType);
                }
                else
                {
                    foundStaleEntries = true;
                }
            }

            return foundStaleEntries;
        }

        public override ListenerList Clone()
        {
            ListenerList<TEventArgs> result = new();
            CopyTo(result);
            return result;
        }
    }
}