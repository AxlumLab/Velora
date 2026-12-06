// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: 
//              
//

using System.Windows.Automation.Peers;
using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

[ContentProperty("Model")]
public sealed class ModelUIElement3D : UIElement3D
{
    public static readonly DependencyProperty ModelProperty =
        DependencyProperty.Register(
            "Model",
            typeof(Model3D),
            typeof(ModelUIElement3D),
            new PropertyMetadata(ModelPropertyChanged),
            delegate { return MediaContext.CurrentMediaContext.WriteAccessEnabled; });

    public Model3D Model
    {
        get => (Model3D)GetValue(ModelProperty);

        set => SetValue(ModelProperty, value);
    }

    private static void ModelPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var owner = (ModelUIElement3D)d;

        // if it's not a subproperty change, then we need to change the protected Model property of Visual3D
        if (!e.IsASubPropertyChange) owner.Visual3DModel = (Model3D)e.NewValue;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new UIElement3DAutomationPeer(this);
    }
}