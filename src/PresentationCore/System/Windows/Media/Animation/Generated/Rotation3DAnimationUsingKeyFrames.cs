// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Collections;
using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media.Media3D;
using MS.Internal.KnownBoxes;
using MS.Internal.PresentationCore;

namespace System.Windows.Media.Animation;

[ContentProperty("KeyFrames")]
public class Rotation3DAnimationUsingKeyFrames : Rotation3DAnimationBase, IKeyFrameAnimation, IAddChild
{
    private bool _areKeyTimesValid;

    private Rotation3DKeyFrameCollection _keyFrames;
    private ResolvedKeyFrameEntry[] _sortedResolvedKeyFrames;


    public Rotation3DAnimationUsingKeyFrames()
    {
        _areKeyTimesValid = true;
    }

    public Rotation3DKeyFrameCollection KeyFrames
    {
        get
        {
            ReadPreamble();

            // The reason we don't just set _keyFrames to the empty collection
            // in the first place is that null tells us that the user has not
            // asked for the collection yet. The first time they ask for the
            // collection and we're unfrozen, policy dictates that we give
            // them a new unfrozen collection. All subsequent times they will
            // get whatever collection is present, whether frozen or unfrozen.

            if (_keyFrames == null)
            {
                if (IsFrozen)
                {
                    _keyFrames = Rotation3DKeyFrameCollection.Empty;
                }
                else
                {
                    WritePreamble();

                    _keyFrames = new Rotation3DKeyFrameCollection();

                    OnFreezablePropertyChanged(null, _keyFrames);

                    WritePostscript();
                }
            }

            return _keyFrames;
        }
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            WritePreamble();

            if (value != _keyFrames)
            {
                OnFreezablePropertyChanged(_keyFrames, value);
                _keyFrames = value;

                WritePostscript();
            }
        }
    }


    public bool IsAdditive
    {
        get => (bool)GetValue(IsAdditiveProperty);
        set => SetValueInternal(IsAdditiveProperty, BooleanBoxes.Box(value));
    }

    public bool IsCumulative
    {
        get => (bool)GetValue(IsCumulativeProperty);
        set => SetValueInternal(IsCumulativeProperty, BooleanBoxes.Box(value));
    }

    private TimeSpan LargestTimeSpanKeyTime
    {
        get
        {
            var hasTimeSpanKeyTime = false;
            var largestTimeSpanKeyTime = TimeSpan.Zero;

            if (_keyFrames != null)
            {
                var keyFrameCount = _keyFrames.Count;

                for (var index = 0; index < keyFrameCount; index++)
                {
                    var keyTime = _keyFrames[index].KeyTime;

                    if (keyTime.Type == KeyTimeType.TimeSpan)
                    {
                        hasTimeSpanKeyTime = true;

                        if (keyTime.TimeSpan > largestTimeSpanKeyTime) largestTimeSpanKeyTime = keyTime.TimeSpan;
                    }
                }
            }

            if (hasTimeSpanKeyTime) return largestTimeSpanKeyTime;

            return TimeSpan.FromSeconds(1.0);
        }
    }


    void IAddChild.AddChild(object child)
    {
        WritePreamble();

        ArgumentNullException.ThrowIfNull(child);

        AddChild(child);

        WritePostscript();
    }

    void IAddChild.AddText(string childText)
    {
        ArgumentNullException.ThrowIfNull(childText);

        AddText(childText);
    }


    IList IKeyFrameAnimation.KeyFrames
    {
        get => KeyFrames;
        set => KeyFrames = (Rotation3DKeyFrameCollection)value;
    }


    public new Rotation3DAnimationUsingKeyFrames Clone()
    {
        return (Rotation3DAnimationUsingKeyFrames)base.Clone();
    }


    public new Rotation3DAnimationUsingKeyFrames CloneCurrentValue()
    {
        return (Rotation3DAnimationUsingKeyFrames)base.CloneCurrentValue();
    }

    protected override bool FreezeCore(bool isChecking)
    {
        var canFreeze = base.FreezeCore(isChecking);

        canFreeze &= Freeze(_keyFrames, isChecking);

        if (canFreeze & !_areKeyTimesValid) ResolveKeyTimes();

        return canFreeze;
    }

    protected override void OnChanged()
    {
        _areKeyTimesValid = false;

        base.OnChanged();
    }


    protected override Freezable CreateInstanceCore()
    {
        return new Rotation3DAnimationUsingKeyFrames();
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceAnimation = (Rotation3DAnimationUsingKeyFrames)sourceFreezable;
        base.CloneCore(sourceFreezable);

        CopyCommon(sourceAnimation, /* isCurrentValueClone = */ false);
    }

    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceAnimation = (Rotation3DAnimationUsingKeyFrames)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);

        CopyCommon(sourceAnimation, /* isCurrentValueClone = */ true);
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        var sourceAnimation = (Rotation3DAnimationUsingKeyFrames)source;
        base.GetAsFrozenCore(source);

        CopyCommon(sourceAnimation, /* isCurrentValueClone = */ false);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        var sourceAnimation = (Rotation3DAnimationUsingKeyFrames)source;
        base.GetCurrentValueAsFrozenCore(source);

        CopyCommon(sourceAnimation, /* isCurrentValueClone = */ true);
    }

    private void CopyCommon(Rotation3DAnimationUsingKeyFrames sourceAnimation, bool isCurrentValueClone)
    {
        _areKeyTimesValid = sourceAnimation._areKeyTimesValid;

        if (_areKeyTimesValid
            && sourceAnimation._sortedResolvedKeyFrames != null)
            // _sortedResolvedKeyFrames is an array of ResolvedKeyFrameEntry so the notion of CurrentValueClone doesn't apply
            _sortedResolvedKeyFrames = (ResolvedKeyFrameEntry[])sourceAnimation._sortedResolvedKeyFrames.Clone();

        if (sourceAnimation._keyFrames != null)
        {
            if (isCurrentValueClone)
                _keyFrames = (Rotation3DKeyFrameCollection)sourceAnimation._keyFrames.CloneCurrentValue();
            else
                _keyFrames = sourceAnimation._keyFrames.Clone();

            OnFreezablePropertyChanged(null, _keyFrames);
        }
    }

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected virtual void AddChild(object child)
    {
        if (child is Rotation3DKeyFrame keyFrame)
            KeyFrames.Add(keyFrame);
        else
            throw new ArgumentException(SR.Animation_ChildMustBeKeyFrame, nameof(child));
    }

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected virtual void AddText(string childText)
    {
        throw new InvalidOperationException(SR.Animation_NoTextChildren);
    }


    protected sealed override Rotation3D GetCurrentValueCore(
        Rotation3D defaultOriginValue,
        Rotation3D defaultDestinationValue,
        AnimationClock animationClock)
    {
        Debug.Assert(animationClock.CurrentState != ClockState.Stopped);

        if (_keyFrames == null) return defaultDestinationValue;

        // We resolved our KeyTimes when we froze, but also got notified
        // of the frozen state and therefore invalidated ourselves.
        if (!_areKeyTimesValid) ResolveKeyTimes();

        if (_sortedResolvedKeyFrames == null) return defaultDestinationValue;

        var currentTime = animationClock.CurrentTime.Value;
        var keyFrameCount = _sortedResolvedKeyFrames.Length;
        var maxKeyFrameIndex = keyFrameCount - 1;

        Rotation3D currentIterationValue;

        Debug.Assert(maxKeyFrameIndex >= 0,
            "maxKeyFrameIndex is less than zero which means we don't actually have any key frames.");

        var currentResolvedKeyFrameIndex = 0;

        // Skip all the key frames with key times lower than the current time.
        // currentResolvedKeyFrameIndex will be greater than maxKeyFrameIndex 
        // if we are past the last key frame.
        while (currentResolvedKeyFrameIndex < keyFrameCount
               && currentTime > _sortedResolvedKeyFrames[currentResolvedKeyFrameIndex]._resolvedKeyTime)
            currentResolvedKeyFrameIndex++;

        // If there are multiple key frames at the same key time, be sure to go to the last one.
        while (currentResolvedKeyFrameIndex < maxKeyFrameIndex
               && currentTime == _sortedResolvedKeyFrames[currentResolvedKeyFrameIndex + 1]._resolvedKeyTime)
            currentResolvedKeyFrameIndex++;

        if (currentResolvedKeyFrameIndex == keyFrameCount)
        {
            // Past the last key frame.
            currentIterationValue = GetResolvedKeyFrameValue(maxKeyFrameIndex);
        }
        else if (currentTime == _sortedResolvedKeyFrames[currentResolvedKeyFrameIndex]._resolvedKeyTime)
        {
            // Exactly on a key frame.
            currentIterationValue = GetResolvedKeyFrameValue(currentResolvedKeyFrameIndex);
        }
        else
        {
            // Between two key frames.
            var currentSegmentProgress = 0.0;
            Rotation3D fromValue;

            if (currentResolvedKeyFrameIndex == 0)
            {
                // The current key frame is the first key frame so we have
                // some special rules for determining the fromValue and an
                // optimized method of calculating the currentSegmentProgress.                                        

                // If we're additive we want the base value to be a zero value
                // so that if there isn't a key frame at time 0.0, we'll use
                // the zero value for the time 0.0 value and then add that 
                // later to the base value.
                if (IsAdditive)
                    fromValue = AnimatedTypeHelpers.GetZeroValueRotation3D(defaultOriginValue);
                else
                    fromValue = defaultOriginValue;

                // Current segment time divided by the segment duration.
                // Note: the reason this works is that we know that we're in
                // the first segment, so we can assume:
                //
                // currentTime.TotalMilliseconds                                  = current segment time
                // _sortedResolvedKeyFrames[0]._resolvedKeyTime.TotalMilliseconds = current segment duration

                currentSegmentProgress = currentTime.TotalMilliseconds
                                         / _sortedResolvedKeyFrames[0]._resolvedKeyTime.TotalMilliseconds;
            }
            else
            {
                var previousResolvedKeyFrameIndex = currentResolvedKeyFrameIndex - 1;
                var previousResolvedKeyTime = _sortedResolvedKeyFrames[previousResolvedKeyFrameIndex]._resolvedKeyTime;

                fromValue = GetResolvedKeyFrameValue(previousResolvedKeyFrameIndex);

                var segmentCurrentTime = currentTime - previousResolvedKeyTime;
                var segmentDuration = _sortedResolvedKeyFrames[currentResolvedKeyFrameIndex]._resolvedKeyTime -
                                      previousResolvedKeyTime;

                currentSegmentProgress = segmentCurrentTime.TotalMilliseconds
                                         / segmentDuration.TotalMilliseconds;
            }

            currentIterationValue = GetResolvedKeyFrame(currentResolvedKeyFrameIndex)
                .InterpolateValue(fromValue, currentSegmentProgress);
        }


        // If we're cumulative, we need to multiply the final key frame
        // value by the current repeat count and add this to the return
        // value.
        if (IsCumulative)
        {
            var currentRepeat = (double)(animationClock.CurrentIteration - 1);

            if (currentRepeat > 0.0)
                currentIterationValue = AnimatedTypeHelpers.AddRotation3D(
                    currentIterationValue,
                    AnimatedTypeHelpers.ScaleRotation3D(GetResolvedKeyFrameValue(maxKeyFrameIndex), currentRepeat));
        }

        // If we're additive we need to add the base value to the return value.
        if (IsAdditive) return AnimatedTypeHelpers.AddRotation3D(defaultOriginValue, currentIterationValue);


        return currentIterationValue;
    }

    protected sealed override Duration GetNaturalDurationCore(Clock clock)
    {
        return new Duration(LargestTimeSpanKeyTime);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeKeyFrames()
    {
        ReadPreamble();

        return _keyFrames != null
               && _keyFrames.Count > 0;
    }

    private Rotation3D GetResolvedKeyFrameValue(int resolvedKeyFrameIndex)
    {
        Debug.Assert(_areKeyTimesValid,
            "The key frames must be resolved and sorted before calling GetResolvedKeyFrameValue");

        return GetResolvedKeyFrame(resolvedKeyFrameIndex).Value;
    }

    private Rotation3DKeyFrame GetResolvedKeyFrame(int resolvedKeyFrameIndex)
    {
        Debug.Assert(_areKeyTimesValid,
            "The key frames must be resolved and sorted before calling GetResolvedKeyFrame");

        return _keyFrames[_sortedResolvedKeyFrames[resolvedKeyFrameIndex]._originalKeyFrameIndex];
    }

    private void ResolveKeyTimes()
    {
        Debug.Assert(!_areKeyTimesValid,
            "KeyFrameRotation3DAnimaton.ResolveKeyTimes() shouldn't be called if the key times are already valid.");

        var keyFrameCount = 0;

        if (_keyFrames != null) keyFrameCount = _keyFrames.Count;

        if (keyFrameCount == 0)
        {
            _sortedResolvedKeyFrames = null;
            _areKeyTimesValid = true;
            return;
        }

        _sortedResolvedKeyFrames = new ResolvedKeyFrameEntry[keyFrameCount];

        var index = 0;

        // Initialize the _originalKeyFrameIndex.
        for (; index < keyFrameCount; index++) _sortedResolvedKeyFrames[index]._originalKeyFrameIndex = index;

        // calculationDuration represents the time span we will use to resolve
        // percent key times. This is defined as the value in the following
        // precedence order:
        //   1. The animation's duration, but only if it is a time span, not auto or forever.
        //   2. The largest time span specified key time of all the key frames.
        //   3. 1 second, to match the From/To/By animations.

        var calculationDuration = TimeSpan.Zero;

        var duration = Duration;

        if (duration.HasTimeSpan)
            calculationDuration = duration.TimeSpan;
        else
            calculationDuration = LargestTimeSpanKeyTime;

        var maxKeyFrameIndex = keyFrameCount - 1;
        List<KeyTimeBlock> unspecifiedBlocks = new();
        var hasPacedKeyTimes = false;

        //
        // Pass 1: Resolve Percent and Time key times.
        //

        index = 0;
        while (index < keyFrameCount)
        {
            var keyTime = _keyFrames[index].KeyTime;

            switch (keyTime.Type)
            {
                case KeyTimeType.Percent:

                    _sortedResolvedKeyFrames[index]._resolvedKeyTime = TimeSpan.FromMilliseconds(
                        keyTime.Percent * calculationDuration.TotalMilliseconds);
                    index++;
                    break;

                case KeyTimeType.TimeSpan:

                    _sortedResolvedKeyFrames[index]._resolvedKeyTime = keyTime.TimeSpan;

                    index++;
                    break;

                case KeyTimeType.Paced:
                case KeyTimeType.Uniform:

                    if (index == maxKeyFrameIndex)
                    {
                        // If the last key frame doesn't have a specific time
                        // associated with it its resolved key time will be
                        // set to the calculationDuration, which is the
                        // defined in the comments above where it is set. 
                        // Reason: We only want extra time at the end of the
                        // key frames if the user specifically states that
                        // the last key frame ends before the animation ends.

                        _sortedResolvedKeyFrames[index]._resolvedKeyTime = calculationDuration;
                        index++;
                    }
                    else if (index == 0
                             && keyTime.Type == KeyTimeType.Paced)
                    {
                        // Note: It's important that this block come after
                        // the previous if block because of rule precendence.

                        // If the first key frame in a multi-frame key frame
                        // collection is paced, we set its resolved key time
                        // to 0.0 for performance reasons.  If we didn't, the
                        // resolved key time list would be dependent on the
                        // base value which can change every animation frame
                        // in many cases.

                        _sortedResolvedKeyFrames[index]._resolvedKeyTime = TimeSpan.Zero;
                        index++;
                    }
                    else
                    {
                        if (keyTime.Type == KeyTimeType.Paced) hasPacedKeyTimes = true;

                        KeyTimeBlock block = new()
                        {
                            BeginIndex = index
                        };

                        // NOTE: We don't want to go all the way up to the
                        // last frame because if it is Uniform or Paced its
                        // resolved key time will be set to the calculation 
                        // duration using the logic above.
                        //
                        // This is why the logic is:
                        //    ((++index) < maxKeyFrameIndex)
                        // instead of:
                        //    ((++index) < keyFrameCount)

                        while (++index < maxKeyFrameIndex)
                        {
                            var type = _keyFrames[index].KeyTime.Type;

                            if (type is KeyTimeType.Percent
                                or KeyTimeType.TimeSpan)
                                break;

                            if (type == KeyTimeType.Paced) hasPacedKeyTimes = true;
                        }

                        Debug.Assert(index < keyFrameCount,
                            "The end index for a block of unspecified key frames is out of bounds.");

                        block.EndIndex = index;
                        unspecifiedBlocks.Add(block);
                    }

                    break;
            }
        }

        //
        // Pass 2: Resolve Uniform key times.
        //

        for (var j = 0; j < unspecifiedBlocks.Count; j++)
        {
            var block = unspecifiedBlocks[j];

            var blockBeginTime = TimeSpan.Zero;

            if (block.BeginIndex > 0) blockBeginTime = _sortedResolvedKeyFrames[block.BeginIndex - 1]._resolvedKeyTime;

            // The number of segments is equal to the number of key
            // frames we're working on plus 1.  Think about the case
            // where we're working on a single key frame.  There's a
            // segment before it and a segment after it.
            //
            //  Time known         Uniform           Time known
            //  ^                  ^                 ^
            //  |                  |                 |
            //  |   (segment 1)    |   (segment 2)   |

            long segmentCount = block.EndIndex - block.BeginIndex + 1;
            var uniformTimeStep =
                TimeSpan.FromTicks((_sortedResolvedKeyFrames[block.EndIndex]._resolvedKeyTime - blockBeginTime).Ticks /
                                   segmentCount);

            index = block.BeginIndex;
            var resolvedTime = blockBeginTime + uniformTimeStep;

            while (index < block.EndIndex)
            {
                _sortedResolvedKeyFrames[index]._resolvedKeyTime = resolvedTime;

                resolvedTime += uniformTimeStep;
                index++;
            }
        }

        //
        // Pass 3: Resolve Paced key times.
        //

        if (hasPacedKeyTimes) ResolvePacedKeyTimes();

        //
        // Sort resolved key frame entries.
        //

        Array.Sort(_sortedResolvedKeyFrames);

        _areKeyTimesValid = true;
    }

    private void ResolvePacedKeyTimes()
    {
        Debug.Assert(_keyFrames != null && _keyFrames.Count > 2,
            "Caller must guard against calling this method when there are insufficient keyframes.");

        // If the first key frame is paced its key time has already
        // been resolved, so we start at index 1.

        var index = 1;
        var maxKeyFrameIndex = _sortedResolvedKeyFrames.Length - 1;

        do
        {
            if (_keyFrames[index].KeyTime.Type == KeyTimeType.Paced)
            {
                //
                // We've found a paced key frame so this is the
                // beginning of a paced block.
                //

                // The first paced key frame in this block.
                var firstPacedBlockKeyFrameIndex = index;

                // List of segment lengths for this paced block.
                List<double> segmentLengths = new();

                // The resolved key time for the key frame before this
                // block which we'll use as our starting point.
                var prePacedBlockKeyTime = _sortedResolvedKeyFrames[index - 1]._resolvedKeyTime;

                // The total of the segment lengths of the paced key
                // frames in this block.
                var totalLength = 0.0;

                // The key value of the previous key frame which will be
                // used to determine the segment length of this key frame.
                var prevKeyValue = _keyFrames[index - 1].Value;

                do
                {
                    var currentKeyValue = _keyFrames[index].Value;

                    // Determine the segment length for this key frame and
                    // add to the total length.
                    totalLength += AnimatedTypeHelpers.GetSegmentLengthRotation3D(prevKeyValue, currentKeyValue);

                    // Temporarily store the distance into the total length 
                    // that this key frame represents in the resolved
                    // key times array to be converted to a resolved key
                    // time outside of this loop.
                    segmentLengths.Add(totalLength);

                    // Prepare for the next iteration.
                    prevKeyValue = currentKeyValue;
                    index++;
                } while (index < maxKeyFrameIndex
                         && _keyFrames[index].KeyTime.Type == KeyTimeType.Paced);

                // index is currently set to the index of the key frame
                // after the last paced key frame.  This will always
                // be a valid index because we limit ourselves with 
                // maxKeyFrameIndex.

                // We need to add the distance between the last paced key
                // frame and the next key frame to get the total distance
                // inside the key frame block.
                totalLength += AnimatedTypeHelpers.GetSegmentLengthRotation3D(prevKeyValue, _keyFrames[index].Value);

                // Calculate the time available in the resolved key time space.
                var pacedBlockDuration = _sortedResolvedKeyFrames[index]._resolvedKeyTime - prePacedBlockKeyTime;

                // Convert lengths in segmentLengths list to resolved
                // key times for the paced key frames in this block.
                for (int i = 0, currentKeyFrameIndex = firstPacedBlockKeyFrameIndex;
                     i < segmentLengths.Count;
                     i++, currentKeyFrameIndex++)
                    // The resolved key time for each key frame is:
                    // 
                    // The key time of the key frame before this paced block
                    // + ((the percentage of the way through the total length)
                    //    * the resolved key time space available for the block)
                    _sortedResolvedKeyFrames[currentKeyFrameIndex]._resolvedKeyTime = prePacedBlockKeyTime +
                        TimeSpan.FromMilliseconds(
                            segmentLengths[i] / totalLength * pacedBlockDuration.TotalMilliseconds);
            }
            else
            {
                index++;
            }
        } while (index < maxKeyFrameIndex);
    }


    private struct KeyTimeBlock
    {
        public int BeginIndex;
        public int EndIndex;
    }
}