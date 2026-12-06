// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Controls;
using System.Windows.Markup;
// ContentWrapper
// TextBlock

// 
// Description: Collection of Inline elements
//

namespace System.Windows.Documents;

[ContentWrapper(typeof(Run))]
[ContentWrapper(typeof(InlineUIContainer))]
[WhitespaceSignificantCollection]
public class InlineCollection : TextElementCollection<Inline>, IList
{
    // Constructor is internal. We allow InlineCollection creation only from inside owning elements such as TextBlock or TextElement.
    // Note that when a SiblingInlines collection is created for an Inline, the owner of collection is that member Inline object.
    // Flag isOwnerParent indicates whether owner is a parent or a member of the collection.
    internal InlineCollection(DependencyObject owner, bool isOwnerParent)
        : base(owner, isOwnerParent)
    {
    }


    public Inline FirstInline => FirstChild;

    public Inline LastInline => LastChild;


    internal override int OnAdd(object value)
    {
        int index;


        if (value is string text)
        {
            index = AddText(text, true /* returnIndex */);
        }
        else
        {
            TextContainer.BeginChange();
            try
            {
                if (value is UIElement uiElement)
                    index = AddUIElement(uiElement, true /* returnIndex */);
                else
                    index = base.OnAdd(value);
            }
            finally
            {
                TextContainer.EndChange();
            }
        }

        return index;
    }

    public void Add(string text)
    {
        AddText(text, false /* returnIndex */);
    }

    public void Add(UIElement uiElement)
    {
        AddUIElement(uiElement, false /* returnIndex */);
    }


    internal override void ValidateChild(Inline child)
    {
        base.ValidateChild(child);

        if (Parent is TextElement)
        {
            TextSchema.ValidateChild((TextElement)Parent, child, true /* throwIfIllegalChild */,
                true /* throwIfIllegalHyperlinkDescendent */);
        }
        else
        {
            if (!TextSchema.IsValidChildOfContainer(Parent.GetType(), child.GetType()))
                throw new InvalidOperationException(SR.Format(SR.TextSchema_ChildTypeIsInvalid, Parent.GetType().Name,
                    child.GetType().Name));
        }
    }


    // Worker for OnAdd and Add(string).
    // If returnIndex == true, uses the more costly IList.Add
    // to calculate and return the index of the newly inserted
    // Run, otherwise returns -1.
    private int AddText(string text, bool returnIndex)
    {
        ArgumentNullException.ThrowIfNull(text);

        // Special case for TextBlock - to keep its simple content in simple state
        if (Parent is TextBlock textBlock)
            if (!textBlock.HasComplexContent)
            {
                textBlock.Text += text;
                return 0; // There's always one implicit Run with simple content, at index 0.
            }

        TextContainer.BeginChange();
        try
        {
            var implicitRun = Run.CreateImplicitRun(Parent);
            int index;

            if (returnIndex)
            {
                index = base.OnAdd(implicitRun);
            }
            else
            {
                Add(implicitRun);
                index = -1;
            }

            // Set the Text property after inserting the Run to avoid allocating
            // a temporary TextContainer.
            implicitRun.Text = text;

            return index;
        }
        finally
        {
            TextContainer.EndChange();
        }
    }

    // Worker for OnAdd and Add(UIElement).
    // If returnIndex == true, uses the more costly IList.Add
    // to calculate and return the index of the newly inserted
    // Run, otherwise returns -1.
    private int AddUIElement(UIElement uiElement, bool returnIndex)
    {
        ArgumentNullException.ThrowIfNull(uiElement);

        var implicitInlineUIContainer = Run.CreateImplicitInlineUIContainer(Parent);
        int index;

        if (returnIndex)
        {
            index = base.OnAdd(implicitInlineUIContainer);
        }
        else
        {
            Add(implicitInlineUIContainer);
            index = -1;
        }

        implicitInlineUIContainer.Child = uiElement;

        return index;
    }
}