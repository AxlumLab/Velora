// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: InlineUIContainer - a wrapper for embedded UIElements in text 
//    flow content inline collections
//

using System.Windows.Markup;
using MS.Internal.Documents;
// XamlDesignerSerializationManager

namespace System.Windows.Documents;

[ContentProperty("Child")]
[TextElementEditingBehaviorAttribute(IsMergeable = false)]
public class InlineUIContainer : Inline
{
    private UIElementIsland _uiElementIsland;


    public InlineUIContainer()
    {
    }

    public InlineUIContainer(UIElement childUIElement) : this(childUIElement, null)
    {
    }

    public InlineUIContainer(UIElement childUIElement, TextPointer insertionPosition)
    {
        insertionPosition?.TextContainer.BeginChange();
        try
        {
            // This will throw InvalidOperationException if schema validity is violated.
            insertionPosition?.InsertInline(this);

            Child = childUIElement;
        }
        finally
        {
            insertionPosition?.TextContainer.EndChange();
        }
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


    internal UIElementIsland UIElementIsland
    {
        get
        {
            UpdateUIElementIsland();

            return _uiElementIsland;
        }
    }


    private void UpdateUIElementIsland()
    {
        var childElement = Child;

        if (_uiElementIsland == null || _uiElementIsland.Root != childElement)
        {
            _uiElementIsland?.Dispose();
            _uiElementIsland = null;

            if (childElement != null) _uiElementIsland = new UIElementIsland(childElement);
        }
    }
}