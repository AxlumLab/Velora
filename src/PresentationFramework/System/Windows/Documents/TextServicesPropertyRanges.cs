// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using MS.Win32;
namespace System.Windows.Documents;

internal class TextServicesPropertyRanges
{
    // The refrence of TextStore.


    // GUID of ITfProperty
    private Guid _guid;

    internal TextServicesPropertyRanges(
        TextStore textstore,
        Guid guid)
    {
        _guid = guid;
        TextStore = textstore;
    }


    protected Guid Guid => _guid;

    protected TextStore TextStore { get; }


    internal virtual void OnRange(UnsafeNativeMethods.ITfProperty property,
        int ecReadonly,
        UnsafeNativeMethods.ITfRange range)
    {
    }

    internal virtual void OnEndEdit(UnsafeNativeMethods.ITfContext context,
        int ecReadOnly,
        UnsafeNativeMethods.ITfEditRecord editRecord)
    {
        UnsafeNativeMethods.IEnumTfRanges ranges;
        UnsafeNativeMethods.ITfProperty prop = null;

        ranges = GetPropertyUpdate(editRecord);

        UnsafeNativeMethods.ITfRange[] outRanges;
        outRanges = new UnsafeNativeMethods.ITfRange[1];
        while (ranges.Next(1, outRanges, out int fetched) == 0)
        {
            //
            // check the element has enabled dynamic property.
            //

            ConvertToTextPosition(outRanges[0], out var start, out var end);

            if (prop == null)
                context.GetProperty(ref _guid, out prop);


            if (prop.EnumRanges(ecReadOnly, out UnsafeNativeMethods.IEnumTfRanges rangesProp, outRanges[0]) == 0)
            {
                UnsafeNativeMethods.ITfRange[] outRangesProp;
                outRangesProp = new UnsafeNativeMethods.ITfRange[1];
                while (rangesProp.Next(1, outRangesProp, out fetched) == 0)
                {
                    OnRange(prop, ecReadOnly, outRangesProp[0]);
#if !WPF_XPLAT
                    Marshal.ReleaseComObject(outRangesProp[0]);
#endif
                }
#if !WPF_XPLAT
                Marshal.ReleaseComObject(rangesProp);
#endif
            }

#if !WPF_XPLAT
            Marshal.ReleaseComObject(outRanges[0]);
#endif
        }
#if !WPF_XPLAT
        Marshal.ReleaseComObject(ranges);
        if (prop != null)
            Marshal.ReleaseComObject(prop);
#endif
    }


    protected void ConvertToTextPosition(UnsafeNativeMethods.ITfRange range,
        out ITextPointer start,
        out ITextPointer end)
    {
        UnsafeNativeMethods.ITfRangeACP rangeACP;

        rangeACP = range as UnsafeNativeMethods.ITfRangeACP;
        rangeACP.GetExtent(out int startIndex, out int length);

        if (length < 0)
        {
            // Cicero bug!  Length should never be less than zero.
            start = null;
            end = null;
        }
        else
        {
            start = TextStore.CreatePointerAtCharOffset(startIndex, LogicalDirection.Forward);
            end = TextStore.CreatePointerAtCharOffset(startIndex + length, LogicalDirection.Forward);
        }
    }

    protected static object GetValue(int ecReadOnly, UnsafeNativeMethods.ITfProperty property,
        UnsafeNativeMethods.ITfRange range)
    {
        if (property == null)
            return null;

        property.GetValue(ecReadOnly, range, out object obj);

        return obj;
    }

    private UnsafeNativeMethods.IEnumTfRanges GetPropertyUpdate(
        UnsafeNativeMethods.ITfEditRecord editRecord)
    {
        UnsafeNativeMethods.IEnumTfRanges ranges;

        unsafe
        {
            fixed (Guid* pguid = &_guid)
            {
                //
                // 
                // Temporarily, we use "ref IntPtr".
                //
                // How to express Guid**? The retail build (optimization?)
                // does not allow the following code.
                //
                // Guid guid = _guid;
                // Guid *pguid = (Guid*)guid;
                //
                // Under the debug build, &pguid can point to pguid points
                // valid GUID. But pguid is not assigned under the retail
                // build. It seems "guid = _guid" is not compiled.
                //
                var p = (IntPtr)pguid;
                editRecord.GetTextAndPropertyUpdates(0, ref p, 1, out ranges);
            }
        }

        return ranges;
    }
}