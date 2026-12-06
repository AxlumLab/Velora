// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media.Animation;

namespace System.Windows.Media;

public partial class MediaTimeline : Timeline, IUriContext
{
    internal const uint LastTimelineFlag = 0x1;

    private Uri _baseUri;


    internal ITypeDescriptorContext _context;

    public MediaTimeline(Uri source) : this()
    {
        Source = source;
    }

    internal MediaTimeline(ITypeDescriptorContext context, Uri source) : this()
    {
        _context = context;
        Source = source;
    }

    public MediaTimeline()
    {
    }

    public MediaTimeline(TimeSpan? beginTime) : this()
    {
        BeginTime = beginTime;
    }

    public MediaTimeline(TimeSpan? beginTime, Duration duration)
        : this()
    {
        BeginTime = beginTime;
        Duration = duration;
    }

    public MediaTimeline(TimeSpan? beginTime, Duration duration, RepeatBehavior repeatBehavior)
        : this()
    {
        BeginTime = beginTime;
        Duration = duration;
        RepeatBehavior = repeatBehavior;
    }


    Uri IUriContext.BaseUri
    {
        get => _baseUri;
        set => _baseUri = value;
    }


    protected internal override Clock AllocateClock()
    {
        if (Source == null) throw new InvalidOperationException(SR.Media_UriNotSpecified);

        MediaClock mediaClock = new(this);

        return mediaClock;
    }

    protected override bool FreezeCore(bool isChecking)
    {
        var canFreeze = base.FreezeCore(isChecking);
        if (!canFreeze) return false;

        // First, if checking, make sure that we don't have any expressions
        // on our properties.  (base.FreezeCore takes care of animations)
        if (isChecking) canFreeze &= !HasExpression(LookupEntry(SourceProperty.GlobalIndex), SourceProperty);

        return canFreeze;
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceTimeline = (MediaTimeline)sourceFreezable;
        base.CloneCore(sourceFreezable);

        CopyCommon(sourceTimeline);
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceTimeline = (MediaTimeline)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);

        CopyCommon(sourceTimeline);
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        var sourceTimeline = (MediaTimeline)source;
        base.GetAsFrozenCore(source);

        CopyCommon(sourceTimeline);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        var sourceTimeline = (MediaTimeline)source;
        base.GetCurrentValueAsFrozenCore(source);

        CopyCommon(sourceTimeline);
    }

    private void CopyCommon(MediaTimeline sourceTimeline)
    {
        _context = sourceTimeline._context;
        _baseUri = sourceTimeline._baseUri;
    }

    public new MediaClock CreateClock()
    {
        return (MediaClock)base.CreateClock();
    }

    protected override Duration GetNaturalDurationCore(Clock clock)
    {
        var mc = (MediaClock)clock;
        if (mc.Player == null) return Duration.Automatic;

        return mc.Player.NaturalDuration;
    }


    public override string ToString()
    {
        if (null == Source)
            throw new InvalidOperationException(SR.Media_UriNotSpecified);

        return Source.ToString();
    }
}