// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description:
//      PenCursorManager is helper class which creates Cursor object for InkCanvas' Pen and Eraser
//


//#define CURSOR_DEBUG

using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MS.Internal.AppModel;

namespace MS.Internal.Ink;

internal static class PenCursorManager
{
    private static Cursor s_StrokeEraserCursor;


    internal static Cursor GetPenCursor(DrawingAttributes drawingAttributes, bool isHollow, bool isRightToLeft,
        double dpiScaleX, double dpiScaleY)
    {
        // Create pen Drawing.
        var penDrawing = CreatePenDrawing(drawingAttributes, isHollow, isRightToLeft, dpiScaleX, dpiScaleY);

        // Create Cursor from Drawing
        return CreateCursorFromDrawing(penDrawing, new Point(0, 0));
    }

    internal static Cursor GetPointEraserCursor(StylusShape stylusShape, Matrix tranform, double dpiScaleX,
        double dpiScaleY)
    {
        Debug.Assert(DoubleUtil.IsZero(tranform.OffsetX) && DoubleUtil.IsZero(tranform.OffsetY),
            "The EraserShape cannot be translated.");
        Debug.Assert(tranform.HasInverse, "The transform has to be invertable.");

        // Create a DA with IsHollow being set. A point eraser will be rendered to a hollow stroke.
        DrawingAttributes da = new();
        if (stylusShape.GetType() == typeof(RectangleStylusShape))
            da.StylusTip = StylusTip.Rectangle;
        else
            da.StylusTip = StylusTip.Ellipse;

        da.Height = stylusShape.Height;
        da.Width = stylusShape.Width;
        da.Color = Colors.Black;

        if (!tranform.IsIdentity)
            // Apply the LayoutTransform and/or RenderTransform
            da.StylusTipTransform *= tranform;

        if (!DoubleUtil.IsZero(stylusShape.Rotation))
        {
            // Apply the tip rotation
            var rotationMatrix = Matrix.Identity;
            rotationMatrix.Rotate(stylusShape.Rotation);
            da.StylusTipTransform *= rotationMatrix;
        }

        // Forward to GetPenCursor.
        return GetPenCursor(da, true, false /*isRightToLeft*/, dpiScaleX, dpiScaleY);
    }

    internal static Cursor GetStrokeEraserCursor()
    {
        if (s_StrokeEraserCursor == null)
        {
            // Get Drawing
            var drawing = CreateStrokeEraserDrawing();
            s_StrokeEraserCursor = CreateCursorFromDrawing(drawing, new Point(5, 5));
        }

        // Return cursor.
        return s_StrokeEraserCursor;
    }

    internal static Cursor GetSelectionCursor(InkCanvasSelectionHitResult hitResult, bool isRightToLeft)
    {
        Cursor cursor;

        switch (hitResult)
        {
            case InkCanvasSelectionHitResult.TopLeft:
            case InkCanvasSelectionHitResult.BottomRight:
            {
                if (isRightToLeft)
                    cursor = Cursors.SizeNESW;
                else
                    cursor = Cursors.SizeNWSE;
                break;
            }

            case InkCanvasSelectionHitResult.Bottom:
            case InkCanvasSelectionHitResult.Top:
            {
                cursor = Cursors.SizeNS;
                break;
            }

            case InkCanvasSelectionHitResult.BottomLeft:
            case InkCanvasSelectionHitResult.TopRight:
            {
                if (isRightToLeft)
                    cursor = Cursors.SizeNWSE;
                else
                    cursor = Cursors.SizeNESW;
                break;
            }

            case InkCanvasSelectionHitResult.Left:
            case InkCanvasSelectionHitResult.Right:
            {
                cursor = Cursors.SizeWE;
                break;
            }
            case InkCanvasSelectionHitResult.Selection:
            {
                cursor = Cursors.SizeAll;
                break;
            }
            default:
            {
                // By default, use the Cross cursor.
                cursor = Cursors.Cross;
                break;
            }
        }

        return cursor;
    }


    private static Cursor CreateCursorFromDrawing(Drawing drawing, Point hotspot)
    {
        // A default cursor.
        var cursor = Cursors.Arrow;

        var drawingBounds = drawing.Bounds;

        var originalWidth = drawingBounds.Width;
        var originalHeight = drawingBounds.Height;

        // Cursors like to be multiples of 8 in dimension.
        var width = IconHelper.AlignToBytes(drawingBounds.Width, 1);
        var height = IconHelper.AlignToBytes(drawingBounds.Height, 1);

        // Now inflate the drawing bounds to the new dimension.
        drawingBounds.Inflate((width - originalWidth) / 2, (height - originalHeight) / 2);

        // Translate the hotspot accordingly.
        var xHotspot = (int)Math.Round(hotspot.X - drawingBounds.Left);
        var yHotspot = (int)Math.Round(hotspot.Y - drawingBounds.Top);

        // Create a DrawingVisual which represents the cursor drawing.
        var cursorDrawingVisual = CreateCursorDrawingVisual(drawing, width, height);

        // Render the cursor visual to a bitmap
        var rtb = RenderVisualToBitmap(cursorDrawingVisual, width, height);

        // Get pixel data in Bgra32 fromat from the bitmap
        var pixels = GetPixels(rtb, width, height);

        var finalCursor = IconHelper.CreateIconCursor(pixels, width, height, xHotspot, yHotspot, false);

        if (finalCursor.IsInvalid)
            // Return the default cursor if above is failed.
            return Cursors.Arrow;

        cursor = CursorInteropHelper.CriticalCreate(finalCursor);
        return cursor;
    }

