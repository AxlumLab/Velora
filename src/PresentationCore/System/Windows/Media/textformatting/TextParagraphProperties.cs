// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Text paragraph properties
//
//  Spec:      Text Formatting API.doc
//
//

namespace System.Windows.Media.TextFormatting;

public abstract class TextParagraphProperties
{
    public abstract FlowDirection FlowDirection { get; }


    public abstract TextAlignment TextAlignment { get; }


    public abstract double LineHeight { get; }


    public abstract bool FirstLineInParagraph { get; }


    public virtual bool AlwaysCollapsible => false;


    public abstract TextRunProperties DefaultTextRunProperties { get; }


    public virtual TextDecorationCollection TextDecorations => null;


    public abstract TextWrapping TextWrapping { get; }


    public abstract TextMarkerProperties TextMarkerProperties { get; }


    public abstract double Indent { get; }


    public virtual double ParagraphIndent => 0;


    public virtual double DefaultIncrementalTab => 4 * DefaultTextRunProperties.FontRenderingEmSize;


    public virtual IList<TextTabProperties> Tabs => null;


#if HYPHENATION_API
    public virtual TextLexicalService Hyphenator
    {
        get { return null; }
    }
#else
    internal virtual TextLexicalService Hyphenator { get; set; }
#endif
}