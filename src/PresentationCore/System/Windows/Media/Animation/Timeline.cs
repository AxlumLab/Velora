// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if DEBUG
#define TRACE
#endif // DEBUG

using System.Collections;
using System.ComponentModel;
using System.Text;
using System.Windows.Markup;
using MS.Internal;

namespace System.Windows.Media.Animation;

[RuntimeNameProperty("Name")]
[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannnot be read & localized as string    
public abstract partial class Timeline : Animatable
{
    public static readonly DependencyProperty AccelerationRatioProperty =
        DependencyProperty.Register(
            "AccelerationRatio",
            typeof(double),
            typeof(Timeline),
            new PropertyMetadata(
                0.0,
                Timeline_PropertyChangedFunction),
            ValidateAccelerationDecelerationRatio);


    public static readonly DependencyProperty AutoReverseProperty =
        DependencyProperty.Register(
            "AutoReverse",
            typeof(bool),
            typeof(Timeline),
            new PropertyMetadata(
                false,
                Timeline_PropertyChangedFunction));


    public static readonly DependencyProperty BeginTimeProperty =
        DependencyProperty.Register(
            "BeginTime",
            typeof(TimeSpan?),
            typeof(Timeline),
            new PropertyMetadata(
                (TimeSpan?)TimeSpan.Zero,
                Timeline_PropertyChangedFunction));


    public static readonly DependencyProperty DecelerationRatioProperty =
        DependencyProperty.Register(
            "DecelerationRatio",
            typeof(double),
            typeof(Timeline),
            new PropertyMetadata(
                0.0,
                Timeline_PropertyChangedFunction),
            ValidateAccelerationDecelerationRatio);


    public static readonly DependencyProperty DesiredFrameRateProperty =
        DependencyProperty.RegisterAttached(
            "DesiredFrameRate",
            typeof(int?),
            typeof(Timeline),
            new PropertyMetadata(
                null,
                Timeline_PropertyChangedFunction),
            ValidateDesiredFrameRate);


    public static readonly DependencyProperty DurationProperty =
        DependencyProperty.Register(
            "Duration",
            typeof(Duration),
            typeof(Timeline),
            new PropertyMetadata(
                Duration.Automatic,
                Timeline_PropertyChangedFunction));


    public static readonly DependencyProperty FillBehaviorProperty =
        DependencyProperty.Register(
            "FillBehavior",
            typeof(FillBehavior),
            typeof(Timeline),
            new PropertyMetadata(
                FillBehavior.HoldEnd,
                Timeline_PropertyChangedFunction),
            ValidateFillBehavior);


    public static readonly DependencyProperty NameProperty =
        DependencyProperty.Register(
            "Name",
            typeof(string),
            typeof(Timeline),
            new PropertyMetadata(
                null,
                Timeline_PropertyChangedFunction),
            NameValidationHelper.NameValidationCallback);


    public static readonly DependencyProperty RepeatBehaviorProperty =
        DependencyProperty.Register(
            "RepeatBehavior",
            typeof(RepeatBehavior),
            typeof(Timeline),
            new PropertyMetadata(
                new RepeatBehavior(1.0),
                Timeline_PropertyChangedFunction));


    public static readonly DependencyProperty SpeedRatioProperty =
        DependencyProperty.Register(
            "SpeedRatio",
            typeof(double),
            typeof(Timeline),
            new PropertyMetadata(
                1.0,
                Timeline_PropertyChangedFunction),
            ValidateSpeedRatio);


    internal static readonly UncommonField<EventHandlersStore> EventHandlersStoreField = new();

    // Unique identifiers for each of the events defined on Timeline.  
    // This is used as a key in the EventHandlerStore
    internal static readonly EventPrivateKey CurrentGlobalSpeedInvalidatedKey = new();
    internal static readonly EventPrivateKey CurrentStateInvalidatedKey = new();
    internal static readonly EventPrivateKey CurrentTimeInvalidatedKey = new();
    internal static readonly EventPrivateKey CompletedKey = new();
    internal static readonly EventPrivateKey RemoveRequestedKey = new();


    protected Timeline()
    {
#if DEBUG
        lock (_debugLockObject)
        {
            _debugIdentity = ++_nextIdentity;
            WeakReference weakRef = new(this);
            _objectTable[_debugIdentity] = weakRef;
        }
#endif // DEBUG
    }

    protected Timeline(TimeSpan? beginTime)
        : this()
    {
        BeginTime = beginTime;
    }

    protected Timeline(TimeSpan? beginTime, Duration duration)
        : this()
    {
        BeginTime = beginTime;
        Duration = duration;
    }

    protected Timeline(TimeSpan? beginTime, Duration duration, RepeatBehavior repeatBehavior)
        : this()
    {
        BeginTime = beginTime;
        Duration = duration;
        RepeatBehavior = repeatBehavior;
    }

    public double AccelerationRatio
    {
        get => (double)GetValue(AccelerationRatioProperty);
        set => SetValue(AccelerationRatioProperty, value);
    }

    [DefaultValue(false)]
    public bool AutoReverse
    {
        get => (bool)GetValue(AutoReverseProperty);
        set => SetValue(AutoReverseProperty, value);
    }

    public TimeSpan? BeginTime
    {
        get => (TimeSpan?)GetValue(BeginTimeProperty);
        set => SetValue(BeginTimeProperty, value);
    }

    public double DecelerationRatio
    {
        get => (double)GetValue(DecelerationRatioProperty);
        set => SetValue(DecelerationRatioProperty, value);
    }


    public Duration Duration
    {
        get => (Duration)GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    public FillBehavior FillBehavior
    {
        get => (FillBehavior)GetValue(FillBehaviorProperty);
        set => SetValue(FillBehaviorProperty, value);
    }

    [DefaultValue(null)]
    [MergableProperty(false)]
    public string Name
    {
        get => (string)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }


    public RepeatBehavior RepeatBehavior
    {
        get => (RepeatBehavior)GetValue(RepeatBehaviorProperty);
        set => SetValue(RepeatBehaviorProperty, value);
    }

    [DefaultValue(1.0)]
    public double SpeedRatio
    {
        get => (double)GetValue(SpeedRatioProperty);
        set => SetValue(SpeedRatioProperty, value);
    }


    internal EventHandlersStore InternalEventHandlersStore => EventHandlersStoreField.GetValue(this);


    protected override bool FreezeCore(bool isChecking)
    {
        ValidateTimeline();
        return base.FreezeCore(isChecking);
    }

    //
    // Overrides for GetAsFrozenCore and GetCurrentValueAsFrozenCore
    // Timeline does not need to overide CloneCore and CloneCurrentValueCore
    // See the comment in CopyCommon
    //

    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceTimeline = (Timeline)sourceFreezable;
        base.GetAsFrozenCore(sourceFreezable);

        CopyCommon(sourceTimeline);
    }


    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceTimeline = (Timeline)sourceFreezable;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);

        CopyCommon(sourceTimeline);
    }


    private static void Timeline_PropertyChangedFunction(DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        ((Timeline)d).PropertyChanged(e.Property);
    }

    private static bool ValidateAccelerationDecelerationRatio(object value)
    {
        var newValue = (double)value;

        if (newValue < 0 || newValue > 1 || double.IsNaN(newValue))
            throw new ArgumentException(SR.Timing_InvalidArgAccelAndDecel, nameof(value));

        return true;
    }

    private static bool ValidateDesiredFrameRate(object value)
    {
        var desiredFrameRate = (int?)value;

        return !desiredFrameRate.HasValue || desiredFrameRate.Value > 0;
    }

    public static int? GetDesiredFrameRate(Timeline timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);

        return (int?)timeline.GetValue(DesiredFrameRateProperty);
    }

    public static void SetDesiredFrameRate(Timeline timeline, int? desiredFrameRate)
    {
        ArgumentNullException.ThrowIfNull(timeline);

        timeline.SetValue(DesiredFrameRateProperty, desiredFrameRate);
    }


    private static bool ValidateFillBehavior(object value)
    {
        return TimeEnumHelper.IsValidFillBehavior((FillBehavior)value);
    }

    private static bool ValidateSpeedRatio(object value)
    {
        var newValue = (double)value;

        if (newValue <= 0 || newValue > double.MaxValue || double.IsNaN(newValue))
            throw new ArgumentException(SR.Timing_InvalidArgFinitePositive, nameof(value));

        return true;
    }


    protected internal virtual Clock AllocateClock()
    {
        return new Clock(this);
    }

    public Clock CreateClock()
    {
        return CreateClock(true);
    }

    public Clock CreateClock(bool hasControllableRoot)
    {
        // Create the tree of clocks from this timeline
        return Clock.BuildClockTreeFromTimeline(this, hasControllableRoot);
    }

    protected internal Duration GetNaturalDuration(Clock clock)
    {
        return GetNaturalDurationCore(clock);
    }

    protected virtual Duration GetNaturalDurationCore(Clock clock)
    {
        return Duration.Automatic;
    }

    private void ValidateTimeline()
    {
        if (AccelerationRatio + DecelerationRatio > 1)
            throw new InvalidOperationException(SR.Timing_AccelAndDecelGreaterThanOne);
    }


    public event EventHandler CurrentStateInvalidated
    {
        add => AddEventHandler(CurrentStateInvalidatedKey, value);
        remove => RemoveEventHandler(CurrentStateInvalidatedKey, value);
    }

    public event EventHandler CurrentTimeInvalidated
    {
        add => AddEventHandler(CurrentTimeInvalidatedKey, value);
        remove => RemoveEventHandler(CurrentTimeInvalidatedKey, value);
    }

    public event EventHandler CurrentGlobalSpeedInvalidated
    {
        add => AddEventHandler(CurrentGlobalSpeedInvalidatedKey, value);
        remove => RemoveEventHandler(CurrentGlobalSpeedInvalidatedKey, value);
    }

    public event EventHandler Completed
    {
        add => AddEventHandler(CompletedKey, value);
        remove => RemoveEventHandler(CompletedKey, value);
    }

    public event EventHandler RemoveRequested
    {
        add => AddEventHandler(RemoveRequestedKey, value);
        remove => RemoveEventHandler(RemoveRequestedKey, value);
    }


    internal void InternalOnFreezablePropertyChanged(Timeline originalTimeline, Timeline newTimeline)
    {
        OnFreezablePropertyChanged(originalTimeline, newTimeline);
    }

    internal bool InternalFreeze(bool isChecking)
    {
        return Freeze(this, isChecking);
    }

    internal void InternalReadPreamble()
    {
        ReadPreamble();
    }

    internal void InternalWritePostscript()
    {
        WritePostscript();
    }


    private void AddEventHandler(EventPrivateKey key, Delegate handler)
    {
        WritePreamble();

        var store = EventHandlersStoreField.GetValue(this);

        if (store == null)
        {
            store = new EventHandlersStore();
            EventHandlersStoreField.SetValue(this, store);
        }

        store.Add(key, handler);
        WritePostscript();
    }

    private void CopyCommon(Timeline sourceTimeline)
    {
        // When creating a frozen copy of a Timeline we want to copy the
        // event handlers. This is for two reasons
        // 
        //   1.) Internally when creating a clock tree we use
        //       a frozen copy of the timing tree.  If that frozen
        //       copy does not preserve the event handlers then
        //       any callbacks registered on the Timelines will be lost.
        // 
        //   2.) GetAsFrozen and GetCurrentValueAsFrozen don't always clone.  
        //       If any object in the tree is frozen it'll simply return it. 
        //       If we did not copy the event handlers GetAsFrozen
        //       would return different results depending on whether a
        //       Timeline was frozen before the call.
        //       
        //
        // The other two clone methods make unfrozen clones, so it's consisent
        // to not copy the event handlers for those methods.  Cloning an object
        // is basically the only way to get a 'fresh' copy without event handlers
        // attached.  If someone wants a frozen clone they probably want an exact
        // copy of the original.

        var sourceStore = EventHandlersStoreField.GetValue(sourceTimeline);
        if (sourceStore != null)
        {
            Debug.Assert(sourceStore.Count > 0);
            EventHandlersStoreField.SetValue(this, new EventHandlersStore(sourceStore));
        }
    }

    private void RemoveEventHandler(EventPrivateKey key, Delegate handler)
    {
        WritePreamble();

        var store = EventHandlersStoreField.GetValue(this);
        if (store != null)
        {
            store.Remove(key, handler);
            if (store.Count == 0)
                // last event handler was removed -- throw away underlying EventHandlersStore
                EventHandlersStoreField.ClearValue(this);

            WritePostscript();
        }
    }


