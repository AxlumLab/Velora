// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace MS.Internal.Text;

internal class TextSpanModifier : TextModifier
{
    private readonly FlowDirection _flowDirection;
    private readonly bool _hasDirectionalEmbedding;
    private readonly Brush _modifierBrush;

    private readonly TextDecorationCollection _modifierDecorations;

    public TextSpanModifier(int length, TextDecorationCollection textDecorations, Brush foregroundBrush)
    {
        Length = length;
        _modifierDecorations = textDecorations;
        _modifierBrush = foregroundBrush;
    }

    public TextSpanModifier(int length, TextDecorationCollection textDecorations, Brush foregroundBrush,
        FlowDirection flowDirection)
        : this(length, textDecorations, foregroundBrush)
    {
        _hasDirectionalEmbedding = true;
        _flowDirection = flowDirection;
    }

    public sealed override int Length { get; }

    public sealed override TextRunProperties Properties => null;

    public override bool HasDirectionalEmbedding => _hasDirectionalEmbedding;

    public override FlowDirection FlowDirection => _flowDirection;

    public sealed override TextRunProperties ModifyProperties(TextRunProperties properties)
    {
        // Get the text decorations applied to the text modifier run. If there are
        // none, we don't change anything.
        if (properties == null || _modifierDecorations == null || _modifierDecorations.Count == 0)
            return properties;

        // Let brush be the foreground brush for the text modifier run. Any text
        // decorations defined at the text modifier scope that have a null Pen
        // should be drawn using this brush, which means we may need to copy some
        // TextDecoration objects and set the Pen property on the copies. We can
        // elide this if the same brush is used at both scopes. We shouldn't miss
        // too many optimization opportunities by using the (lower cost) reference
        // comparison here because in most cases where the brushes are equal it's
        // because it's an inherited property.
        var brush = _modifierBrush;
        if (ReferenceEquals(brush, properties.ForegroundBrush))
            // No need to set the pen property.
            brush = null;

        // We're going to create a merged set of text decorations.
        TextDecorationCollection mergedDecorations;

        // Get the text decorations of the affected run, if any.
        var runDecorations = properties.TextDecorations;
        if (runDecorations == null || runDecorations.Count == 0)
        {
            // Only the text modifier run defines text decorations so
            // we don't need to merge anything.
            if (brush == null)
                // Use the text decorations of the modifier run.
                mergedDecorations = _modifierDecorations;
            else
                // The foreground brushes differ so copy the text decorations to a
                // new collection and make sure each has a non-null pen.
                mergedDecorations = CopyTextDecorations(_modifierDecorations, brush);
        }
        else
        {
            // Add the modifier decorations first because we want text decorations
            // defined at the inner scope (e.g., by the run) to be drawn on top.
            mergedDecorations = CopyTextDecorations(_modifierDecorations, brush);

            // Add the text decorations defined at the inner scope; we never need
            // to set the pen for these because they should be drawn using the
            // foreground brush.
            foreach (var td in runDecorations) mergedDecorations.Add(td);
        }

        return new MergedTextRunProperties(properties, mergedDecorations);
    }

    private TextDecorationCollection CopyTextDecorations(TextDecorationCollection textDecorations, Brush brush)
    {
        TextDecorationCollection result = new();
        Pen pen = null;

        foreach (var td in textDecorations)
            if (td.Pen == null && brush != null)
            {
                pen ??= new Pen(brush, 1);

                var copy = td.Clone();
                copy.Pen = pen;
                result.Add(copy);
            }
            else
            {
                result.Add(td);
            }

        return result;
    }

    private class MergedTextRunProperties : TextRunProperties
    {
        private readonly TextRunProperties _runProperties;
        private readonly TextDecorationCollection _textDecorations;

        internal MergedTextRunProperties(
            TextRunProperties runProperties,
            TextDecorationCollection textDecorations)
        {
            _runProperties = runProperties;
            _textDecorations = textDecorations;
            PixelsPerDip = _runProperties.PixelsPerDip;
        }

        public override Typeface Typeface => _runProperties.Typeface;

        public override double FontRenderingEmSize => _runProperties.FontRenderingEmSize;

        public override double FontHintingEmSize => _runProperties.FontHintingEmSize;

        public override TextDecorationCollection TextDecorations => _textDecorations;

        public override Brush ForegroundBrush => _runProperties.ForegroundBrush;

        public override Brush BackgroundBrush => _runProperties.BackgroundBrush;

        public override CultureInfo CultureInfo => _runProperties.CultureInfo;

        public override TextEffectCollection TextEffects => _runProperties.TextEffects;

        public override BaselineAlignment BaselineAlignment => _runProperties.BaselineAlignment;

        public override TextRunTypographyProperties TypographyProperties => _runProperties.TypographyProperties;

        public override NumberSubstitution NumberSubstitution => _runProperties.NumberSubstitution;
    }
}