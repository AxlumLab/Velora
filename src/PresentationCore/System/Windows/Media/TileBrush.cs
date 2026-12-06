// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the implementation of TileBrush.
//              The TileBrush is an abstract class of Brushes which describes
//              a way to fill a region by tiling.  The contents of the tiles
//              are described by classes derived from TileBrush.
//
//

using System.Windows.Media.Composition;
using MS.Win32.PresentationCore;

namespace System.Windows.Media;

public abstract partial class TileBrush : Brush
{
    protected abstract void GetContentBounds(out Rect contentBounds);

    internal void GetTileBrushMapping(
        Rect shapeFillBounds,
        out Matrix tileBrushMapping
    )
    {
        var contentBounds = Rect.Empty;
        var viewboxUnits = ViewboxUnits;
        var brushIsEmpty = false;

        // Initialize out-param 
        tileBrushMapping = Matrix.Identity;

        // Obtain content bounds for RelativeToBoundingBox ViewboxUnits
        //
        // If ViewboxUnits is RelativeToBoundingBox, then the tile-brush
        // transform is also dependent on the bounds of the content.
        if (viewboxUnits == BrushMappingMode.RelativeToBoundingBox)
        {
            GetContentBounds(out contentBounds);

            // If contentBounds is Rect.Empty then this brush renders nothing.
            // Set the empty flag & early-out.
            if (contentBounds == Rect.Empty) brushIsEmpty = true;
        }

        //
        // Pass the properties to MilUtility_GetTileBrushMapping to calculate
        // the mapping, unless the brush is already determined to be empty
        //

        if (!brushIsEmpty)
        {
            //
            // Obtain properties that must be set into local variables
            // 

            var viewport = Viewport;
            var viewbox = Viewbox;

            Transform.GetTransformValue(
                Transform,
                out var transformValue
            );

            Transform.GetTransformValue(
                RelativeTransform,
                out var relativeTransformValue
            );

            unsafe
            {
                D3DMATRIX d3dTransform;
                D3DMATRIX d3dRelativeTransform;


                // Call MilUtility_GetTileBrushMapping, converting Matrix's to
                // D3DMATRIX's when needed.

                MILUtilities.ConvertToD3DMATRIX(&transformValue, &d3dTransform);
                MILUtilities.ConvertToD3DMATRIX(&relativeTransformValue, &d3dRelativeTransform);

                UnsafeNativeMethods.MilCoreApi.MilUtility_GetTileBrushMapping(
                    &d3dTransform,
                    &d3dRelativeTransform,
                    Stretch,
                    AlignmentX,
                    AlignmentY,
                    ViewportUnits,
                    viewboxUnits,
                    &shapeFillBounds,
                    &contentBounds,
                    ref viewport,
                    ref viewbox,
                    out var d3dContentToShape,
                    out var brushIsEmptyBOOL
                );

                // Convert the brushIsEmpty flag from BOOL to a bool.                      
                brushIsEmpty = brushIsEmptyBOOL != 0;

                // Set output matrix if the brush isn't empty.  Otherwise, the
                // output of MilUtility_GetTileBrushMapping must be ignored.
                if (!brushIsEmpty)
                {
                    Matrix contentToShape;
                    MILUtilities.ConvertFromD3DMATRIX(&d3dContentToShape, &contentToShape);

                    // Set the out-param to the computed tile brush mapping
                    tileBrushMapping = contentToShape;
                }
            }
        }
    }
}