    private static DrawingVisual CreateCursorDrawingVisual(Drawing drawing, int width, int height)
    {
        // Create a drawing brush with the drawing as its content.
        DrawingBrush db = new(drawing)
        {
            Stretch = Stretch.None,
            AlignmentX = AlignmentX.Center,
            AlignmentY = AlignmentY.Center
        };

        // Create a drawing visual with our drawing brush.
        DrawingVisual drawingVisual = new();
        DrawingContext dc = null;
        try
        {
            dc = drawingVisual.RenderOpen();
            dc.DrawRectangle(db, null, new Rect(0, 0, width, height));
        }
        finally
        {
            dc?.Close();
        }

        return drawingVisual;
    }

    private static RenderTargetBitmap RenderVisualToBitmap(Visual visual, int width, int height)
    {
        // Use RenderTargetBitmap and BitmapVisualManager to render drawing visual into
        // a bitmap
        RenderTargetBitmap rtb =
            new(width, height,
                96, 96,
                PixelFormats.Pbgra32);
        rtb.Render(visual);
        return rtb;
    }

    private static byte[] GetPixels(RenderTargetBitmap rtb, int width, int height)
    {
        var strideColorBitmap = width * 4 /* 32 BitsPerPixel */;

        // Convert the bitmap from Pbgra32 to Bgra32
        FormatConvertedBitmap converter = new();
        converter.BeginInit();
        converter.Source = rtb;
        converter.DestinationFormat = PixelFormats.Bgra32;
        converter.EndInit();

        var pixels = new byte[strideColorBitmap * height];

        // Call the internal method which skips the MediaPermission Demand
        converter.CriticalCopyPixels(Int32Rect.Empty, pixels, strideColorBitmap, 0);

        return pixels;
    }


    private static Drawing CreatePenDrawing(DrawingAttributes drawingAttributes, bool isHollow, bool isRightToLeft,
        double dpiScaleX, double dpiScaleY)
    {
        // Create a single point stroke.
        StylusPointCollection stylusPoints = new();
        stylusPoints.Add(new StylusPoint(0f, 0f));

        DrawingAttributes da = new()
        {
            Color = drawingAttributes.Color,
            Width = drawingAttributes.Width,
            Height = drawingAttributes.Height,
            StylusTipTransform = drawingAttributes.StylusTipTransform,
            IsHighlighter = drawingAttributes.IsHighlighter,
            StylusTip = drawingAttributes.StylusTip
        };

        Stroke singleStroke = new(stylusPoints, da);
        // 
        // We should draw our cursor in the device unit since it's device dependent object.
        singleStroke.DrawingAttributes.Width = ConvertToPixel(singleStroke.DrawingAttributes.Width, dpiScaleX);
        singleStroke.DrawingAttributes.Height = ConvertToPixel(singleStroke.DrawingAttributes.Height, dpiScaleY);

        var maxLength = Math.Min(SystemParameters.PrimaryScreenWidth / 2, SystemParameters.PrimaryScreenHeight / 2);

        //
        // NOTE: there are two ways to set the width / height of a stroke
        // 1) using .Width and .Height
        // 2) using StylusTipTransform and specifying a scale
        // these two can multiply and we need to prevent the size from ever going
        // over maxLength or under 1.0.  The simplest way to check if we're too big
        // is by checking the bounds of the stroke, which takes both into account
        //
        var strokeBounds = singleStroke.GetBounds();
        var outOfBounds = false;

        // Make sure that the cursor won't exceed the minimum or the maximum boundary.
        if (DoubleUtil.LessThan(strokeBounds.Width, 1.0))
        {
            singleStroke.DrawingAttributes.Width = 1.0;
            outOfBounds = true;
        }
        else if (DoubleUtil.GreaterThan(strokeBounds.Width, maxLength))
        {
            singleStroke.DrawingAttributes.Width = maxLength;
            outOfBounds = true;
        }

        if (DoubleUtil.LessThan(strokeBounds.Height, 1.0))
        {
            singleStroke.DrawingAttributes.Height = 1.0;
            outOfBounds = true;
        }
        else if (DoubleUtil.GreaterThan(strokeBounds.Height, maxLength))
        {
            singleStroke.DrawingAttributes.Height = maxLength;
            outOfBounds = true;
        }

        //drop the StylusTipTransform if we're out of bounds.  we might
        //consider trying to preserve any transform but this is such a rare
        //case (scaling over or under with a STT) that we don't care.
        if (outOfBounds) singleStroke.DrawingAttributes.StylusTipTransform = Matrix.Identity;

        if (isRightToLeft)
        {
            //reverse left to right to right to left
            var xf = singleStroke.DrawingAttributes.StylusTipTransform;
            xf.Scale(-1, 1);

            //only set the xf if it has an inverse or the STT will throw
            if (xf.HasInverse) singleStroke.DrawingAttributes.StylusTipTransform = xf;
        }

        DrawingGroup penDrawing = new();
        DrawingContext dc = null;

        try
        {
            dc = penDrawing.Open();

            // Call the internal drawing method on Stroke to draw as hollow if isHollow == true
            if (isHollow)
                singleStroke.DrawInternal(dc, singleStroke.DrawingAttributes, isHollow);
            else
                // Invoke the public Draw method which will handle the Highlighter correctly.
                singleStroke.Draw(dc, singleStroke.DrawingAttributes);
        }
        finally
        {
            dc?.Close();
        }

        return penDrawing;
    }

