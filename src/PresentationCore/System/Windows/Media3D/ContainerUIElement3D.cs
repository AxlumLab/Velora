// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: 
//              
//

using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

[ContentProperty("Children")]
public sealed class ContainerUIElement3D : UIElement3D
{
    private readonly Visual3DCollection _children;


    public ContainerUIElement3D()
    {
        _children = new Visual3DCollection(this);
    }

    protected override int Visual3DChildrenCount => _children.Count;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Visual3DCollection Children
    {
        get
        {
            VerifyAPIReadOnly();

            return _children;
        }
    }


    protected override Visual3D GetVisual3DChild(int index)
    {
        //Visual3DCollection does the range check for index
        return _children[index];
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new UIElement3DAutomationPeer(this);
    }
}