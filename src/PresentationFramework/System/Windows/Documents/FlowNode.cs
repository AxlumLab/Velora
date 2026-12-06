// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      FlowNode represents a structural node for a flow document. They
//      are inserted into a content flow backing store content flow their
//      relative orders signal the content flow order.
//

namespace System.Windows.Documents;

internal sealed class FlowNode : IComparable
{
    internal FlowNode(int scopeId, FlowNodeType type, object cookie)
    {
        //
        // If cookie is FixedElement, you have to set it later, otherwise,
        // please set it here.
        // In that case, cookie will be set as a FixedElement later.
        // It cann't be set here because of the circular reference.
        //

        //
        // We don't allow to create a glyph node with zero run length.
        // it will lots of problem in textOM due to some assumption there.
        //
        Debug.Assert(type != FlowNodeType.Run || (int)cookie != 0);

        ScopeId = scopeId;
        Type = type;
        Cookie = cookie;
    }


    // Get/Set position within flow order
    internal int Fp { get; private set; }

    // Get the scope to which this node belongs
    internal int ScopeId { get; }

    // Get the Flag associated with this node
    internal FlowNodeType Type { get; }


    // Get/Set the cookie associated with this position.
    // Higher level protocol decides what to put inside
    // the cookie
    internal object Cookie { get; private set; }

    internal FixedSOMElement[] FixedSOMElements { get; set; }


    public int CompareTo(object o)
    {
        ArgumentNullException.ThrowIfNull(o);

        if (o is not FlowNode fp)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, o.GetType(), typeof(FlowNode)),
                nameof(o));

        if (ReferenceEquals(this, fp)) return 0;

        var fd = Fp - fp.Fp;
        if (fd == 0) return 0;

        if (fd < 0) return -1;

        return 1;
    }


    // force object comparision
    public static bool IsNull(FlowNode flow)
    {
        return flow == null;
    }


    public override int GetHashCode()
    {
        return ScopeId.GetHashCode() ^ Fp.GetHashCode();
    }


    public override bool Equals(object o)
    {
        if (o == null || GetType() != o.GetType()) return false;

        var fn = (FlowNode)o;
        Debug.Assert(Fp != fn.Fp || (Fp == fn.Fp && ScopeId == fn.ScopeId));

        return Fp == fn.Fp;
    }

#if DEBUG
    public override string ToString()
    {
        var page = -1;

        switch (Type)
        {
            case FlowNodeType.Boundary:
            case FlowNodeType.Start:
            case FlowNodeType.End:
            case FlowNodeType.Object:
            {
                if (Cookie is FixedElement element) page = element.PageIndex;
                break;
            }
            case FlowNodeType.Virtual:
            case FlowNodeType.Noop:
            {
                page = (int)Cookie;
                break;
            }
            case FlowNodeType.Run:
            {
                if (FixedSOMElements != null && FixedSOMElements.Length > 0) page = FixedSOMElements[0].FixedNode.Page;
                break;
            }
        }


        return $"Pg{page}-nCp{Fp}-Id{ScopeId}-Tp{Enum.GetName(Type)}";
    }
#endif


    //
    // Note: Make these explicit method so that it won't be used mistakenly
    // Only FixedTextBuilder can modify Fp
    //

    internal void SetFp(int fp)
    {
        Fp = fp;
    }

    internal void IncreaseFp()
    {
        Fp++;
    }

    internal void DecreaseFp()
    {
        Fp--;
    }

    internal void AttachElement(FixedElement fixedElement)
    {
        Cookie = fixedElement;
    }
}