// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Text run properties
//
//  Spec:      Text Formatting API.doc
//
//


using System.Globalization;
using MS.Internal.FontCache;

namespace System.Windows.Media.TextFormatting;

public abstract class TextRunProperties
{
    public abstract Typeface Typeface { get; }


    public abstract double FontRenderingEmSize { get; }


    public abstract double FontHintingEmSize { get; }

    public abstract TextDecorationCollection TextDecorations { get; }

    public abstract Brush ForegroundBrush { get; }


    public abstract Brush BackgroundBrush { get; }


    public abstract CultureInfo CultureInfo { get; }


    public abstract TextEffectCollection TextEffects { get; }


    public virtual BaselineAlignment BaselineAlignment => BaselineAlignment.Baseline;


    public virtual TextRunTypographyProperties TypographyProperties => null;


    public virtual NumberSubstitution NumberSubstitution => null;

    public double PixelsPerDip { get; set; } = Util.PixelsPerDip;
}