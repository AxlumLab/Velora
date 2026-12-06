// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: Visual representing a section. 
//


using System.Windows;
using System.Windows.Media;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal class SectionVisual : DrawingVisual
{
    private Point[] _rulePositions;

    private double _ruleWidth;

    internal void DrawColumnRules(ref PTS.FSTRACKDESCRIPTION[] arrayColumnDesc, double columnVStart,
        double columnHeight, ColumnPropertiesGroup columnProperties)
    {
        // Compute column rules data first.
        Point[] rulePositions = null;
        var ruleWidth = columnProperties.ColumnRuleWidth;
        if (arrayColumnDesc.Length > 1)
            if (ruleWidth > 0)
            {
                var gapWidth = (arrayColumnDesc[1].fsrc.u - (arrayColumnDesc[0].fsrc.u + arrayColumnDesc[0].fsrc.du)) /
                               2;
                rulePositions = new Point[(arrayColumnDesc.Length - 1) * 2];
                for (var index = 1; index < arrayColumnDesc.Length; index++)
                {
                    var u = TextDpi.FromTextDpi(arrayColumnDesc[index].fsrc.u - gapWidth);
                    var v = columnVStart;
                    var dv = columnHeight;
                    rulePositions[(index - 1) * 2].X = u;
                    rulePositions[(index - 1) * 2].Y = v;
                    rulePositions[(index - 1) * 2 + 1].X = u;
                    rulePositions[(index - 1) * 2 + 1].Y = v + dv;
                }
            }

        // Check if update of the visual render data is needed.
        var needsUpdate = _ruleWidth != ruleWidth;
        if (!needsUpdate && _rulePositions != rulePositions)
        {
            var prevSize = _rulePositions == null ? 0 : _rulePositions.Length;
            var newSize = rulePositions == null ? 0 : rulePositions.Length;
            if (prevSize == newSize)
            {
                for (var index = 0; index < rulePositions.Length; index++)
                    if (!DoubleUtil.AreClose(rulePositions[index].X, _rulePositions[index].X) ||
                        !DoubleUtil.AreClose(rulePositions[index].Y, _rulePositions[index].Y))
                    {
                        needsUpdate = true;
                        break;
                    }
            }
            else
            {
                needsUpdate = true;
            }
        }

        // Draw column rules if necessary
        if (needsUpdate)
        {
            _ruleWidth = ruleWidth;
            _rulePositions = rulePositions;

            // Open DrawingContext and draw background.
            // If background is not set, Open will clear the render data, but it
            // will preserve visual children.
            using var dc = RenderOpen();
            if (rulePositions != null)
            {
                // We do not want to cause the user's Brush to become frozen when we
                // freeze pen below, therefore we make our own copy of the Brush if
                // it is not already frozen.
                var columnRuleBrush =
                    (Brush)FreezableOperations.GetAsFrozenIfPossible(columnProperties.ColumnRuleBrush);

                Pen pen = new(columnRuleBrush, ruleWidth);

                // Freeze the pen if possible.  Doing this avoids the overhead of
                // maintaining changed handlers.
                if (pen.CanFreeze) pen.Freeze();

                for (var index = 0; index < rulePositions.Length; index += 2)
                    dc.DrawLine(pen, rulePositions[index], rulePositions[index + 1]);
            }
        }
    }
}