    private static Drawing CreateStrokeEraserDrawing()
    {
        DrawingGroup drawingGroup = new();
        DrawingContext dc = null;

        try
        {
            dc = drawingGroup.Open();
            LinearGradientBrush brush1 = new(
                Color.FromRgb(240, 242, 255), // Start Color
                Color.FromRgb(180, 207, 248), // End Color
                45f // Angle
            );
            brush1.Freeze();

            SolidColorBrush brush2 = new(Color.FromRgb(180, 207, 248));
            brush2.Freeze();

            Pen pen1 = new(Brushes.Gray, 0.7);
            pen1.Freeze();

            PathGeometry pathGeometry = new();

            PathFigure path = new()
            {
                StartPoint = new Point(5, 5)
            };

            LineSegment segment = new(new Point(16, 5), true);
            segment.Freeze();
            path.Segments.Add(segment);

            segment = new LineSegment(new Point(26, 15), true);
            segment.Freeze();
            path.Segments.Add(segment);

            segment = new LineSegment(new Point(15, 15), true);
            segment.Freeze();
            path.Segments.Add(segment);

            segment = new LineSegment(new Point(5, 5), true);
            segment.Freeze();
            path.Segments.Add(segment);

            path.IsClosed = true;
            path.Freeze();

            pathGeometry.Figures.Add(path);

            path = new PathFigure
            {
                StartPoint = new Point(5, 5)
            };

            segment = new LineSegment(new Point(5, 10), true);
            segment.Freeze();
            path.Segments.Add(segment);

            segment = new LineSegment(new Point(15, 19), true);
            segment.Freeze();
            path.Segments.Add(segment);

            segment = new LineSegment(new Point(15, 15), true);
            segment.Freeze();
            path.Segments.Add(segment);

            segment = new LineSegment(new Point(5, 5), true);
            segment.Freeze();
            path.Segments.Add(segment);
            path.IsClosed = true;
            path.Freeze();

            pathGeometry.Figures.Add(path);
            pathGeometry.Freeze();

            PathGeometry pathGeometry1 = new();
            path = new PathFigure
            {
                StartPoint = new Point(15, 15)
            };

            segment = new LineSegment(new Point(15, 19), true);
            segment.Freeze();
            path.Segments.Add(segment);

            segment = new LineSegment(new Point(26, 19), true);
            segment.Freeze();
            path.Segments.Add(segment);

            segment = new LineSegment(new Point(26, 15), true);
            segment.Freeze();
            path.Segments.Add(segment);
            segment.Freeze();
            segment = new LineSegment(new Point(15, 15), true);

            path.Segments.Add(segment);
            path.IsClosed = true;
            path.Freeze();

            pathGeometry1.Figures.Add(path);
            pathGeometry1.Freeze();

            dc.DrawGeometry(brush1, pen1, pathGeometry);
            dc.DrawGeometry(brush2, pen1, pathGeometry1);
            dc.DrawLine(pen1, new Point(5, 5), new Point(5, 0));
            dc.DrawLine(pen1, new Point(5, 5), new Point(0, 5));
            dc.DrawLine(pen1, new Point(5, 5), new Point(2, 2));
            dc.DrawLine(pen1, new Point(5, 5), new Point(8, 2));
            dc.DrawLine(pen1, new Point(5, 5), new Point(2, 8));
        }
        finally
        {
            dc?.Close();
        }

        return drawingGroup;
    }

    private static double ConvertToPixel(double value, double dpiScale)
    {
        if (dpiScale != 0) return value * dpiScale;

        return value;
    }
}