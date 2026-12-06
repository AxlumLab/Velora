// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Table column object implementation.
//

using System.Windows.Controls;
using System.Windows.Media;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;
// PTS restrictions

namespace System.Windows.Documents;

public class TableColumn : FrameworkContentElement, IIndexedChild<Table>
{
    public static readonly DependencyProperty WidthProperty =
        DependencyProperty.Register(
            "Width",
            typeof(GridLength),
            typeof(TableColumn),
            new FrameworkPropertyMetadata(
                new GridLength(0, GridUnitType.Auto),
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnWidthChanged),
            IsValidWidth);

    public static readonly DependencyProperty BackgroundProperty =
        Panel.BackgroundProperty.AddOwner(
            typeof(TableColumn),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender,
                OnBackgroundChanged));


    private int _parentIndex; //  column's index in parent's children collection


    public TableColumn()
    {
        _parentIndex = -1;
    }


    public GridLength Width
    {
        get => (GridLength)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }


    internal Table Table => Parent as Table;

    internal int Index
    {
        get => _parentIndex;
        set
        {
            Debug.Assert(value >= -1 && _parentIndex != value);
            _parentIndex = value;
        }
    }

    internal static GridLength DefaultWidth => new(0, GridUnitType.Auto);


    void IIndexedChild<Table>.OnEnterParentTree()
    {
        OnEnterParentTree();
    }

    void IIndexedChild<Table>.OnExitParentTree()
    {
        OnExitParentTree();
    }

    void IIndexedChild<Table>.OnAfterExitParentTree(Table parent)
    {
    }

    int IIndexedChild<Table>.Index
    {
        get => Index;
        set => Index = value;
    }

    internal void OnEnterParentTree()
    {
        Table.InvalidateColumns();
    }

    internal void OnExitParentTree()
    {
        Table.InvalidateColumns();
    }


    private static bool IsValidWidth(object value)
    {
        var gridLength = (GridLength)value;
        if ((gridLength.GridUnitType == GridUnitType.Pixel || gridLength.GridUnitType == GridUnitType.Star) &&
            gridLength.Value < 0.0)
            return false;

        double maxPixel = Math.Min(1000000, PTS.MaxPageSize);
        if (gridLength.GridUnitType == GridUnitType.Pixel && gridLength.Value > maxPixel) return false;
        return true;
    }


    private static void OnWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = ((TableColumn)d).Table;
        table?.InvalidateColumns();
    }

    private static void OnBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var table = ((TableColumn)d).Table;
        table?.InvalidateColumns();
    }
}