// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Viewport3D element is a UIElement that contains a 3D
// scene and a camera that defines the scene's projection into the 2D
// rectangle of the control.
//

using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using MS.Internal;
using MS.Internal.KnownBoxes;

namespace System.Windows.Controls;

[ContentProperty("Children")]
[Localizability(LocalizationCategory.NeverLocalize)]
public class Viewport3D : FrameworkElement, IAddChild
{
    public static readonly DependencyProperty CameraProperty =
        Viewport3DVisual.CameraProperty.AddOwner(
            typeof(Viewport3D),
            new FrameworkPropertyMetadata(
                FreezableOperations.GetAsFrozen(new PerspectiveCamera()),
                OnCameraChanged));

    private static readonly DependencyPropertyKey ChildrenPropertyKey =
        DependencyProperty.RegisterReadOnly(
            "Children",
            typeof(Visual3DCollection),
            typeof(Viewport3D),
            new FrameworkPropertyMetadata((object)null));

    public static readonly DependencyProperty ChildrenProperty = ChildrenPropertyKey.DependencyProperty;


    private readonly Viewport3DVisual _viewport3DVisual;


    static Viewport3D()
    {
        // Viewport3Ds do not really have a "Desired Bounds" since the
        // camera frustum is scaled to the width of the viewport rect.
        // As a result, layout never imposes a clip on Viewport3D.
        //
        // This makes it very easy to render Visual3Ds outside of the
        // layout bounds.  Most framework users find this surprising.
        // As a result, we clip Viewport3Ds to bounds by default.
        ClipToBoundsProperty.OverrideMetadata(typeof(Viewport3D), new PropertyMetadata(BooleanBoxes.TrueBox));
    }

    public Viewport3D()
    {
        _viewport3DVisual = new Viewport3DVisual
        {
            // The value for the Camera property and the Children property on Viewport3D
            // will also be the value for these properties on the Viewport3DVisual we
            // create as an internal Visual child.  This then will cause these values to
            // be shared, which will break property inheritance, dynamic resource references
            // and databinding.  To prevent this, we mark the internal
            // Viewport3DVisual.CanBeInheritanceContext to be false, allowing Camera and
            // Children to only pick up value context from the Viewport3D (this).
            CanBeInheritanceContext = false
        };

        AddVisualChild(_viewport3DVisual);

        // XamlSerializer does not support RO DPs
        //
        //  The XamlSerializer currently only serializes locally set properties.  To
        //  work around this we intentionally promote our ReadOnly Children
        //  property to locally set.
        //
        SetValue(ChildrenPropertyKey, _viewport3DVisual.Children);

        _viewport3DVisual.SetInheritanceContextForChildren(this);
    }

    public Camera Camera
    {
        get => (Camera)GetValue(CameraProperty);
        set => SetValue(CameraProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Visual3DCollection Children => (Visual3DCollection)GetValue(ChildrenProperty);

    protected override int VisualChildrenCount =>
        //children are added in the constructor
        1;


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);


        if (value is not Visual3D visual3D)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(Visual3D)),
                nameof(value));

        Children.Add(visual3D);
    }

    void IAddChild.AddText(string text)
    {
        // The only text we accept is whitespace, which we ignore.
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    private static void OnCameraChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var owner = (Viewport3D)d;

        if (!e.IsASubPropertyChange) owner._viewport3DVisual.Camera = (Camera)e.NewValue;
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new Viewport3DAutomationPeer(this);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Rect newBounds = new(new Point(), finalSize);
        _viewport3DVisual.Viewport = newBounds;

        return finalSize;
    }

    protected override Visual GetVisualChild(int index)
    {
        //added in the constructor so 1 children always exist
        return index switch
        {
            0 => _viewport3DVisual,
            _ => throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange)
        };
    }
}