#if DEBUG

    internal void Dump()
    {
        StringBuilder builder = new()
        {
            Capacity = 1024
        };
        builder.Append("========================================\n");
        builder.Append("Timelines rooted at Timeline ");
        builder.Append(_debugIdentity);
        builder.Append('\n');
        builder.Append("----------------------------------------\n");
        BuildInfoRecursive(builder, 0);
        builder.Append("----------------------------------------\n");
        Trace.Write(builder.ToString());
    }

    internal static void DumpAll()
    {
        StringBuilder builder = new();
        var timelineCount = 0;
        builder.Capacity = 1024;
        builder.Append("========================================\n");
        builder.Append("Timelines in the GC heap\n");
        builder.Append("----------------------------------------\n");

        lock (_debugLockObject)
        {
            if (_objectTable.Count > 0)
            {
                // Output the timelines sorted by Name
                var idTable = new int[_objectTable.Count];
                _objectTable.Keys.CopyTo(idTable, 0);
                Array.Sort(idTable);

                for (var index = 0; index < idTable.Length; index++)
                {
                    var weakRef = (WeakReference)_objectTable[idTable[index]];
                    var timeline = (Timeline)weakRef.Target;
                    if (timeline != null)
                    {
                        timeline.BuildInfo(builder, 0, true);
                        timelineCount++;
                    }
                }
            }
        }

        if (timelineCount == 0) builder.Append("There are no Timelines in the GC heap.\n");

        builder.Append("----------------------------------------\n");
        Trace.Write(builder.ToString());
    }

    internal void BuildInfoRecursive(StringBuilder builder, int depth)
    {
        // Add the info for this timeline
        BuildInfo(builder, depth, true);

        // Recurse into the children
        depth++;

        if (this is TimelineGroup timelineGroup)
        {
            var children = timelineGroup.Children;
            if (children != null)
                for (var childIndex = 0; childIndex < children.Count; childIndex++)
                    children.Internal_GetItem(childIndex).BuildInfoRecursive(builder, depth);
        }
    }

    internal void BuildInfo(StringBuilder builder, int depth, bool includeDebugID)
    {
        // Start with the name of the timeline
        if (includeDebugID)
        {
            builder.Append(' ', depth);
            builder.Append("Timeline ");
            builder.Append(_debugIdentity);
        }

        builder.Append(" (");
        builder.Append(GetType().Name);

        // Build attributes
        if (Name != null)
        {
            builder.Append(", Name=\"");
            builder.Append(Name);
            builder.Append('"');
        }

        if (AccelerationRatio != 0.0f)
        {
            builder.Append(", AccelerationRatio = ");
            builder.Append(AccelerationRatio);
        }

        if (AutoReverse)
        {
            builder.Append(", AutoReverse = ");
            builder.Append(AutoReverse);
        }

        if (DecelerationRatio != 0.0f)
        {
            builder.Append(", DecelerationRatio = ");
            builder.Append(DecelerationRatio);
        }

        if (Duration != Duration.Automatic)
        {
            builder.Append(", Duration = ");
            builder.Append(Duration.ToString());
        }

        if (FillBehavior != FillBehavior.HoldEnd)
        {
            builder.Append(", FillBehavior = ");
            builder.Append(FillBehavior.ToString());
        }

        if (SpeedRatio != 1.0f)
        {
            builder.Append(", Speed = ");
            builder.Append(SpeedRatio);
        }

        builder.Append(")\n");
    }

    internal static Timeline Find(int id)
    {
        Timeline timeline = null;

        lock (_debugLockObject)
        {
            var handleReference = _objectTable[id];
            if (handleReference != null)
            {
                var weakRef = (WeakReference)handleReference;
                timeline = (Timeline)weakRef.Target;
                if (timeline == null)
                    // Object has been destroyed, so remove the weakRef.
                    _objectTable.Remove(id);
            }
        }

        return timeline;
    }

    internal static void CleanKnownTimelinesTable()
    {
        lock (_debugLockObject)
        {
            Hashtable removeTable = new();

            // Identify dead references
            foreach (DictionaryEntry e in _objectTable)
            {
                var weakRef = (WeakReference)e.Value;
                if (weakRef.Target == null) removeTable[e.Key] = weakRef;
            }

            // Remove dead references
            foreach (DictionaryEntry e in removeTable) _objectTable.Remove(e.Key);
        }
    }

#endif // DEBUG


#if DEBUG

    internal int _debugIdentity;

    internal static int _nextIdentity;
    internal static Hashtable _objectTable = new();
    internal static object _debugLockObject = new();

#endif // DEBUG
}