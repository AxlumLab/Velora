// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace MS.Internal;

internal class WeakEventTable : DispatcherObject
{
    //
    //  Constructors
    //

    private WeakEventTable()
    {
        WeakEventTableShutDownListener listener = new(this);
        _cleanupHelper = new CleanupHelper(DoCleanup);
    }


    //
    //  Internal Properties
    //

    internal static WeakEventTable CurrentWeakEventTable
    {
        get
        {
            // _currentTable is [ThreadStatic], so there's one per thread
            _currentTable ??= new WeakEventTable();

            return _currentTable;
        }
    }

    internal IDisposable ReadLock
    {
        get
        {
#if WeakEventTelemetry
            ++ _readCount;
#endif
            return _lock.ReadLock;
        }
    }

    internal IDisposable WriteLock
    {
        get
        {
#if WeakEventTelemetry
            ++ _writeCount;
#endif
            return _lock.WriteLock;
        }
    }

    internal WeakEventManager this[Type managerType]
    {
        get => (WeakEventManager)_managerTable[managerType];
        set => _managerTable[managerType] = value;
    }

    internal WeakEventManager this[Type eventSourceType, string eventName]
    {
        get
        {
            EventNameKey key = new(eventSourceType, eventName);
            return (WeakEventManager)_eventNameTable[key];
        }

        set
        {
            EventNameKey key = new(eventSourceType, eventName);
            _eventNameTable[key] = value;
        }
    }

    internal object this[WeakEventManager manager, object source]
    {
        get
        {
            EventKey key = new(manager, source);
            var result = _dataTable[key];
            return result;
        }

        set
        {
            EventKey key = new(manager, source, true);
            if (!_inPurge)
                _dataTable[key] = value;
            else
                _toUpdate.Add(new(key, value));
        }
    }

    internal bool IsCleanupEnabled { get; set; } = true;


    //
    //  Internal Methods
    //

    internal void Remove(WeakEventManager manager, object source)
    {
        EventKey key = new(manager, source);
        if (!_inPurge)
            _dataTable.Remove(key);
        else
            _toRemove.Add(key);
    }

    internal void ScheduleCleanup()
    {
        if (!BaseAppContextSwitches.EnableCleanupSchedulingImprovements)
        {
            // only the first request after a previous cleanup should schedule real work
            if (Interlocked.Increment(ref _cleanupRequests) == 1)
                Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle,
                    new DispatcherOperationCallback(CleanupOperation), null);
        }
        else
        {
            _cleanupHelper.ScheduleCleanup();
        }
    }

    internal static bool Cleanup()
    {
        if (!BaseAppContextSwitches.EnableCleanupSchedulingImprovements) return CurrentWeakEventTable.Purge(false);

        return CurrentWeakEventTable._cleanupHelper.DoCleanup(true);
    }

    private bool DoCleanup(bool forceCleanup)
    {
        if (IsCleanupEnabled || forceCleanup) return Purge(false);

        return false;
    }

#if WeakEventTelemetry
    internal void LogAllocation(Type type, int count, int bytes)
    {
        LogAllocation(_allocations, type, count, bytes);
        LogAllocation(_allocations, typeof(WeakEventLogger), count, bytes);

        if (bytes/count >= LOH_Threshold)
        {
            LogAllocation(_LOHallocations, type, count, bytes);
            LogAllocation(_LOHallocations, typeof(WeakEventLogger), count, bytes);
        }
    }

    void LogAllocation(Dictionary<Type,AllocationRecord> dict, Type type, int count, int bytes)
    {
        AllocationRecord record;
        if (!dict.TryGetValue(type, out record))
        {
            record = new AllocationRecord();
            dict.Add(type, record);
        }

        record.Count += count;
        record.Bytes += bytes;
    }
