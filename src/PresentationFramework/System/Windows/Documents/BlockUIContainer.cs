// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: BlockUIContainer - a wrapper for embedded UIElements in text 
//    flow content block collections
//

using System.Windows.Markup;

// ContentProperty

namespace System.Windows.Documents;

[ContentProperty("Child")]
public class BlockUIContainer : Block
{
    public BlockUIContainer()
    {
    }

    public BlockUIContainer(UIElement uiElement)
    {
        ArgumentNullException.ThrowIfNull(uiElement);
        Child = uiElement;
    }


    public UIElement Child
    {
        get => ContentStart.GetAdjacentElement(LogicalDirection.Forward) as UIElement;

        set
        {
            var textContainer = TextContainer;

            textContainer.BeginChange();
            try
            {
                var contentStart = ContentStart;

                var child = Child;
                if (child != null)
                {
                    textContainer.DeleteContentInternal(contentStart, ContentEnd);
                    ContainerTextElementField.ClearValue(child);
                }

                if (value != null)
                {
                    ContainerTextElementField.SetValue(value, this);
                    contentStart.InsertUIElement(value);
                }
            }
            finally
            {
                textContainer.EndChange();
            }
        }
    }
}