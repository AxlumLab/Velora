// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the Track class.
//

using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.KnownBoxes;
using MS.Internal.PresentationFramework;

namespace System.Windows.Controls.Primitives;

[Localizability(LocalizationCategory.None,
    Readability = Readability.Unreadable)] // cannot be read & localized as string    
public class Track : FrameworkElement
{
    [CommonDependencyProperty] public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register("Orientation", typeof(Orientation), typeof(Track),
            new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure),
            ScrollBar.IsValidOrientation);


    [CommonDependencyProperty] public static readonly DependencyProperty MinimumProperty =
        RangeBase.MinimumProperty.AddOwner(typeof(Track),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsArrange));


    [CommonDependencyProperty] public static readonly DependencyProperty MaximumProperty =
        RangeBase.MaximumProperty.AddOwner(typeof(Track),
            new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsArrange));


    [CommonDependencyProperty] public static readonly DependencyProperty ValueProperty =
        RangeBase.ValueProperty.AddOwner(typeof(Track),
            new FrameworkPropertyMetadata(0d,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault |
                FrameworkPropertyMetadataOptions.AffectsArrange));


    [CommonDependencyProperty] public static readonly DependencyProperty ViewportSizeProperty =
        DependencyProperty.Register("ViewportSize",
            typeof(double),
            typeof(Track),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsArrange),
            IsValidViewport);


    [CommonDependencyProperty] public static readonly DependencyProperty IsDirectionReversedProperty =
        DependencyProperty.Register("IsDirectionReversed",
            typeof(bool),
            typeof(Track),
            new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

    private RepeatButton _decreaseButton;

    // Density of scrolling units present in 1/96" of track (not thumb).  Computed during ArrangeOverride.
    // Note that density default really *is* NaN.  This corresponds to no track having been computed/displayed.


    private RepeatButton _increaseButton;
    private Thumb _thumb;
    private Visual[] _visualChildren;


    static Track()
    {
        IsEnabledProperty.OverrideMetadata(typeof(Track), new UIPropertyMetadata(OnIsEnabledChanged));
    }

    public RepeatButton DecreaseRepeatButton
    {
        get => _decreaseButton;
        set
        {
            if (_increaseButton == value) throw new NotSupportedException(SR.Track_SameButtons);
            UpdateComponent(_decreaseButton, value);
            _decreaseButton = value;

            if (_decreaseButton != null)
                CommandManager
                    .InvalidateRequerySuggested(); // Should post an idle queue item to update IsEnabled on button
        }
    }

    public Thumb Thumb
    {
        get => _thumb;
        set
        {
            UpdateComponent(_thumb, value);
            _thumb = value;
        }
    }

    public RepeatButton IncreaseRepeatButton
    {
        get => _increaseButton;
        set
        {
            if (_decreaseButton == value) throw new NotSupportedException(SR.Track_SameButtons);
            UpdateComponent(_increaseButton, value);
            _increaseButton = value;

            if (_increaseButton != null)
                CommandManager
                    .InvalidateRequerySuggested(); // Should post an idle queue item to update IsEnabled on button
        }
    }

    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double ViewportSize
    {
        get => (double)GetValue(ViewportSizeProperty);
        set => SetValue(ViewportSizeProperty, value);
    }

    public bool IsDirectionReversed
    {
        get => (bool)GetValue(IsDirectionReversedProperty);
        set => SetValue(IsDirectionReversedProperty, value);
    }

    protected override int VisualChildrenCount
    {
        get
        {
            if (_visualChildren == null || _visualChildren[0] == null)
            {
                Debug.Assert(_visualChildren == null || _visualChildren[1] == null,
                    "Child[1] should be null if Child[0] == null)");
                Debug.Assert(_visualChildren == null || _visualChildren[2] == null,
                    "Child[2] should be null if Child[0] == null)");
                return 0;
            }

            if (_visualChildren[1] == null)
            {
                Debug.Assert(_visualChildren[2] == null, "Child[2] should be null if Child[1] == null)");
                return 1;
            }

            return _visualChildren[2] == null ? 2 : 3;
        }
    }


    private double ThumbCenterOffset { get; set; } = double.NaN;

    private double Density { get; set; } = double.NaN;

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 28;


    public virtual double ValueFromPoint(Point pt)
    {
        double val;
        // Find distance from center of thumb to given point.
        if (Orientation == Orientation.Horizontal)
            val = Value + ValueFromDistance(pt.X - ThumbCenterOffset, pt.Y - RenderSize.Height * 0.5);
        else
            val = Value + ValueFromDistance(pt.X - RenderSize.Width * 0.5, pt.Y - ThumbCenterOffset);
        return Math.Max(Minimum, Math.Min(Maximum, val));
    }

    public virtual double ValueFromDistance(double horizontal, double vertical)
    {
        double scale = IsDirectionReversed ? -1 : 1;
        //
        // Note: To implement 'Snap-Back' feature, we could check whether the point is far away from center of the track.
        // If so, just return current value (this should move the Thumb back to its original localtion).
        //
        if (Orientation == Orientation.Horizontal) return scale * horizontal * Density;

        // Increases in y cause decreases in Sliders value
        return -1 * scale * vertical * Density;
    }


    private void UpdateComponent(Control oldValue, Control newValue)
    {
        if (oldValue != newValue)
        {
            const int VisualChildrenCount = 3;
            const int VisualChildrenMaxIndex = 2;
            _visualChildren ??= new Visual[VisualChildrenCount];

            // Notify the visual layer that the old component has been removed
            if (oldValue != null)
                RemoveVisualChild(oldValue);

            var itemIndex = 0;
            var nullIndex = 0;

            // Find the Count of the items
            while (nullIndex < VisualChildrenCount && _visualChildren[nullIndex] != null)
                nullIndex++;

            // Find the oldValue item index
            while (itemIndex < VisualChildrenMaxIndex && _visualChildren[itemIndex] != oldValue)
                itemIndex++;

            Debug.Assert(_visualChildren[itemIndex] == oldValue, "Attempt to add a 4th item into _visualChildren");

            // In case we're replacing a value, we need to shift the items to the left first, and then append newValue as last
            nullIndex--;
            if (itemIndex < nullIndex)
            {
                Array.Copy(_visualChildren, itemIndex + 1, _visualChildren, itemIndex, nullIndex - itemIndex);
                _visualChildren[nullIndex] = newValue;
            }
            else // In case there are still leftover NULL items (empty spots) or it is the last one, we just append
            {
                _visualChildren[itemIndex] = newValue;
            }

            AddVisualChild(newValue);

            InvalidateMeasure();
            InvalidateArrange();
        }
    }

    private static bool IsValidViewport(object o)
    {
        var d = (double)o;
        return d >= 0.0 || double.IsNaN(d);
    }


    protected override Visual GetVisualChild(int index)
    {
        return _visualChildren?[index] ??
               throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        Size desiredSize = new(0.0, 0.0);

        // Only measure thumb
        // Repeat buttons will be sized based on thumb
        if (Thumb != null)
        {
            Thumb.Measure(availableSize);
            desiredSize = Thumb.DesiredSize;
        }

        if (!double.IsNaN(ViewportSize))
        {
            // ScrollBar can shrink to 0 in the direction of scrolling
            if (Orientation == Orientation.Vertical)
                desiredSize.Height = 0.0;
            else
                desiredSize.Width = 0.0;
        }

        return desiredSize;
    }

    // Force length of one of track's pieces to be > 0 and less than tracklength
    private static void CoerceLength(ref double componentLength, double trackLength)
    {
        if (componentLength < 0)
            componentLength = 0.0;
        else if (componentLength > trackLength || double.IsNaN(componentLength)) componentLength = trackLength;
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        double decreaseButtonLength, thumbLength, increaseButtonLength;

        var isVertical = Orientation == Orientation.Vertical;


        var viewportSize = Math.Max(0.0, ViewportSize);

        // If viewport is NaN, compute thumb's size based on its desired size,
        // otherwise compute the thumb base on the viewport and extent properties
        if (double.IsNaN(ViewportSize))
        {
            ComputeSliderLengths(arrangeSize, isVertical, out decreaseButtonLength, out thumbLength,
                out increaseButtonLength);
        }
        else
        {
            // Don't arrange if there's not enough content or the track is too small
            if (!ComputeScrollBarLengths(arrangeSize, viewportSize, isVertical, out decreaseButtonLength,
                    out thumbLength, out increaseButtonLength)) return arrangeSize;
        }

        // Layout the pieces of track

        Point offset = new();
        var pieceSize = arrangeSize;
        var isDirectionReversed = IsDirectionReversed;

        if (isVertical)
        {
            // Vertical Normal   :    |Inc Button |
            //                        |Thumb      |
            //                        |Dec Button | 
            // Vertical Reversed :    |Dec Button |
            //                        |Thumb      |
            //                        |Inc Button | 

            CoerceLength(ref decreaseButtonLength, arrangeSize.Height);
            CoerceLength(ref increaseButtonLength, arrangeSize.Height);
            CoerceLength(ref thumbLength, arrangeSize.Height);

            offset.Y = isDirectionReversed ? decreaseButtonLength + thumbLength : 0.0;
            pieceSize.Height = increaseButtonLength;

            IncreaseRepeatButton?.Arrange(new Rect(offset, pieceSize));


            offset.Y = isDirectionReversed ? 0.0 : increaseButtonLength + thumbLength;
            pieceSize.Height = decreaseButtonLength;

            DecreaseRepeatButton?.Arrange(new Rect(offset, pieceSize));


            offset.Y = isDirectionReversed ? decreaseButtonLength : increaseButtonLength;
            pieceSize.Height = thumbLength;

            Thumb?.Arrange(new Rect(offset, pieceSize));

            ThumbCenterOffset = offset.Y + thumbLength * 0.5;
        }
        else
        {
            // Horizontal Normal   :    |Dec Button |Thumb| Inc Button| 
            // Horizontal Reversed :    |Inc Button |Thumb| Dec Button|

            CoerceLength(ref decreaseButtonLength, arrangeSize.Width);
            CoerceLength(ref increaseButtonLength, arrangeSize.Width);
            CoerceLength(ref thumbLength, arrangeSize.Width);

            offset.X = isDirectionReversed ? increaseButtonLength + thumbLength : 0.0;
            pieceSize.Width = decreaseButtonLength;

            DecreaseRepeatButton?.Arrange(new Rect(offset, pieceSize));


            offset.X = isDirectionReversed ? 0.0 : decreaseButtonLength + thumbLength;
            pieceSize.Width = increaseButtonLength;

            IncreaseRepeatButton?.Arrange(new Rect(offset, pieceSize));


            offset.X = isDirectionReversed ? increaseButtonLength : decreaseButtonLength;
            pieceSize.Width = thumbLength;

            Thumb?.Arrange(new Rect(offset, pieceSize));

            ThumbCenterOffset = offset.X + thumbLength * 0.5;
        }

        return arrangeSize;
    }


    // Computes the length of the decrease button, thumb and increase button
    // Thumb's size is based on it's desired size
    private void ComputeSliderLengths(Size arrangeSize, bool isVertical, out double decreaseButtonLength,
        out double thumbLength, out double increaseButtonLength)
    {
        var min = Minimum;
        var range = Math.Max(0.0, Maximum - min);
        var offset = Math.Min(range, Value - min);

        double trackLength;

        // Compute thumb size
        if (isVertical)
        {
            trackLength = arrangeSize.Height;
            thumbLength = Thumb == null ? 0 : Thumb.DesiredSize.Height;
        }
        else
        {
            trackLength = arrangeSize.Width;
            thumbLength = Thumb == null ? 0 : Thumb.DesiredSize.Width;
        }

        CoerceLength(ref thumbLength, trackLength);

        var remainingTrackLength = trackLength - thumbLength;

        decreaseButtonLength = remainingTrackLength * offset / range;
        CoerceLength(ref decreaseButtonLength, remainingTrackLength);

        increaseButtonLength = remainingTrackLength - decreaseButtonLength;
        CoerceLength(ref increaseButtonLength, remainingTrackLength);

        Debug.Assert(decreaseButtonLength >= 0.0 && decreaseButtonLength <= remainingTrackLength,
            "decreaseButtonLength is outside bounds");
        Debug.Assert(increaseButtonLength >= 0.0 && increaseButtonLength <= remainingTrackLength,
            "increaseButtonLength is outside bounds");

        Density = range / remainingTrackLength;
    }

    // Computes the length of the decrease button, thumb and increase button
    // Thumb's size is based on viewport and extent
    // returns false if the track should be hidden
    private bool ComputeScrollBarLengths(Size arrangeSize, double viewportSize, bool isVertical,
        out double decreaseButtonLength, out double thumbLength, out double increaseButtonLength)
    {
        var min = Minimum;
        var range = Math.Max(0.0, Maximum - min);
        var offset = Math.Min(range, Value - min);

        Debug.Assert(DoubleUtil.GreaterThanOrClose(offset, 0.0), "Invalid offest (negative value).");

        var extent = Math.Max(0.0, range) + viewportSize;

        double trackLength;

        // Compute thumb size
        double thumbMinLength;
        if (isVertical)
        {
            trackLength = arrangeSize.Height;
            // Try to use the apps resource if it exists, fall back to SystemParameters if it doesn't
            var buttonHeightResource = TryFindResource(SystemParameters.VerticalScrollBarButtonHeightKey);
            var buttonHeight = buttonHeightResource is double
                ? (double)buttonHeightResource
                : SystemParameters.VerticalScrollBarButtonHeight;
            thumbMinLength = Math.Floor(buttonHeight * 0.5);
        }
        else
        {
            trackLength = arrangeSize.Width;
            // Try to use the apps resource if it exists, fall back to SystemParameters if it doesn't
            var buttonWidthResource = TryFindResource(SystemParameters.HorizontalScrollBarButtonWidthKey);
            var buttonWidth = buttonWidthResource is double
                ? (double)buttonWidthResource
                : SystemParameters.HorizontalScrollBarButtonWidth;
            thumbMinLength = Math.Floor(buttonWidth * 0.5);
        }

        thumbLength = trackLength * viewportSize / extent;
        CoerceLength(ref thumbLength, trackLength);

        thumbLength = Math.Max(thumbMinLength, thumbLength);


        // If we don't have enough content to scroll, disable the track.
        var notEnoughContentToScroll = DoubleUtil.LessThanOrClose(range, 0.0);
        var thumbLongerThanTrack = thumbLength > trackLength;

        // if there's not enough content or the thumb is longer than the track, 
        // hide the track and don't arrange the pieces
        if (notEnoughContentToScroll || thumbLongerThanTrack)
        {
            if (Visibility != Visibility.Hidden) Visibility = Visibility.Hidden;

            ThumbCenterOffset = double.NaN;
            Density = double.NaN;
            decreaseButtonLength = 0.0;
            increaseButtonLength = 0.0;
            return false; // don't arrange
        }

        if (Visibility != Visibility.Visible) Visibility = Visibility.Visible;

        // Compute lengths of increase and decrease button
        var remainingTrackLength = trackLength - thumbLength;
        decreaseButtonLength = remainingTrackLength * offset / range;
        CoerceLength(ref decreaseButtonLength, remainingTrackLength);

        increaseButtonLength = remainingTrackLength - decreaseButtonLength;
        CoerceLength(ref increaseButtonLength, remainingTrackLength);

        Density = range / remainingTrackLength;

        return true;
    }


    // Bind track to templated parent
    private void BindToTemplatedParent(DependencyProperty target, DependencyProperty source)
    {
        if (!HasNonDefaultValue(target))
        {
            Binding binding = new()
            {
                RelativeSource = RelativeSource.TemplatedParent,
                Path = new PropertyPath(source)
            };
            SetBinding(target, binding);
        }
    }

    // Bind thumb or repeat button to templated parent
    private void BindChildToTemplatedParent(FrameworkElement element, DependencyProperty target,
        DependencyProperty source)
    {
        if (element != null && !element.HasNonDefaultValue(target))
        {
            Binding binding = new()
            {
                Source = TemplatedParent,
                Path = new PropertyPath(source)
            };
            element.SetBinding(target, binding);
        }
    }

    internal override void OnPreApplyTemplate()
    {
        base.OnPreApplyTemplate();


        if (TemplatedParent is RangeBase rangeBase)
        {
            BindToTemplatedParent(MinimumProperty, RangeBase.MinimumProperty);
            BindToTemplatedParent(MaximumProperty, RangeBase.MaximumProperty);
            BindToTemplatedParent(ValueProperty, RangeBase.ValueProperty);

            // Setup ScrollBar specific bindings

            if (rangeBase is ScrollBar scrollBar)
            {
                BindToTemplatedParent(ViewportSizeProperty, ScrollBar.ViewportSizeProperty);
                BindToTemplatedParent(OrientationProperty, ScrollBar.OrientationProperty);
            }
            else
            {
                // Setup Slider specific bindings

                if (rangeBase is Slider slider)
                {
                    BindToTemplatedParent(OrientationProperty, Slider.OrientationProperty);
                    BindToTemplatedParent(IsDirectionReversedProperty, Slider.IsDirectionReversedProperty);

                    BindChildToTemplatedParent(DecreaseRepeatButton, RepeatButton.DelayProperty, Slider.DelayProperty);
                    BindChildToTemplatedParent(DecreaseRepeatButton, RepeatButton.IntervalProperty,
                        Slider.IntervalProperty);
                    BindChildToTemplatedParent(IncreaseRepeatButton, RepeatButton.DelayProperty, Slider.DelayProperty);
                    BindChildToTemplatedParent(IncreaseRepeatButton, RepeatButton.IntervalProperty,
                        Slider.IntervalProperty);
                }
            }
        }
    }


    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // When IsEnabled of UIElement changes the InputManager.HitTestInvalidatedAsync is
        // queued to be executed at input priority. This execution will eventually call Mouse.Synchronize
        // which may result in addition of new elements to the route of routed events from that moment.
        // Tracks are usually associated with triggers which enables them when IsMouseOver is true.
        // A combination of all these works good for Mouse and pen based stylus, because MouseMoves are generated
        // beforehand independent of respective 'Down' events due to firsthand Mouse moves/ InRange pen moves, 
        // and hence HitTestInvalidatedAsync gets executed much before the 'Down' event appears. This is not true for
        // Touch because there is no equivalent of InRange pen moves in touch. 
        // 
        //  Pen based event flow
        //      StylusInRange 
        //          |
        //          V
        //      StylusMove --> Generates a Mouse Move --> enqueues HitTestInvalidatedAsync
        //          |
        //          V
        //      HitTestInvalidatedAsync (an input priority dispactcher operation)
        //          |
        //          V
        //      StylusDown --> Generates MouseDown (at this moment Track is already in the route)
        //
        //
        //  Finger based event flow
        //      StylusDown --> Generates a Mouse Move (to sync the cursor) --> enqueues HitTestInvalidatedAsync --> Followed by TouchDown --> Followed by MouseDown
        //          |
        //          V
        //      HitTestInvalidatedAsync (an input priority dispactcher operation)
        //
        //
        // Note that in pen based stylus, the HitTestInvalidatedAsync gets executed before the MouseDown, and hence the track is
        // included into its route and things work fine. Where as in finger based stylus, since the MouseMove is generated due to
        // StylusDown, HitTestInvalidateAsync (which is the next operation in the queue) doesnt get executed till after MouseDown is routed
        // (which happens in the same dispatcher operation) and hence the Track doesn't get included into the route of MouseDown and things dont work.
        // The fix here is to do the Mouse.Synchronize ourselves synchrounously when IsEnabled of Track changes, instead of waiting
        // for the next input dispatcher operation to happen.
        if ((bool)e.NewValue) Mouse.Synchronize();
    }
}