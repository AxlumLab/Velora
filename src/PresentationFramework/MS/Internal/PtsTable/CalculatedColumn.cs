// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Implementation of calculated column class.
//              Calculated columns are created as a result of table
//              width calculations. Calculated columns are used internally
//              to hold information about table's horizontal geometry
//


using System.Windows;
using MS.Internal.PtsHost.UnsafeNativeMethods;

namespace MS.Internal.PtsTable;

internal struct CalculatedColumn
{
    internal void ValidateAuto(double durMinWidth, double durMaxWidth)
    {
        Debug.Assert(0 <= durMinWidth && durMinWidth <= durMaxWidth);
        DurMinWidth = durMinWidth;
        DurMaxWidth = durMaxWidth;
        SetFlags(true, Flags.ValidAutofit);
    }


    internal int PtsWidthChanged => PTS.FromBoolean(!CheckFlags(Flags.ValidWidth));

    internal double DurMinWidth { get; private set; }

    internal double DurMaxWidth { get; private set; }

    internal GridLength UserWidth
    {
        get => _userWidth;
        set
        {
            if (_userWidth != value) SetFlags(false, Flags.ValidAutofit);

            _userWidth = value;
        }
    }

    internal double DurWidth
    {
        get => _durWidth;
        set
        {
            if (!DoubleUtil.AreClose(_durWidth, value)) SetFlags(false, Flags.ValidWidth);

            _durWidth = value;
        }
    }

    internal double UrOffset { get; set; }


    private void SetFlags(bool value, Flags flags)
    {
        _flags = value ? _flags | flags : _flags & ~flags;
    }

    private bool CheckFlags(Flags flags)
    {
        return (_flags & flags) == flags;
    }


    private GridLength _userWidth; //  user specified width for the column
    private double _durWidth; //  calculated widht for the column
    private Flags _flags; //  state


    [Flags]
    private enum Flags
    {
        ValidWidth = 0x1, //  resulting width unchanged
        ValidAutofit = 0x2 //  auto width unchanged
    }
}