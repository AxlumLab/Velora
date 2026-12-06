// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Contains the Viewbox Decorator class.
//              Spec at Viewbox.xml
//

using System.Collections;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls;

public enum StretchDirection
{
    UpOnly,

    DownOnly,

    Both
}

public class Viewbox : Decorator
{
    public static readonly DependencyProperty StretchProperty
        = DependencyProperty.Register(
            "Stretch", // Property name
            typeof(Stretch), // Property type
            typeof(Viewbox), // Property owner
            new FrameworkPropertyMetadata(Stretch.Uniform, FrameworkPropertyMetadataOptions.AffectsMeasure),
            ValidateStretchValue);

    public static readonly DependencyProperty StretchDirectionProperty
        = DependencyProperty.Register(
            "StretchDirection", // Property name
            typeof(StretchDirection), // Property type
            typeof(Viewbox), // Property owner
            new FrameworkPropertyMetadata(StretchDirection.Both, FrameworkPropertyMetadataOptions.AffectsMeasure),
            ValidateStretchDirectionValue);


    private ContainerVisual _internalVisual;


    static Viewbox()
    {
        ControlsTraceLogger.AddControl(TelemetryControls.ViewBox);
    }


    private ContainerVisual InternalVisual
    {
        get
        {
            if (_internalVisual == null)
            {
                _internalVisual = new ContainerVisual();
                AddVisualChild(_internalVisual);
            }

            return _internalVisual;
        }
    }

    private UIElement InternalChild
    {
        get
        {
            var vc = InternalVisual.Children;
            if (vc.Count != 0) return vc[0] as UIElement;
            return null;
        }
        set
        {
            var vc = InternalVisual.Children;
            if (vc.Count != 0) vc.Clear();
            vc.Add(value);
        }
    }

    private Transform InternalTransform
    {
        get => InternalVisual.Transform;
        set => InternalVisual.Transform = value;
    }

    public override UIElement Child
    {
        //everything is the same as on Decorator, the only difference is to insert intermediate Visual to
        //specify scaling transform
        get => InternalChild;

        set
        {
            var old = InternalChild;

            if (old != value)
            {
                //need to remove old element from logical tree
                RemoveLogicalChild(old);

                if (value != null) AddLogicalChild(value);

                InternalChild = value;

                InvalidateMeasure();
            }
        }
    }

    protected override int VisualChildrenCount => 1 /* Always have internal container visual */;

    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            if (InternalChild == null) return EmptyEnumerator.Instance;

            return new SingleChildEnumerator(InternalChild);
        }
    }

    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    public StretchDirection StretchDirection
    {
        get => (StretchDirection)GetValue(StretchDirectionProperty);
        set => SetValue(StretchDirectionProperty, value);
    }

    private static bool ValidateStretchValue(object value)
    {
        var s = (Stretch)value;
        return s is Stretch.Uniform
            or Stretch.None
            or Stretch.Fill
            or Stretch.UniformToFill;
    }

    private static bool ValidateStretchDirectionValue(object value)
    {
        var sd = (StretchDirection)value;
        return sd is StretchDirection.Both
            or StretchDirection.DownOnly
            or StretchDirection.UpOnly;
    }

    protected override Visual GetVisualChild(int index)
    {
        if (index != 0) throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
        return InternalVisual;
    }


    protected override Size MeasureOverride(Size constraint)
    {
        var child = InternalChild;
        Size parentSize = new();

        if (child != null)
        {
            // Initialize child constraint to infinity.  We need to get a "natural" size for the child in absence of constraint.
            // Note that an author *can* impose a constraint on a child by using Height/Width, &c... properties 
            Size infinteConstraint = new(double.PositiveInfinity, double.PositiveInfinity);

            child.Measure(infinteConstraint);
            var childSize = child.DesiredSize;

            var scalefac = ComputeScaleFactor(constraint, childSize, Stretch, StretchDirection);

            parentSize.Width = scalefac.Width * childSize.Width;
            parentSize.Height = scalefac.Height * childSize.Height;
        }

        return parentSize;
    }


    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var child = InternalChild;
        if (child != null)
        {
            var childSize = child.DesiredSize;

            // Compute scaling factors from arrange size and the measured child content size
            var scalefac = ComputeScaleFactor(arrangeSize, childSize, Stretch, StretchDirection);

            InternalTransform = new ScaleTransform(scalefac.Width, scalefac.Height);

            // Arrange the child to the desired size 
            child.Arrange(new Rect(new Point(), child.DesiredSize));

            //return the size oocupied by scaled child
            arrangeSize.Width = scalefac.Width * childSize.Width;
            arrangeSize.Height = scalefac.Height * childSize.Height;
        }

        return arrangeSize;
    }


    internal static Size ComputeScaleFactor(Size availableSize,
        Size contentSize,
        Stretch stretch,
        StretchDirection stretchDirection)
    {
        // Compute scaling factors to use for axes
        var scaleX = 1.0;
        var scaleY = 1.0;

        var isConstrainedWidth = !double.IsPositiveInfinity(availableSize.Width);
        var isConstrainedHeight = !double.IsPositiveInfinity(availableSize.Height);

        if ((stretch == Stretch.Uniform || stretch == Stretch.UniformToFill || stretch == Stretch.Fill)
            && (isConstrainedWidth || isConstrainedHeight))
        {
            // Compute scaling factors for both axes
            scaleX = DoubleUtil.IsZero(contentSize.Width) ? 0.0 : availableSize.Width / contentSize.Width;
            scaleY = DoubleUtil.IsZero(contentSize.Height) ? 0.0 : availableSize.Height / contentSize.Height;

            if (!isConstrainedWidth) scaleX = scaleY;
            else if (!isConstrainedHeight) scaleY = scaleX;
            else
                // If not preserving aspect ratio, then just apply transform to fit
                switch (stretch)
                {
                    case Stretch.Uniform: //Find minimum scale that we use for both axes
                        var minscale = scaleX < scaleY ? scaleX : scaleY;
                        scaleX = scaleY = minscale;
                        break;

                    case Stretch.UniformToFill: //Find maximum scale that we use for both axes
                        var maxscale = scaleX > scaleY ? scaleX : scaleY;
                        scaleX = scaleY = maxscale;
                        break;

                    case Stretch.Fill: //We already computed the fill scale factors above, so just use them
                        break;
                }

            //Apply stretch direction by bounding scales.
            //In the uniform case, scaleX=scaleY, so this sort of clamping will maintain aspect ratio
            //In the uniform fill case, we have the same result too.
            //In the fill case, note that we change aspect ratio, but that is okay
            switch (stretchDirection)
            {
                case StretchDirection.UpOnly:
                    if (scaleX < 1.0) scaleX = 1.0;
                    if (scaleY < 1.0) scaleY = 1.0;
                    break;

                case StretchDirection.DownOnly:
                    if (scaleX > 1.0) scaleX = 1.0;
                    if (scaleY > 1.0) scaleY = 1.0;
                    break;

                case StretchDirection.Both:
                    break;
            }
        }

        //Return this as a size now
        return new Size(scaleX, scaleY);
    }
}