#endif


    //
    //  Private Methods
    //

    // run a cleanup pass
    private object CleanupOperation(object arg)
    {
        // allow new requests, even if cleanup is disabled
        Interlocked.Exchange(ref _cleanupRequests, 0);

        if (IsCleanupEnabled) Purge(false);

        return null;
    }

    // remove dead entries.  When purgeAll is true, remove all entries.
    private bool Purge(bool purgeAll)
    {
        var foundDirt = false;

        using (WriteLock)
        {
#if WeakEventTelemetry
            WeakEventLogger.LogSnapshot(this, "+Purge");
#endif

            if (!BaseAppContextSwitches.EnableWeakEventMemoryImprovements)
            {
                // copy the keys into a separate array, so that later on
                // we can change the table while iterating over the keys
                var ic = _dataTable.Keys;
                var keys = new EventKey[ic.Count];
                ic.CopyTo(keys, 0);

                for (var i = keys.Length - 1; i >= 0; --i)
                {
                    var data = _dataTable[keys[i]];
                    // a purge earlier in the loop may have removed keys[i],
                    // in which case there's nothing more to do
                    if (data != null)
                    {
                        var source = keys[i].Source;
                        foundDirt |= keys[i].Manager.PurgeInternal(source, data, purgeAll);

                        // if source has been GC'd, remove its data
                        if (!purgeAll && source == null) _dataTable.Remove(keys[i]);
                    }
                }
#if WeakEventTelemetry
                LogAllocation(ic.GetType(), 1, 12);                     // _dataTable.Keys - Hashtable+KeyCollection
                LogAllocation(typeof(EventKey[]), 1, 12+ic.Count*12);   // keys
                LogAllocation(typeof(EventKey), ic.Count, 8+12);        // box(key)
                LogAllocation(typeof(ReaderWriterLockWrapper), 1, 12);  // actually the RWLW+AutoWriterRelease from WriteLock
                LogAllocation(typeof(Action), 2, 32);                   // anonymous delegates in RWLW
#endif
            }
            else
            {
                Debug.Assert(_toRemove.Count == 0, "to-remove list should be empty");
                Debug.Assert(_toUpdate.Count == 0, "to-update list should be empty");
                _inPurge = true;

                // enumerate the dictionary using IDE explicitly rather than
                // foreach, to avoid allocating temporary DictionaryEntry objects
                var ide = _dataTable.GetEnumerator();
                while (ide.MoveNext())
                {
                    var key = (EventKey)ide.Key;
                    var source = key.Source;
                    foundDirt |= key.Manager.PurgeInternal(source, ide.Value, purgeAll);

                    // if source has been GC'd, remove its data
                    if (!purgeAll && source == null) _toRemove.Add(key);
                }

#if WeakEventTelemetry
                LogAllocation(ide.GetType(), 1, 36);                    // Hashtable+HashtableEnumerator
#endif
                _inPurge = false;
            }

            // Apply the updates before the removes, in case an entry appears in both lists.
            if (_toUpdate.Count > 0)
            {
                foreach (var (key, value) in _toUpdate) _dataTable[key] = value;
                _toUpdate.Clear();
                _toUpdate.TrimExcess();
            }

            if (purgeAll)
            {
                _managerTable.Clear();
                _dataTable.Clear();
            }
            else if (_toRemove.Count > 0)
            {
                foreach (var key in _toRemove) _dataTable.Remove(key);
                _toRemove.Clear();
                _toRemove.TrimExcess();
            }

#if WeakEventTelemetry
            ++_purgeCount;
            if (!foundDirt) ++_purgeNoops;
            WeakEventLogger.LogSnapshot(this, "-Purge");
#endif
        }

        return foundDirt;
    }


    // do the final cleanup when the Dispatcher or AppDomain is shut down
    private void OnShutDown()
    {
        if (CheckAccess())
        {
            Purge(true);

            // remove the table from thread storage
            _currentTable = null;
        }
        else
        {
            // if we're on the wrong thread, try asking the right thread
            // to do the job.  (DomainUnload arrives on finalizer thread)
            var succeeded = false;

            // In some cases, the extra delay from invocation can push applications with a race condition
            // at shutdown into constant crashing.  Due to this, respect a compat flag that allows these
            // to skip the invocation.  This causes us to do a partial cleanup (see the Purge call below)
            // but avoids the significant timing changes that were adversely affecting the application.

            // If the dispatcher has already shut down, the Invoke
            // will throw an exception, so don't even bother trying.  This can
            // happen if the app does more work after dispatcher shutdown, creating
            // a second WeakEventTable for the same thread.

            // Future idea: 
            // Handle this situation further upstream - there's no sense
            // doing any work related to weak events on a thread whose dispatcher
            // has already shut down.  All calls to Add/RemoveHandler etc.
            // should do nothing.
            if (!BaseAppContextSwitches.DoNotInvokeInWeakEventTableShutdownListener &&
                !Dispatcher.HasShutdownFinished)
                try
                {
                    Dispatcher.Invoke((Action)OnShutDown, DispatcherPriority.Send, CancellationToken.None,
                        TimeSpan.FromMilliseconds(300));
                    succeeded = true;
                }
                catch (Exception ex) when (!CriticalExceptions.IsCriticalException(ex))
                {
                    // Invoke can fail due to
                    //  TimeoutException - the 300ms timeout expired
                    //  TaskCanceledException - underlying Task didn't complete
                    //  <other non-critical exception> - defense-in-depth
                    // These shouldn't crash the app or halt the shutdown processing.
                    // Instead, swallow the exception, but fall back to the
                    // "wrong thread" path (below).
                }

            // if that didn't work (because Dispatcher was busy or not pumping),
            // do the work on the wrong thread, but don't touch thread-statics.
            // This won't do everything, but it will do enough to support
            // some useful scenarios (such as DevDiv Bugs 121070).
            if (!succeeded) Purge(true);
        }
    }


    //
    //  Private Fields
    //

    private readonly Hashtable _managerTable = new(); // maps manager type -> instance
    private readonly Hashtable _dataTable = new(); // maps EventKey -> data
    private readonly Hashtable _eventNameTable = new(); // maps <Type,name> -> manager

    private readonly ReaderWriterLockWrapper _lock = new();
    private int _cleanupRequests;
    private readonly CleanupHelper _cleanupHelper;
    private bool _inPurge;
    private readonly List<EventKey> _toRemove = new();
    private readonly List<(EventKey, object)> _toUpdate = new();

