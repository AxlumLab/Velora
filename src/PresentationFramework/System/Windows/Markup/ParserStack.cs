// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
* Purpose:  ParserStack...once was in XamlReaderHelper.cs
*
\***************************************************************************/


using System.Collections;
#if !PBTCOMPILER

#endif

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

internal class ParserStack : ArrayList
{
    internal ParserStack()
    {
    }

    private ParserStack(ICollection collection) : base(collection)
    {
    }


    internal object CurrentContext => Count > 0 ? this[Count - 1] : null;

    internal object ParentContext => Count > 1 ? this[Count - 2] : null;

    internal object GrandParentContext => Count > 2 ? this[Count - 3] : null;

#if !PBTCOMPILER
    internal object GreatGrandParentContext => Count > 3 ? this[Count - 4] : null;
#endif


    public void Push(object o)
    {
        Add(o);
    }

    public object Pop()
    {
        var o = this[Count - 1];
        RemoveAt(Count - 1);
        return o;
    }

#if !PBTCOMPILER
    public object Peek()
    {
        // Die if peeking on empty stack
        return this[Count - 1];
    }
#endif

    public override object Clone()
    {
        return new ParserStack(this);
    }
}