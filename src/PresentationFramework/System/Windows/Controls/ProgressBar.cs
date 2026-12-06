// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
// Implementation of ProgressBar control.
//


using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using MS.Internal;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

[TemplatePart(Name = "PART_Track", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_Indicator", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_GlowRect", Type = typeof(FrameworkElement))]
public class ProgressBar : RangeBase
{
    private const string TrackTemplateName = "PART_Track";
    private const string IndicatorTemplateName = "PART_Indicator";
    private const string GlowingRectTemplateName = "PART_GlowRect";


    public static readonly DependencyProperty IsIndeterminateProperty =
        DependencyProperty.Register(
            "IsIndeterminate",
            typeof(bool),
            typeof(ProgressBar),
            new FrameworkPropertyMetadata(
                false,
                OnIsIndeterminateChanged));

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            "Orientation",
            typeof(Orientation),
            typeof(ProgressBar),
            new FrameworkPropertyMetadata(
                Orientation.Horizontal,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnOrientationChanged),
            IsValidOrientation);

    private static readonly DependencyObjectType _dType;
    private FrameworkElement _glow;
    private FrameworkElement _indicator;

    private FrameworkElement _track;

    static ProgressBar()
    {
        FocusableProperty.OverrideMetadata(typeof(ProgressBar), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ProgressBar),
            new FrameworkPropertyMetadata(typeof(ProgressBar)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(ProgressBar));

        // Set default to 100.0
        MaximumProperty.OverrideMetadata(typeof(ProgressBar), new FrameworkPropertyMetadata(100.0));
        ForegroundProperty.OverrideMetadata(typeof(ProgressBar), new FrameworkPropertyMetadata(OnForegroundChanged));

        ControlsTraceLogger.AddControl(TelemetryControls.ProgressBar);
    }

    public ProgressBar()
    {
        // Hook a change handler for IsVisible so we can start/stop animating.
        // Ideally we would do this by overriding metadata, but it's a read-only
        // property so we can't.
        IsVisibleChanged += (s, e) =>
        {
            UpdateAnimation();

            // Update the visual state when IsVisible changes for performance reasons.
            // See comment in ChangeVisualState for an explanation.
            if (_glow == null)
                UpdateVisualState();
        };
    }

    public bool IsIndeterminate
    {
        get => (bool)GetValue(IsIndeterminateProperty);
        set => SetValue(IsIndeterminateProperty, value);
    }

    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default 
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    private static void OnIsIndeterminateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var progressBar = (ProgressBar)d;

        // Invalidate automation peer
        var peer = UIElementAutomationPeer.FromElement(progressBar) as ProgressBarAutomationPeer;
        peer?.InvalidatePeer();

        progressBar.SetProgressBarGlowElementBrush();

        progressBar.SetProgressBarIndicatorLength();

        progressBar.UpdateVisualState();
    }

    private static void OnForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var progressBar = (ProgressBar)d;
        progressBar.SetProgressBarGlowElementBrush();
    }

    internal static bool IsValidOrientation(object o)
    {
        var value = (Orientation)o;
        return value is Orientation.Horizontal
            or Orientation.Vertical;
    }

    private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var progressBar = (ProgressBar)d;
        progressBar.SetProgressBarIndicatorLength();
    }


    // Set the width/height of the contract parts
    private void SetProgressBarIndicatorLength()
    {
        if (_track != null && _indicator != null)
        {
            var min = Minimum;
            var max = Maximum;
            var val = Value;

            // When indeterminate or maximum == minimum, have the indicator stretch the 
            // whole length of track
            var percent = IsIndeterminate || max <= min ? 1.0 : (val - min) / (max - min);
            _indicator.Width = percent * _track.ActualWidth;
            UpdateAnimation();
        }
    }

    // This is used to set the correct brush/opacity mask on the indicator.
    private void SetProgressBarGlowElementBrush()
    {
        if (_glow == null)
            return;

        _glow.InvalidateProperty(OpacityMaskProperty);
        _glow.InvalidateProperty(Shape.FillProperty);
        if (IsIndeterminate)
        {
            if (Foreground is SolidColorBrush)
            {
                var color = ((SolidColorBrush)Foreground).Color;
                //Create the gradient
                LinearGradientBrush b = new()
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 0)
                };

                b.GradientStops.Add(new GradientStop(Colors.Transparent, 0.0));
                b.GradientStops.Add(new GradientStop(color, 0.4));
                b.GradientStops.Add(new GradientStop(color, 0.6));
                b.GradientStops.Add(new GradientStop(Colors.Transparent, 1.0));
                _glow.SetCurrentValue(Shape.FillProperty, b);
            }
            else
            {
                // This is not a solid color brush so we will need an opacity mask.
                LinearGradientBrush mask = new()
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 0)
                };
                mask.GradientStops.Add(new GradientStop(Colors.Transparent, 0.0));
                mask.GradientStops.Add(new GradientStop(Colors.Black, 0.4));
                mask.GradientStops.Add(new GradientStop(Colors.Black, 0.6));
                mask.GradientStops.Add(new GradientStop(Colors.Transparent, 1.0));
                _glow.SetCurrentValue(OpacityMaskProperty, mask);
                _glow.SetCurrentValue(Shape.FillProperty, Foreground);
            }
        }
    }

    //This creates the repeating animation
    private void UpdateAnimation()
    {
        if (_glow != null)
        {
            if (IsVisible && _glow.Width > 0 && _indicator.Width > 0)
            {
                //Set up the animation
                var endPos = _indicator.Width + _glow.Width;
                var startPos = -1 * _glow.Width;

                var translateTime = TimeSpan.FromSeconds((int)(endPos - startPos) / 200.0); // travel at 200px /second
                var pauseTime = TimeSpan.FromSeconds(1.0); // pause 1 second between animations
                TimeSpan startTime;

                //Is the animation currenly running (with one pixel fudge factor)
                if (DoubleUtil.GreaterThan(_glow.Margin.Left, startPos) &&
                    DoubleUtil.LessThan(_glow.Margin.Left, endPos - 1))
                    // make it appear that the timer already started.
                    // To do this find out how many pixels the glow has moved and divide by the speed to get time.
                    startTime = TimeSpan.FromSeconds(-1 * (_glow.Margin.Left - startPos) / 200.0);
                else
                    startTime = TimeSpan.Zero;

                ThicknessAnimationUsingKeyFrames animation = new()
                {
                    BeginTime = startTime,
                    Duration = new Duration(translateTime + pauseTime),
                    RepeatBehavior = RepeatBehavior.Forever
                };

                //Start with the glow hidden on the left.
                animation.KeyFrames.Add(new LinearThicknessKeyFrame(new Thickness(startPos, 0, 0, 0),
                    TimeSpan.FromSeconds(0)));
                //Move to the glow hidden on the right.
                animation.KeyFrames.Add(new LinearThicknessKeyFrame(new Thickness(endPos, 0, 0, 0), translateTime));
                //There is a pause after the glow is off screen

                _glow.BeginAnimation(MarginProperty, animation);
            }
            else
            {
                _glow.BeginAnimation(MarginProperty, null);
            }
        }
    }


    internal override void ChangeVisualState(bool useTransitions)
    {
        // We change the visual state to determinate when not IsVisible for performance reasons.
        // By default, the animation for the Indeterminate state will continue even when the progress bar is not visible.
        if (!IsIndeterminate || !IsVisible)
            VisualStateManager.GoToState(this, VisualStates.StateDeterminate, useTransitions);
        else
            VisualStateManager.GoToState(this, VisualStates.StateIndeterminate, useTransitions);

        // Dont call base.ChangeVisualState because we dont want to pick up those state changes (SL compat).
        ChangeValidationVisualState(useTransitions);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ProgressBarAutomationPeer(this);
    }

    protected override void OnMinimumChanged(double oldMinimum, double newMinimum)
    {
        base.OnMinimumChanged(oldMinimum, newMinimum);
        SetProgressBarIndicatorLength();
    }

    protected override void OnMaximumChanged(double oldMaximum, double newMaximum)
    {
        base.OnMaximumChanged(oldMaximum, newMaximum);
        SetProgressBarIndicatorLength();
    }

    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        SetProgressBarIndicatorLength();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _track?.SizeChanged -= OnTrackSizeChanged;

        _track = GetTemplateChild(TrackTemplateName) as FrameworkElement;
        _indicator = GetTemplateChild(IndicatorTemplateName) as FrameworkElement;
        _glow = GetTemplateChild(GlowingRectTemplateName) as FrameworkElement;

        _track?.SizeChanged += OnTrackSizeChanged;

        if (IsIndeterminate)
            SetProgressBarGlowElementBrush();
    }

    private void OnTrackSizeChanged(object sender, SizeChangedEventArgs e)
    {
        SetProgressBarIndicatorLength();
    }
}