#if WeakEventTelemetry
    const int LOH_Threshold = 85000;    // per LOH docs
    int _readCount, _writeCount;
    int _purgeCount, _purgeNoops;
    Dictionary<Type,AllocationRecord> _allocations = new Dictionary<Type,AllocationRecord>();
    Dictionary<Type,AllocationRecord> _LOHallocations = new Dictionary<Type,AllocationRecord>();

    class AllocationRecord
    {
        public int Count { get; set; }
        public int Bytes { get; set; }
    }
#endif

    [ThreadStatic] private static WeakEventTable _currentTable; // one table per thread


    private sealed class WeakEventTableShutDownListener : ShutDownListener
    {
        public WeakEventTableShutDownListener(WeakEventTable target) : base(target)
        {
        }

        internal override void OnShutDown(object target, object sender, EventArgs e)
        {
            var table = (WeakEventTable)target;
            table.OnShutDown();
        }
    }


    // the key for the data table:  <manager, ((source)), hashcode>
    private struct EventKey
    {
        internal EventKey(WeakEventManager manager, object source, bool useWeakRef)
        {
            Manager = manager;
            _source = new WeakReference(source);
            _hashcode = unchecked(manager.GetHashCode() + RuntimeHelpers.GetHashCode(source));
        }

        internal EventKey(WeakEventManager manager, object source)
        {
            Manager = manager;
            _source = source;
            _hashcode = unchecked(manager.GetHashCode() + RuntimeHelpers.GetHashCode(source));
        }

        internal object Source => ((WeakReference)_source).Target;

        internal WeakEventManager Manager { get; }

        public override int GetHashCode()
        {
#if DEBUG
            var source = _source is WeakReference wr ? wr.Target : _source;
            if (source != null)
            {
                var hashcode = unchecked(Manager.GetHashCode() + RuntimeHelpers.GetHashCode(source));
                Debug.Assert(hashcode == _hashcode, "hashcodes disagree");
            }
#endif

            return _hashcode;
        }

        public override bool Equals(object o)
        {
            if (o is EventKey)
            {
                WeakReference wr;
                var ek = (EventKey)o;

                if (Manager != ek.Manager || _hashcode != ek._hashcode)
                    return false;

                wr = _source as WeakReference;
                var s1 = wr != null ? wr.Target : _source;
                wr = ek._source as WeakReference;
                var s2 = wr != null ? wr.Target : ek._source;

                if (s1 != null && s2 != null)
                    return s1 == s2;
                return _source == ek._source;
            }

            return false;
        }

        public static bool operator ==(EventKey key1, EventKey key2)
        {
            return key1.Equals(key2);
        }

        public static bool operator !=(EventKey key1, EventKey key2)
        {
            return !key1.Equals(key2);
        }

        private readonly object _source; // lookup: direct ref;  In table: WeakRef
        private readonly int _hashcode; // cached, in case source is GC'd
    }

    // the key for the event name table:  <ownerType, eventName>
    private struct EventNameKey
    {
        public EventNameKey(Type eventSourceType, string eventName)
        {
            _eventSourceType = eventSourceType;
            _eventName = eventName;
        }

        public override int GetHashCode()
        {
            return unchecked(_eventSourceType.GetHashCode() + _eventName.GetHashCode());
        }

        public override bool Equals(object o)
        {
            if (o is EventNameKey that)
                return _eventSourceType == that._eventSourceType && _eventName == that._eventName;

            return false;
        }

        public static bool operator ==(EventNameKey key1, EventNameKey key2)
        {
            return key1.Equals(key2);
        }

        public static bool operator !=(EventNameKey key1, EventNameKey key2)
        {
            return !key1.Equals(key2);
        }

        private readonly Type _eventSourceType;
        private readonly string _eventName;
    }


