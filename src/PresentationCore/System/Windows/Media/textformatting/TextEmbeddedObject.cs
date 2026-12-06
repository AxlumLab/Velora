// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Definition of text embedded object
//
//  Spec:      http://avalon/text/DesignDocsAndSpecs/Text%20Formatting%20API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public abstract class TextEmbeddedObject : TextRun
{
    public abstract LineBreakCondition BreakBefore { get; }


    public abstract LineBreakCondition BreakAfter { get; }


    public abstract bool HasFixedSize { get; }


    public abstract TextEmbeddedObjectMetrics Format(
        double remainingParagraphWidth
    );


    public abstract Rect ComputeBoundingBox(
        bool rightToLeft,
        bool sideways
    );


    public abstract void Draw(
        DrawingContext drawingContext,
        Point origin,
        bool rightToLeft,
        bool sideways
    );
}

public class TextEmbeddedObjectMetrics
{
    public TextEmbeddedObjectMetrics(
        double width,
        double height,
        double baseline
    )
    {
        Width = width;
        Height = height;
        Baseline = baseline;
    }


    public double Width { get; }


    public double Height { get; }


    public double Baseline { get; }
}