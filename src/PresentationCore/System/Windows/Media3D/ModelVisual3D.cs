// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

[ContentProperty("Children")]
public class ModelVisual3D : Visual3D, IAddChild
{
    public static readonly DependencyProperty ContentProperty =
        DependencyProperty.Register(
            "Content",
            typeof(Model3D),
            typeof(ModelVisual3D),
            new PropertyMetadata(ContentPropertyChanged),
            delegate { return MediaContext.CurrentMediaContext.WriteAccessEnabled; });


    public new static readonly DependencyProperty TransformProperty = Visual3D.TransformProperty;


    private readonly Visual3DCollection _children;


    public ModelVisual3D()
    {
        _children = new Visual3DCollection(this);
    }

    protected sealed override int Visual3DChildrenCount => _children.Count;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Visual3DCollection Children
    {
        get
        {
            VerifyAPIReadOnly();

            return _children;
        }
    }

    public Model3D Content
    {
        get => (Model3D)GetValue(ContentProperty);

        set => SetValue(ContentProperty, value);
    }

    public new Transform3D Transform
    {
        get => (Transform3D)GetValue(TransformProperty);

        set => SetValue(TransformProperty, value);
    }

    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);


        if (value is not Visual3D visual3D)
            throw new ArgumentException(SR.Format(SR.Collection_BadType, GetType().Name, value.GetType().Name,
                nameof(Visual3D)));

        Children.Add(visual3D);
    }

    void IAddChild.AddText(string text)
    {
        // The only text we accept is whitespace, which we ignore.
        foreach (var c in text)
            if (!char.IsWhiteSpace(c))
                throw new InvalidOperationException(SR.Format(SR.AddText_Invalid, GetType().Name));
    }


    protected sealed override Visual3D GetVisual3DChild(int index)
    {
        //VisualCollection does the range check for index
        return _children[index];
    }

    private static void ContentPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var owner = (ModelVisual3D)d;

        // if it's not a subproperty change, then we need to change the protected Model property of Visual3D
        if (!e.IsASubPropertyChange) owner.Visual3DModel = (Model3D)e.NewValue;
    }
}