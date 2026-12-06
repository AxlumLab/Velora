// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
* Purpose: Callback at parse time for node processing
*
\***************************************************************************/

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

internal enum ParserAction
{
    Normal,

    Skip
}

internal abstract class ParserHooks
{
    internal virtual ParserAction LoadNode(XamlNode tokenNode)
    {
        return ParserAction.Normal;
    }
}