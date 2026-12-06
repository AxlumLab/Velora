// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using MS.Win32;

namespace System.Windows.Documents;

internal class TextServicesDisplayAttributePropertyRanges : TextServicesPropertyRanges
{
    internal TextServicesDisplayAttributePropertyRanges(TextStore textstore)
        : base(textstore, UnsafeNativeMethods.GUID_PROP_ATTRIBUTE)
    {
    }


    internal override void OnRange(
        UnsafeNativeMethods.ITfProperty property,
        int ecReadOnly,
        UnsafeNativeMethods.ITfRange range)
    {
        var guidatom = GetInt32Value(ecReadOnly, property, range);
        if (guidatom != 0)
        {
            TextServicesDisplayAttribute attr;
            attr = GetDisplayAttribute(guidatom);
            if (attr != null)
            {
                ConvertToTextPosition(range, out var start, out var end);

                attr.Apply(start, end);
            }
        }
    }

    internal override void OnEndEdit(UnsafeNativeMethods.ITfContext context,
        int ecReadOnly,
        UnsafeNativeMethods.ITfEditRecord editRecord)
    {
        Guid displayAttributeGuid;
        UnsafeNativeMethods.ITfRange[] attributeRanges;
        int guidAtom;
        TextServicesDisplayAttribute displayAttribute;

        //
        // Remove any existing display attribute highlights.
        //

#if UNUSED_IME_HIGHLIGHT_LAYER
        if (_highlightLayer != null)
        {
            this.TextStore.TextContainer.Highlights.RemoveLayer(_highlightLayer);
            _highlightLayer = null;
        }
#endif

        //
        // Remove any existing composition adorner for display attribute.
        //

        _compositionAdorner?.Uninitialize();
        _compositionAdorner = null;

        //
        // Look for new ones.
        //

        // Get the DisplayAttributeProperty.
        displayAttributeGuid = Guid;
        context.GetProperty(ref displayAttributeGuid, out UnsafeNativeMethods.ITfProperty displayAttributeProperty);
        // Get a range enumerator for the property.
        if (displayAttributeProperty.EnumRanges(ecReadOnly,
                out UnsafeNativeMethods.IEnumTfRanges attributeRangeEnumerator, null) == NativeMethods.S_OK)
        {
            attributeRanges = new UnsafeNativeMethods.ITfRange[1];

            // Walk each range.
            while (attributeRangeEnumerator.Next(1, attributeRanges, out int fetched) == NativeMethods.S_OK)
            {
                // Get a DisplayAttribute for this range.
                guidAtom = GetInt32Value(ecReadOnly, displayAttributeProperty, attributeRanges[0]);
                displayAttribute = GetDisplayAttribute(guidAtom);

                if (displayAttribute != null && !displayAttribute.IsEmptyAttribute())
                {
                    // Set a matching highlight for the attribute range.
                    ConvertToTextPosition(attributeRanges[0], out var start, out var end);

                    if (start != null)
                    {
#if UNUSED_IME_HIGHLIGHT_LAYER
                    // Demand create the highlight layer.
                    if (_highlightLayer == null)
                    {
                        _highlightLayer = new DisplayAttributeHighlightLayer();
                    }
#endif

                        if (_compositionAdorner == null)
                        {
                            _compositionAdorner = new CompositionAdorner(TextStore.TextView);
                            _compositionAdorner.Initialize(TextStore.TextView);
                        }

#if UNUSED_IME_HIGHLIGHT_LAYER
                    // Need to pass the foreground and background color of the composition
                    _highlightLayer.Add(start, end, /*TextDecorationCollection:*/null);
#endif

                        // Add the attribute range into CompositionAdorner.
                        _compositionAdorner.AddAttributeRange(start, end, displayAttribute);
                    }
                }

#if !WPF_XPLAT
                Marshal.ReleaseComObject(attributeRanges[0]);
#endif
            }

#if UNUSED_IME_HIGHLIGHT_LAYER
            if (_highlightLayer != null)
            {
                this.TextStore.TextContainer.Highlights.AddLayer(_highlightLayer);
            }
#endif

            if (_compositionAdorner != null)
            {
                // Update the layout to get the acurated rectangle from calling GetRectangleFromTextPosition
                TextStore.RenderScope.UpdateLayout();

                // Invalidate the composition adorner to render the composition attribute ranges.
                _compositionAdorner.InvalidateAdorner();
            }

#if !WPF_XPLAT
            Marshal.ReleaseComObject(attributeRangeEnumerator);
#endif
        }

#if !WPF_XPLAT
        Marshal.ReleaseComObject(displayAttributeProperty);
#endif
    }

    // Callback from TextServicesProperty.OnLayoutUpdated.
    // Updates composition display attribute adorner on-screen location.
    internal void OnLayoutUpdated()
    {
        _compositionAdorner?.InvalidateAdorner();
    }


    private static TextServicesDisplayAttribute GetDisplayAttribute(int guidatom)
    {
        TextServicesDisplayAttribute attr = null;

        // Demand create the cache.
        _attributes ??= new Hashtable();

        attr = (TextServicesDisplayAttribute)_attributes[guidatom];

        if (attr != null)
            return attr;

        //
        // Use category manager to convert guidatom to GUID.
        //
        if (UnsafeNativeMethods.TF_CreateCategoryMgr(out UnsafeNativeMethods.ITfCategoryMgr catmgr) !=
            NativeMethods.S_OK)
            return null;

        if (catmgr == null)
            return null;

        catmgr.GetGUID(guidatom, out Guid guid);
#if !WPF_XPLAT
        Marshal.ReleaseComObject(catmgr);
#endif

        // GetGUID could fail and reutrn GUID_NULL.
        if (guid.Equals(UnsafeNativeMethods.Guid_Null))
            return null;

        //
        // Use DisplayAttributeMgr to get TF_DISPLAYATTRIBUTE.
        //
        if (UnsafeNativeMethods.TF_CreateDisplayAttributeMgr(out UnsafeNativeMethods.ITfDisplayAttributeMgr dam) !=
            NativeMethods.S_OK)
            return null;

        if (dam == null)
            return null;

        dam.GetDisplayAttributeInfo(ref guid, out UnsafeNativeMethods.ITfDisplayAttributeInfo dai, out Guid clsid);
        if (dai != null)
        {
            dai.GetAttributeInfo(out UnsafeNativeMethods.TF_DISPLAYATTRIBUTE tfattr);
            attr = new TextServicesDisplayAttribute(tfattr);
#if !WPF_XPLAT
            Marshal.ReleaseComObject(dai);
#endif

            //
            // cache this into our hashtable.
            //
            _attributes[guidatom] = attr;
        }

#if !WPF_XPLAT
        Marshal.ReleaseComObject(dam);
#endif
        return attr;
    }

    private int GetInt32Value(int ecReadOnly, UnsafeNativeMethods.ITfProperty property,
        UnsafeNativeMethods.ITfRange range)
    {
        var obj = GetValue(ecReadOnly, property, range);
        if (obj == null)
            return 0;

        return (int)obj;
    }


    // Attribute cache.
    // this is an unbounded cache, it should have an upper bound.  Use MRUTinyCache instead?
    private static Hashtable _attributes;

#if UNUSED_IME_HIGHLIGHT_LAYER
    // Highlights for our display attributes.
    private DisplayAttributeHighlightLayer _highlightLayer;
#endif

    // CompositionAdorner for displaying the composition attributes.
    private CompositionAdorner _compositionAdorner;
}