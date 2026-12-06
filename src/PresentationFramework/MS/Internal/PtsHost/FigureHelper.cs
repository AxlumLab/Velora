// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal static class FigureHelper
{
    internal static bool IsVerticalPageAnchor(FigureVerticalAnchor verticalAnchor)
    {
        return verticalAnchor is FigureVerticalAnchor.PageTop or
            FigureVerticalAnchor.PageBottom or
            FigureVerticalAnchor.PageCenter;
    }

    internal static bool IsVerticalContentAnchor(FigureVerticalAnchor verticalAnchor)
    {
        return verticalAnchor is FigureVerticalAnchor.ContentTop or
            FigureVerticalAnchor.ContentBottom or
            FigureVerticalAnchor.ContentCenter;
    }


    internal static bool IsHorizontalPageAnchor(FigureHorizontalAnchor horizontalAnchor)
    {
        return horizontalAnchor is FigureHorizontalAnchor.PageLeft or
            FigureHorizontalAnchor.PageRight or
            FigureHorizontalAnchor.PageCenter;
    }

    internal static bool IsHorizontalContentAnchor(FigureHorizontalAnchor horizontalAnchor)
    {
        return horizontalAnchor is FigureHorizontalAnchor.ContentLeft or
            FigureHorizontalAnchor.ContentRight or
            FigureHorizontalAnchor.ContentCenter;
    }

    internal static bool IsHorizontalColumnAnchor(FigureHorizontalAnchor horizontalAnchor)
    {
        return horizontalAnchor is FigureHorizontalAnchor.ColumnLeft or
            FigureHorizontalAnchor.ColumnRight or
            FigureHorizontalAnchor.ColumnCenter;
    }

    internal static double CalculateFigureWidth(StructuralCache structuralCache, Figure figure,
        FigureLength figureLength, out bool isWidthAuto)
    {
        double value;

        isWidthAuto = figureLength.IsAuto ? true : false;

        // Check figure's horizontal anchor. If anchored to page, use page width to format

        var horizontalAnchor = figure.HorizontalAnchor;

        if (figureLength.IsPage || (figureLength.IsAuto && IsHorizontalPageAnchor(horizontalAnchor)))
        {
            value = structuralCache.CurrentFormatContext.PageWidth * figureLength.Value;
        }
        else if (figureLength.IsAbsolute)
        {
            value = CalculateFigureCommon(figureLength);
        }
        else // figureLength.IsColumn || figureLength.IsContent || figureLength.IsAuto 
        {
            GetColumnMetrics(structuralCache, out var cColumns, out var columnWidth, out var gap, out var rule);

            if (figureLength.IsContent || (figureLength.IsAuto && IsHorizontalContentAnchor(horizontalAnchor)))
            {
                // Use content width for figure
                value = (columnWidth * cColumns + gap * (cColumns - 1)) * figureLength.Value;
            }
            else // figureLength.IsColumn || figureLength.IsAuto
            {
                // We do this to prevent a 2.0 columns from spanning 2.0 + gap, so we just check for edge
                var lengthValue = figureLength.Value;

                var columnGapsSpanned = (int)lengthValue;
                if (columnGapsSpanned == lengthValue && columnGapsSpanned > 0) columnGapsSpanned -= 1;

                value = columnWidth * lengthValue + gap * columnGapsSpanned;
            }
        }

        Invariant.Assert(!double.IsNaN(value));

        return value;
    }

    internal static double CalculateFigureHeight(StructuralCache structuralCache, Figure figure,
        FigureLength figureLength, out bool isHeightAuto)
    {
        double value;

        if (figureLength.IsPage)
        {
            value = structuralCache.CurrentFormatContext.PageHeight * figureLength.Value;
        }
        else if (figureLength.IsContent) // Column to be treated same as content
        {
            var pageMargin = structuralCache.CurrentFormatContext.PageMargin;

            value = (structuralCache.CurrentFormatContext.PageHeight - pageMargin.Top - pageMargin.Bottom) *
                    figureLength.Value;
        }
        else if (figureLength.IsColumn)
        {
            // Height is calculated based on column width, since column height is the same as content. Per spec.
            // Retrieve all column metrics for current page
            GetColumnMetrics(structuralCache, out var cColumns, out var columnWidth, out var gap, out var rule);

            // We do this to prevent a 2.0 columns from spanning 2.0 + gap, so we just check for edge
            var lengthValue = figureLength.Value;
            if (lengthValue > cColumns) lengthValue = cColumns;
            var columnGapsSpanned = (int)lengthValue;
            if (columnGapsSpanned == lengthValue && columnGapsSpanned > 0) columnGapsSpanned -= 1;

            value = columnWidth * lengthValue + gap * columnGapsSpanned;
        }
        else
        {
            value = CalculateFigureCommon(figureLength);
        }

        if (!double.IsNaN(value))
        {
            var verticalAnchor = figure.VerticalAnchor;

            // Value is in pixels. Now we limit value to max out depending on anchoring.
            if (IsVerticalPageAnchor(verticalAnchor))
            {
                value = Math.Max(1, Math.Min(value, structuralCache.CurrentFormatContext.PageHeight));
            }
            else // Column and paragraph anchoring still max out at content height
            {
                var pageMargin = structuralCache.CurrentFormatContext.PageMargin;
                value = Math.Max(1,
                    Math.Min(value,
                        structuralCache.CurrentFormatContext.PageHeight - pageMargin.Top - pageMargin.Bottom));
            }

            TextDpi.EnsureValidPageWidth(ref value);

            isHeightAuto = false;
        }
        else
        {
            value = structuralCache.CurrentFormatContext.PageHeight;
            isHeightAuto = true;
        }

        return value;
    }


    internal static double CalculateFigureCommon(FigureLength figureLength)
    {
        double value;

        if (figureLength.IsAuto)
        {
            value = double.NaN;
        }
        else if (figureLength.IsAbsolute)
        {
            value = figureLength.Value;
        }
        else
        {
            Invariant.Assert(false, "Unknown figure length type specified.");
            value = 0.0;
        }

        return value;
    }


    internal static void GetColumnMetrics(StructuralCache structuralCache, out int cColumns, out double width,
        out double gap, out double rule)
    {
        ColumnPropertiesGroup columnProperties = new(structuralCache.PropertyOwner);
        var pageFontFamily = (FontFamily)structuralCache.PropertyOwner.GetValue(Block.FontFamilyProperty);
        var lineHeight = DynamicPropertyReader.GetLineHeightValue(structuralCache.PropertyOwner);
        var pageFontSize = (double)structuralCache.PropertyOwner.GetValue(Block.FontSizeProperty);
        var pageSize = structuralCache.CurrentFormatContext.PageSize;
        var pageMargin = structuralCache.CurrentFormatContext.PageMargin;
        var pageWidth = pageSize.Width - (pageMargin.Left + pageMargin.Right);

        cColumns = PtsHelper.CalculateColumnCount(columnProperties, lineHeight, pageWidth, pageFontSize, pageFontFamily,
            true);

        rule = columnProperties.ColumnRuleWidth;
        PtsHelper.GetColumnMetrics(columnProperties, pageWidth,
            pageFontSize, pageFontFamily, true, cColumns,
            ref lineHeight, out width, out var freeSpace, out gap);

        if (columnProperties.IsColumnWidthFlexible &&
            columnProperties.ColumnSpaceDistribution == ColumnSpaceDistribution.Between) width += freeSpace / cColumns;

        width = Math.Min(width, pageWidth);
    }
}