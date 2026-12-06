// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
//  Contents:  Text formatting API
//
//  Spec:      Text Formatting API.doc
//
//


using System.ComponentModel;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.TextFormatting;

namespace System.Windows.Media.TextFormatting;

public abstract class TextFormatter : IDisposable
{
    private static readonly object _staticLock = new();

    public static TextFormatter Create(TextFormattingMode textFormattingMode)
    {
        if ((int)textFormattingMode is < 0 or > 1)
            throw new InvalidEnumArgumentException("textFormattingMode", (int)textFormattingMode,
                typeof(TextFormattingMode));

        // create a new instance of TextFormatter which allows the use of multiple contexts.
        return new TextFormatterImp(textFormattingMode);
    }

    public static TextFormatter Create()
    {
        // create a new instance of TextFormatter which allows the use of multiple contexts.
        return new TextFormatterImp();
    }


#if OPTIMALBREAK_API
    static public TextFormatter CreateFromContext(TextFormatterContext soleContext)
#else
    internal static TextFormatter CreateFromContext(TextFormatterContext soleContext)
#endif
    {
        // create a new instance of TextFormatter for the specified context.
        // This creation prohibits the use of multiple contexts within the same TextFormatter via reentrance.
        return new TextFormatterImp(soleContext, TextFormattingMode.Ideal);
    }

#if OPTIMALBREAK_API
    static public TextFormatter CreateFromContext(TextFormatterContext soleContext, TextFormattingMode textFormattingMode)
#else
    internal static TextFormatter CreateFromContext(TextFormatterContext soleContext,
        TextFormattingMode textFormattingMode)
#endif
    {
        // create a new instance of TextFormatter for the specified context.
        // This creation prohibits the use of multiple contexts within the same TextFormatter via reentrance.
        return new TextFormatterImp(soleContext, textFormattingMode);
    }


    internal static TextFormatter FromCurrentDispatcher()
    {
        return FromCurrentDispatcher(TextFormattingMode.Ideal);
    }

    internal static TextFormatter FromCurrentDispatcher(TextFormattingMode textFormattingMode)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;

        if (dispatcher == null)
            throw new ArgumentException(SR.CurrentDispatcherNotFound);

        TextFormatter defaultTextFormatter;
        if (textFormattingMode == TextFormattingMode.Display)
            defaultTextFormatter = (TextFormatterImp)dispatcher.Reserved4;
        else
            defaultTextFormatter = (TextFormatterImp)dispatcher.Reserved1;

        if (defaultTextFormatter == null)
            lock (_staticLock)
            {
                if (defaultTextFormatter == null)
                {
                    // Default formatter has not been created for this dispatcher,
                    // create a new one and stick it to the dispatcher.
                    defaultTextFormatter = Create(textFormattingMode);

                    if (textFormattingMode == TextFormattingMode.Display)
                        dispatcher.Reserved4 = defaultTextFormatter;
                    else
                        dispatcher.Reserved1 = defaultTextFormatter;
                }
            }

        Invariant.Assert(defaultTextFormatter != null);
        return defaultTextFormatter;
    }

    public virtual void Dispose()
    {
    }


    public abstract TextLine FormatLine(
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak
    );


    public abstract TextLine FormatLine(
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak,
        TextRunCache textRunCache
    );


#if OPTIMALBREAK_API
    public abstract TextLine RecreateLine(
#else
    internal abstract TextLine RecreateLine(
#endif
        TextSource textSource,
        int firstCharIndex,
        int lineLength,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak,
        TextRunCache textRunCache
    );


#if OPTIMALBREAK_API
    public abstract TextParagraphCache CreateParagraphCache(
#else
    internal abstract TextParagraphCache CreateParagraphCache(
#endif
        TextSource textSource,
        int firstCharIndex,
        double paragraphWidth,
        TextParagraphProperties paragraphProperties,
        TextLineBreak previousLineBreak,
        TextRunCache textRunCache
    );


    public abstract MinMaxParagraphWidth FormatMinMaxParagraphWidth(
        TextSource textSource,
        int firstCharIndex,
        TextParagraphProperties paragraphProperties
    );


    public abstract MinMaxParagraphWidth FormatMinMaxParagraphWidth(
        TextSource textSource,
        int firstCharIndex,
        TextParagraphProperties paragraphProperties,
        TextRunCache textRunCache
    );
}