// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Drawing state of full text
//
//


using System.Windows;
using System.Windows.Media;

namespace MS.Internal.TextFormatting;

internal sealed class DrawingState : IDisposable
{
    private readonly double _baseGuidelineY; // the Y guideline of the text line.
    private bool _overrideBaseGuidelineY; // a flag indicating whether a new guideline overrides the line's Y guideline

    internal DrawingState(
        DrawingContext drawingContext,
        Point lineOrigin,
        MatrixTransform antiInversion,
        TextMetrics.FullTextLine currentLine
    )
    {
        DrawingContext = drawingContext;
        AntiInversion = antiInversion;
        CurrentLine = currentLine;

        if (antiInversion == null)
            LineOrigin = lineOrigin;
        else
            VectorToLineOrigin = lineOrigin;

        if (DrawingContext != null)
        {
            // LineServices draws GlyphRun and TextDecorations in multiple 
            // callbacks and GlyphRuns may have different baselines. Pushing guideline
            // for each DrawGlyphRun are too costly. We optimize for the common case where
            // GlyphRuns and TextDecorations in the TextLine share the same baseline. 
            _baseGuidelineY = lineOrigin.Y + currentLine.Baseline;

            DrawingContext.PushGuidelineY1(_baseGuidelineY);
        }
    }


    internal DrawingContext DrawingContext { get; }


    internal MatrixTransform AntiInversion { get; }


    internal Point LineOrigin { get; }


    internal Point VectorToLineOrigin { get; }


    internal TextMetrics.FullTextLine CurrentLine { get; }

    public void Dispose()
    {
        // clear the guideline at line's baseline
        DrawingContext?.Pop();
    }

    internal void SetGuidelineY(double runGuidelineY)
    {
        if (DrawingContext == null)
            return;

        Invariant.Assert(!_overrideBaseGuidelineY);

        if (runGuidelineY != _baseGuidelineY)
        {
            // Push a new guideline to override the line's guideline
            DrawingContext.PushGuidelineY1(runGuidelineY);

            _overrideBaseGuidelineY = true; // the new Guideline Y overrides the line's guideline until next unset.
        }
    }

    internal void UnsetGuidelineY()
    {
        if (_overrideBaseGuidelineY)
        {
            DrawingContext.Pop();
            _overrideBaseGuidelineY = false;
        }
    }
}