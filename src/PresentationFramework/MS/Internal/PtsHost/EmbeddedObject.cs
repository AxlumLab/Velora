// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Definition for embedded object inside a text paragraph.
//

using System.Windows;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;

namespace MS.Internal.PtsHost;

internal abstract class EmbeddedObject
{
    internal int Dcp;

    protected EmbeddedObject(int dcp)
    {
        Dcp = dcp;
    }

    internal abstract DependencyObject Element { get; }

    internal virtual void Dispose()
    {
    }

    internal abstract void Update(EmbeddedObject newObject);
}

internal class AttachedObject : EmbeddedObject
{
    internal BaseParagraph Para;

    internal AttachedObject(int dcp, BaseParagraph para)
        : base(dcp)
    {
        Para = para;
    }

    internal override DependencyObject Element => Para.Element;

    internal override void Dispose()
    {
        Para.Dispose();
        Para = null;
        base.Dispose();
    }

    internal override void Update(EmbeddedObject newObject)
    {
        var newAttachedObject = newObject as AttachedObject;
        ErrorHandler.Assert(newAttachedObject != null, ErrorHandler.EmbeddedObjectTypeMismatch);
        ErrorHandler.Assert(newAttachedObject.Element.Equals(Element), ErrorHandler.EmbeddedObjectOwnerMismatch);
        Dcp = newAttachedObject.Dcp;
        Para.SetUpdateInfo(PTS.FSKCHANGE.fskchInside, false);
    }
}

internal sealed class InlineObject : EmbeddedObject
{
    private readonly TextParagraph _para;

    private UIElementIsland _uiElementIsland;

    internal InlineObject(int dcp, UIElementIsland uiElementIsland, TextParagraph para)
        : base(dcp)
    {
        _para = para;
        _uiElementIsland = uiElementIsland;
        _uiElementIsland.DesiredSizeChanged += _para.OnUIElementDesiredSizeChanged;
    }

    internal override DependencyObject Element => _uiElementIsland.Root;

    internal override void Dispose()
    {
        _uiElementIsland?.DesiredSizeChanged -= _para.OnUIElementDesiredSizeChanged;
        base.Dispose();
    }

    internal override void Update(EmbeddedObject newObject)
    {
        // These should definitely be the same
        var newInline = newObject as InlineObject;

        ErrorHandler.Assert(newInline != null, ErrorHandler.EmbeddedObjectTypeMismatch);
        ErrorHandler.Assert(newInline._uiElementIsland == _uiElementIsland, ErrorHandler.EmbeddedObjectOwnerMismatch);

        // We've ensured ownership is still with the old InlineObject, so we now null this out to prevent dispose from disconnecting.
        newInline._uiElementIsland = null;
    }
}

internal sealed class FigureObject : AttachedObject
{
    internal FigureObject(int dcp, FigureParagraph para)
        : base(dcp, para)
    {
    }
}

internal sealed class FloaterObject : AttachedObject
{
    internal FloaterObject(int dcp, FloaterParagraph para)
        : base(dcp, para)
    {
    }
}