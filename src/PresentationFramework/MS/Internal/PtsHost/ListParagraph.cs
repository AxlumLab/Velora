// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows;
using System.Windows.Documents;

namespace MS.Internal.PtsHost;

internal sealed class ListParagraph : ContainerParagraph
{
    internal ListParagraph(DependencyObject element, StructuralCache structuralCache)
        : base(element, structuralCache)
    {
    }

    internal override void CreateParaclient(
        out IntPtr paraClientHandle)
    {
        // ListParaClient is an UnmamangedHandle, that adds itself
        // to HandleMapper that holds a reference to it. PTS manages lifetime of this object, and 
        // calls DestroyParaclient to get rid of it. DestroyParaclient will call Dispose() on the object
        // and remove it from HandleMapper.
        ListParaClient paraClient = new(this);
        paraClientHandle = paraClient.Handle;
    }

    protected override BaseParagraph GetParagraph(ITextPointer textPointer, bool fEmptyOk)
    {
        Invariant.Assert(textPointer is TextPointer);

        BaseParagraph paragraph = null;

        while (paragraph == null)
        {
            var runType = textPointer.GetPointerContext(LogicalDirection.Forward);
            if (runType == TextPointerContext.ElementStart)
            {
                var element = ((TextPointer)textPointer).GetAdjacentElementFromOuterPosition(LogicalDirection.Forward);
                if (element is ListItem)
                {
                    //      Need to handle visibility collapsed.
                    //Visibility visibility = Retriever.Visibility(treePtr.CPPtr.Element);
                    //if (visibility != Visibility.Collapsed)
                    //{
                    //    para = new 
                    //}
                    //else skip the element
                    paragraph = new ListItemParagraph(element, StructuralCache);
                    break;
                }

                if (element is List)
                {
                    //      Need to handle visibility collapsed.
                    //Visibility visibility = Retriever.Visibility(treePtr.CPPtr.Element);
                    //if (visibility != Visibility.Collapsed)
                    //{
                    //    para = new 
                    //}
                    //else skip the element
                    paragraph = new ListParagraph(element, StructuralCache);
                    break;
                }

                // Skip all elements, which are not valid list item children
                if (((TextPointer)textPointer).IsFrozen)
                    // Need to clone TextPointer before moving it.
                    textPointer = textPointer.CreatePointer();
                textPointer.MoveToPosition(element.ElementEnd);
            }
            else if (runType == TextPointerContext.ElementEnd)
            {
                // End of list, if the same as Owner of associated element
                // Skip content otherwise
                if (Element == ((TextPointer)textPointer).Parent) break;
                if (((TextPointer)textPointer).IsFrozen)
                    // Need to clone TextPointer before moving it.
                    textPointer = textPointer.CreatePointer();
                textPointer.MoveToNextContextPosition(LogicalDirection.Forward);
            }
            else
            {
                // Skip content
                if (((TextPointer)textPointer).IsFrozen)
                    // Need to clone TextPointer before moving it.
                    textPointer = textPointer.CreatePointer();
                textPointer.MoveToNextContextPosition(LogicalDirection.Forward);
            }
        }

        if (paragraph != null) StructuralCache.CurrentFormatContext.DependentMax = (TextPointer)textPointer;

        return paragraph;
    }
}