#if WeakEventTelemetry
    static class WeakEventLogger
    {
        static System.Collections.Generic.List<Snapshot> _log = new System.Collections.Generic.List<Snapshot>();

        public static void LogSnapshot(WeakEventTable table, string title)
        {
            _log.Add(new Snapshot(title).Populate(table));
            if (_log.Count > 10000)
            {
                _log.RemoveRange(0, 7000);
            }
        }

        class Snapshot
        {
            public int ThreadId { get; private set; }
            public DateTime Timestamp { get; private set; }
            public string Title { get; private set; }
            public int Size { get; set; }
            public int Reads { get; set; }
            public int Writes { get; set; }
            public int Purges { get; set; }
            public int PurgeNoops { get; set; }
            public int AllocationCount { get; set; }
            public int AllocationBytes { get; set; }
            public int LOHCount { get; set; }
            public int LOHBytes { get; set; }
            public System.Collections.Generic.Dictionary<Type, System.Collections.Generic.List<LoggerPair>>
                Data { get; private set; }

            public Snapshot(string title)
            {
                Title = title;
                Timestamp = DateTime.Now;
                Data = new System.Collections.Generic.Dictionary<Type, System.Collections.Generic.List<LoggerPair>>();
            }

            public Snapshot Populate(WeakEventTable table)
            {
                ThreadId = table.Dispatcher.Thread.ManagedThreadId;
                Size = table._dataTable.Count;
                Reads = table._readCount;
                Writes = table._writeCount;
                Purges = table._purgeCount;
                PurgeNoops = table._purgeNoops;

                AllocationRecord record;
                if (table._allocations.TryGetValue(typeof(WeakEventLogger), out record))
                {
                    AllocationCount = record.Count;
                    AllocationBytes = record.Bytes;
                }
                if (table._LOHallocations.TryGetValue(typeof(WeakEventLogger), out record))
                {
                    LOHCount = record.Count;
                    LOHBytes = record.Bytes;
                }

                foreach (EventKey key in table._dataTable.Keys)
                {
                    object source = key.Source;
                    Type type = (source == null) ? typeof(WeakEventTable) : source.GetType();
                    System.Collections.Generic.List<LoggerPair> list;

                    if (!Data.TryGetValue(type, out list))
                    {
                        list = new System.Collections.Generic.List<LoggerPair>();
                        list.Add(new LoggerPair());
                        Data[type] = list;
                    }

                    WeakEventManager manager = key.Manager;
                    bool found = false;
                    foreach (LoggerPair pair in list)
                    {
                        if (null == pair.Manager)
                        {
                            pair.Count += 1;
                        }
                        else if (manager == pair.Manager)
                        {
                            found = true;
                            pair.Count += 1;
                            break;
                        }
                    }

                    if (!found)
                    {
                        list.Add(new LoggerPair{ Manager = manager, Count = 1 });
                    }
                }

                return this;
            }
        }

        class LoggerPair
        {
            public WeakEventManager Manager { get; set; }
            public int Count { get; set; }
            public override string ToString() { return String.Format("{0}-{1}", Count, Manager?.GetType().Name); }
        }
    }
#endif
}