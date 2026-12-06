// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Controls;
using System.Windows.Media;
using MS.Internal;
// TextBox, TextBlock

// Brush

//
// Description: A static class providing information about text content schema
//

namespace System.Windows.Documents;

internal static class TextSchema
{
    // ...............................................................
    //
    // Constructors
    //
    // ...............................................................

    static TextSchema()
    {
        // Initialize TextElement inheritable properties
        DependencyProperty[] textElementPropertyList =
        [
            FrameworkElement.LanguageProperty,
            FrameworkElement.FlowDirectionProperty,
            NumberSubstitution.CultureSourceProperty,
            NumberSubstitution.SubstitutionProperty,
            NumberSubstitution.CultureOverrideProperty,
            TextElement.FontFamilyProperty,
            TextElement.FontStyleProperty,
            TextElement.FontWeightProperty,
            TextElement.FontStretchProperty,
            TextElement.FontSizeProperty,
            TextElement.ForegroundProperty
        ];

        _inheritableTextElementProperties =
            new DependencyProperty[textElementPropertyList.Length + Typography.TypographyPropertiesList.Length];
        Array.Copy(textElementPropertyList, 0, _inheritableTextElementProperties, 0, textElementPropertyList.Length);
        Array.Copy(Typography.TypographyPropertiesList, 0, _inheritableTextElementProperties,
            textElementPropertyList.Length, Typography.TypographyPropertiesList.Length);

        // Initialize Block/FlowDocument inheritable properties
        DependencyProperty[] blockPropertyList =
        [
            Block.TextAlignmentProperty,
            Block.LineHeightProperty,
            Block.IsHyphenationEnabledProperty
        ];

        _inheritableBlockProperties =
            new DependencyProperty[blockPropertyList.Length + _inheritableTextElementProperties.Length];
        Array.Copy(blockPropertyList, 0, _inheritableBlockProperties, 0, blockPropertyList.Length);
        Array.Copy(_inheritableTextElementProperties, 0, _inheritableBlockProperties, blockPropertyList.Length,
            _inheritableTextElementProperties.Length);

        //
        // Initialize TableCell related inheritable properties.
        //
        DependencyProperty[] tableCellPropertyList =
        [
            Block.TextAlignmentProperty
        ];
        _inheritableTableCellProperties =
            new DependencyProperty[tableCellPropertyList.Length + _inheritableTextElementProperties.Length];
        Array.Copy(tableCellPropertyList, _inheritableTableCellProperties, tableCellPropertyList.Length);
        Array.Copy(_inheritableTextElementProperties, 0, _inheritableTableCellProperties, tableCellPropertyList.Length,
            _inheritableTextElementProperties.Length);
    }

    // ...............................................................
    //
    // Element Content Model
    //
    // ...............................................................

    internal static bool IsInTextContent(ITextPointer position)
    {
        return IsValidChild(position, typeof(string));
    }

#if UNUSED
    internal static bool IsValidChild(TextElement parent, TextElement child)
    {
        return ValidateChild(parent, child, false /* throwIfIllegalChild */, false /* throwIfIllegalHyperlinkDescendent */);
    }
#endif

    internal static bool ValidateChild(TextElement parent, TextElement child, bool throwIfIllegalChild,
        bool throwIfIllegalHyperlinkDescendent)
    {
        // Disallow nested hyperlink elements.
        if (HasHyperlinkAncestor(parent) &&
            HasIllegalHyperlinkDescendant(child, throwIfIllegalHyperlinkDescendent))
            return false;

        var isValidChild = IsValidChild(parent.GetType(), child.GetType());

        if (!isValidChild && throwIfIllegalChild)
            throw new InvalidOperationException(SR.Format(SR.TextSchema_ChildTypeIsInvalid, parent.GetType().Name,
                child.GetType().Name));

        return isValidChild;
    }

    internal static bool IsValidChild(TextElement parent, Type childType)
    {
        return ValidateChild(parent, childType, false /* throwIfIllegalChild */,
            false /* throwIfIllegalHyperlinkDescendent */);
    }

    internal static bool ValidateChild(TextElement parent, Type childType, bool throwIfIllegalChild,
        bool throwIfIllegalHyperlinkDescendent)
    {
        // Disallow nested hyperlink elements.
        if (HasHyperlinkAncestor(parent))
            if (typeof(Hyperlink).IsAssignableFrom(childType) ||
                typeof(AnchoredBlock).IsAssignableFrom(childType))
            {
                if (throwIfIllegalHyperlinkDescendent)
                    throw new InvalidOperationException(SR.Format(SR.TextSchema_IllegalHyperlinkChild, childType));
                return false;
            }

        var isValidChild = IsValidChild(parent.GetType(), childType);

        if (!isValidChild && throwIfIllegalChild)
            throw new InvalidOperationException(SR.Format(SR.TextSchema_ChildTypeIsInvalid, parent.GetType().Name,
                childType.Name));

        return isValidChild;
    }

    internal static bool IsValidChild(TextPointer position, Type childType)
    {
        return ValidateChild(position, childType, false /* throwIfIllegalChild */,
            false /* throwIfIllegalHyperlinkDescendent */);
    }

    internal static bool ValidateChild(TextPointer position, Type childType, bool throwIfIllegalChild,
        bool throwIfIllegalHyperlinkDescendent)
    {
        var parent = position.Parent;

        if (parent == null)
        {
            var leftElement = position.GetAdjacentElementFromOuterPosition(LogicalDirection.Backward);
            var rightElement = position.GetAdjacentElementFromOuterPosition(LogicalDirection.Forward);
            return (leftElement == null || IsValidSibling(leftElement.GetType(), childType)) &&
                   (rightElement == null || IsValidSibling(rightElement.GetType(), childType));
        }

        if (parent is TextElement)
            return ValidateChild((TextElement)parent, childType, throwIfIllegalChild,
                throwIfIllegalHyperlinkDescendent);

        var isValidChild = IsValidChild(parent.GetType(), childType);

        if (!isValidChild && throwIfIllegalChild)
            throw new InvalidOperationException(SR.Format(SR.TextSchema_ChildTypeIsInvalid, parent.GetType().Name,
                childType.Name));

        return isValidChild;
    }

    internal static bool IsValidSibling(Type siblingType, Type newType)
    {
        if (typeof(Inline).IsAssignableFrom(newType)) return typeof(Inline).IsAssignableFrom(siblingType);

        if (typeof(Block).IsAssignableFrom(newType)) return typeof(Block).IsAssignableFrom(siblingType);

        if (typeof(TableRowGroup).IsAssignableFrom(newType)) return typeof(TableRowGroup).IsAssignableFrom(siblingType);

        if (typeof(TableRow).IsAssignableFrom(newType)) return typeof(TableRow).IsAssignableFrom(siblingType);

        if (typeof(TableCell).IsAssignableFrom(newType)) return typeof(TableCell).IsAssignableFrom(siblingType);

        if (typeof(ListItem).IsAssignableFrom(newType)) return typeof(ListItem).IsAssignableFrom(siblingType);

        Invariant.Assert(false, "unexpected value for newType");
        return false;
    }

    internal static bool IsValidChild(ITextPointer position, Type childType)
    {
        // Disallow nested hyperlink elements.
        if (typeof(TextElement).IsAssignableFrom(position.ParentType) &&
            TextPointerBase.IsInHyperlinkScope(position))
            if (typeof(Hyperlink).IsAssignableFrom(childType) ||
                typeof(AnchoredBlock).IsAssignableFrom(childType))
                return false;

        return IsValidChild(position.ParentType, childType);
    }

    internal static bool IsValidChildOfContainer(Type parentType, Type childType)
    {
        Invariant.Assert(!typeof(TextElement).IsAssignableFrom(parentType));
        return IsValidChild(parentType, childType);
    }

    // Walks parents of this TextElement until it finds a hyperlink ancestor.
    internal static bool HasHyperlinkAncestor(TextElement element)
    {
        var ancestor = element as Inline;

        while (ancestor is not null and not Hyperlink) ancestor = ancestor.Parent as Inline;

        return ancestor != null;
    }

    internal static bool IsFormattingType(Type elementType)
    {
        return
            typeof(Run).IsAssignableFrom(elementType) ||
            typeof(Span).IsAssignableFrom(elementType);
    }

    internal static bool IsKnownType(Type elementType)
    {
        return elementType.Module == typeof(TextElement).Module || // presentationframework
               elementType.Module == typeof(UIElement).Module; // presentationcore
    }

    internal static bool IsNonFormattingInline(Type elementType)
    {
        return typeof(Inline).IsAssignableFrom(elementType) && !IsFormattingType(elementType);
    }

    internal static bool IsMergeableInline(Type elementType)
    {
        return IsFormattingType(elementType) && !IsNonMergeableInline(elementType);
    }

    internal static bool IsNonMergeableInline(Type elementType)
    {
        var att = (TextElementEditingBehaviorAttribute)Attribute.GetCustomAttribute(elementType,
            typeof(TextElementEditingBehaviorAttribute));
        if (att != null && !att.IsMergeable) return true;

        return false;
    }

    internal static bool AllowsParagraphMerging(Type elementType)
    {
        return
            typeof(Paragraph).IsAssignableFrom(elementType) ||
            typeof(ListItem).IsAssignableFrom(elementType) ||
            typeof(List).IsAssignableFrom(elementType) ||
            typeof(Section).IsAssignableFrom(elementType);
    }

    internal static bool IsParagraphOrBlockUIContainer(Type elementType)
    {
        return
            typeof(Paragraph).IsAssignableFrom(elementType) ||
            typeof(BlockUIContainer).IsAssignableFrom(elementType);
    }

    // Identifies any block element
    internal static bool IsBlock(Type type)
    {
        //
        return typeof(Block).IsAssignableFrom(type);
    }

    internal static bool IsBreak(Type type)
    {
        //
        return typeof(LineBreak).IsAssignableFrom(type);
    }

    // ...............................................................
    //
    // Formatting Properties
    //
    // ...............................................................

    // Helper for defining whether text decoration value is non-empty collection
    internal static bool HasTextDecorations(object value)
    {
        return value is TextDecorationCollection && ((TextDecorationCollection)value).Count > 0;
    }

    // From a given element type returns one of statically known
    // reduceElement parameter: True value of this parameter indicates that
    // serialization goes into XamlPackage, so all elements
    // can be preserved as is; otherwise some of them must be
    // reduced into simpler representations (such as InlineUIContainer -> Run
    // and BlockUIContainer -> Paragraph).
    internal static Type GetStandardElementType(Type type, bool reduceElement)
    {
        // Run-derived elements
        if (typeof(Run).IsAssignableFrom(type))
            // Must be after all elements derived from Run
            return typeof(Run);
        // Span-derived elements
        if (typeof(Hyperlink).IsAssignableFrom(type)) return typeof(Hyperlink);

        if (typeof(Span).IsAssignableFrom(type))
            // Must be after all other standard Span-derived elements such as Hyperlink, Bold, etc.
            return typeof(Span);
        // Other Inline elements
        if (typeof(InlineUIContainer).IsAssignableFrom(type))
            return reduceElement ? typeof(Run) : typeof(InlineUIContainer);

        if (typeof(LineBreak).IsAssignableFrom(type)) return typeof(LineBreak);

        if (typeof(Floater).IsAssignableFrom(type)) return typeof(Floater);

        if (typeof(Figure).IsAssignableFrom(type)) return typeof(Figure);
        // Block-derived elements
        if (typeof(Paragraph).IsAssignableFrom(type)) return typeof(Paragraph);

        if (typeof(Section).IsAssignableFrom(type)) return typeof(Section);

        if (typeof(List).IsAssignableFrom(type)) return typeof(List);

        if (typeof(Table).IsAssignableFrom(type)) return typeof(Table);

        if (typeof(BlockUIContainer).IsAssignableFrom(type))
            return reduceElement ? typeof(Paragraph) : typeof(BlockUIContainer);
        // Other TextElements
        if (typeof(ListItem).IsAssignableFrom(type)) return typeof(ListItem);

        if (typeof(TableColumn).IsAssignableFrom(type)) return typeof(TableColumn);

        if (typeof(TableRowGroup).IsAssignableFrom(type)) return typeof(TableRowGroup);

        if (typeof(TableRow).IsAssignableFrom(type)) return typeof(TableRow);

        if (typeof(TableCell).IsAssignableFrom(type)) return typeof(TableCell);

        // To make compiler happy in cases of Invariant.Assert - return something
        Invariant.Assert(false,
            "We do not expect any unknown elements derived directly from TextElement, Block or Inline. Schema must have been checking for that");
        return null;
    }

    // Returns a list of inheritable properties applicable to a particular type
    internal static DependencyProperty[] GetInheritableProperties(Type type)
    {
        if (typeof(TableCell).IsAssignableFrom(type)) return _inheritableTableCellProperties;

        if (typeof(Block).IsAssignableFrom(type) || typeof(FlowDocument).IsAssignableFrom(type))
            return _inheritableBlockProperties;

        Invariant.Assert(typeof(TextElement).IsAssignableFrom(type) || typeof(TableColumn).IsAssignableFrom(type),
            "type must be one of TextElement, FlowDocument or TableColumn");

        return _inheritableTextElementProperties;
    }

    // Returns a list of noninheritable properties applicable to a particular type
    // They are safe to be transferred from outer scope to inner scope when the outer one 
    // is removed (e.g. TextRangeEdit.RemoveUnnecessarySpans(...)). 
    internal static DependencyProperty[] GetNoninheritableProperties(Type type)
    {
        // Run-derived elements
        if (typeof(Run).IsAssignableFrom(type))
            // Must be after all elements derived from Run
            return _inlineProperties;
        // Span-derived elements
        if (typeof(Hyperlink).IsAssignableFrom(type)) return _hyperlinkProperties;

        if (typeof(Span).IsAssignableFrom(type))
            // Must be after all other standard Span-derived elements such as Hyperlink, Bold, etc.
            return _inlineProperties;
        // Other Inline elements
        if (typeof(InlineUIContainer).IsAssignableFrom(type)) return _inlineProperties;

        if (typeof(LineBreak).IsAssignableFrom(type)) return [];

        if (typeof(Floater).IsAssignableFrom(type)) return _floaterProperties;

        if (typeof(Figure).IsAssignableFrom(type)) return _figureProperties;
        // Block-derived elements
        if (typeof(Paragraph).IsAssignableFrom(type)) return _paragraphProperties;

        if (typeof(Section).IsAssignableFrom(type)) return _blockProperties;

        if (typeof(List).IsAssignableFrom(type)) return _listProperties;

        if (typeof(Table).IsAssignableFrom(type)) return _tableProperties;

        if (typeof(BlockUIContainer).IsAssignableFrom(type)) return _blockProperties;
        // Other TextElements
        if (typeof(ListItem).IsAssignableFrom(type)) return _listItemProperties;

        if (typeof(TableColumn).IsAssignableFrom(type)) return _tableColumnProperties;

        if (typeof(TableRowGroup).IsAssignableFrom(type)) return _tableRowGroupProperties;

        if (typeof(TableRow).IsAssignableFrom(type)) return _tableRowProperties;

        if (typeof(TableCell).IsAssignableFrom(type)) return _tableCellProperties;

        Invariant.Assert(false,
            "We do not expect any unknown elements derived directly from TextElement. Schema must have been checking for that");
        return []; // to make compiler happy
    }

    // Compares two values for equality
    internal static bool ValuesAreEqual(object value1, object value2)
    {
        if (value1 == value2) // this check includes two nulls
            return true;

        // Comparing null with empty collections
        if (value1 == null)
        {
            if (value2 is TextDecorationCollection decorations2) return decorations2.Count == 0;

            if (value2 is TextEffectCollection effects2) return effects2.Count == 0;
            return false;
        }

        if (value2 == null)
        {
            if (value1 is TextDecorationCollection decorations1) return decorations1.Count == 0;

            if (value1 is TextEffectCollection effects1) return effects1.Count == 0;
            return false;
        }

        // Must be of exactly the same types (really ?)
        // Should we ever return true for different types?
        if (value1.GetType() != value2.GetType()) return false;

        // Special cases for known types: TextDecorations, FontFamily, Brush
        if (value1 is TextDecorationCollection)
        {
            var decorations1 = (TextDecorationCollection)value1;
            var decorations2 = (TextDecorationCollection)value2;
            return decorations1.ValueEquals(decorations2);
        }

        if (value1 is FontFamily fontFamily1)
        {
            var fontFamily2 = (FontFamily)value2;
            return fontFamily1.Equals(fontFamily2);
        }

        if (value1 is Brush) return AreBrushesEqual((Brush)value1, (Brush)value2);

        var string1 = value1.ToString();
        var string2 = value2.ToString();
        return string1 == string2;
    }

    internal static bool IsParagraphProperty(DependencyProperty formattingProperty)
    {
        // Check inheritable paragraph properties
        for (var i = 0; i < _inheritableBlockProperties.Length; i++)
            if (formattingProperty == _inheritableBlockProperties[i])
                return true;

        // Check non-inheritable paragraph properties
        for (var i = 0; i < _paragraphProperties.Length; i++)
            if (formattingProperty == _paragraphProperties[i])
                return true;

        return false;
    }

    internal static bool IsCharacterProperty(DependencyProperty formattingProperty)
    {
        // Check inheritable inline properties
        for (var i = 0; i < _inheritableTextElementProperties.Length; i++)
            if (formattingProperty == _inheritableTextElementProperties[i])
                return true;

        // Check non-inheritable Inline properties
        for (var i = 0; i < _inlineProperties.Length; i++)
            if (formattingProperty == _inlineProperties[i])
                return true;

        return false;
    }

    internal static bool IsNonFormattingCharacterProperty(DependencyProperty property)
    {
        for (var i = 0; i < _nonFormattingCharacterProperties.Length; i++)
            if (property == _nonFormattingCharacterProperties[i])
                return true;

        return false;
    }

    internal static DependencyProperty[] GetNonFormattingCharacterProperties()
    {
        return _nonFormattingCharacterProperties;
    }

    internal static bool IsStructuralCharacterProperty(DependencyProperty formattingProperty)
    {
        int i;

        for (i = 0; i < StructuralCharacterProperties.Length; i++)
            if (formattingProperty == StructuralCharacterProperties[i])
                break;

        return i < StructuralCharacterProperties.Length;
    }

    // Returns true if a property value can be incremented or decremented
    internal static bool IsPropertyIncremental(DependencyProperty property)
    {
        if (property == null) return false;

        var propertyType = property.PropertyType;

        return
            typeof(double).IsAssignableFrom(propertyType) ||
            typeof(long).IsAssignableFrom(propertyType) ||
            typeof(int).IsAssignableFrom(propertyType) ||
            typeof(Thickness).IsAssignableFrom(propertyType);
    }

    // Set of properties affecting editing behavior that must be transferred
    // from hosting UI elements (like RichTextBox) to FlowDocument to ensure appropriate
    // editing behavior. 
    // This is especially important for FlowDocuments with FormattingDefaults="Standalone".
    internal static DependencyProperty[] BehavioralProperties { get; } =
    [
        UIElement.AllowDropProperty
    ];

    internal static DependencyProperty[] ImageProperties { get; } =
    [
        Image.SourceProperty,
        Image.StretchProperty,
        Image.StretchDirectionProperty,

        // Inherits FrameworkElement properties
        //FrameworkElement.StyleProperty,
        //FrameworkElement.OverridesDefaultStyleProperty,
        //FrameworkElement.DataContextProperty,
        FrameworkElement.LanguageProperty,
        //FrameworkElement.NameProperty,
        //FrameworkElement.TagProperty,
        //FrameworkElement.InputScopeProperty,
        FrameworkElement.LayoutTransformProperty,
        FrameworkElement.WidthProperty,
        FrameworkElement.MinWidthProperty,
        FrameworkElement.MaxWidthProperty,
        FrameworkElement.HeightProperty,
        FrameworkElement.MinHeightProperty,
        FrameworkElement.MaxHeightProperty,
        //FrameworkElement.FlowDirectionProperty,
        FrameworkElement.MarginProperty,
        FrameworkElement.HorizontalAlignmentProperty,
        FrameworkElement.VerticalAlignmentProperty,
        //FrameworkElement.FocusVisualStyleProperty,
        FrameworkElement.CursorProperty,
        FrameworkElement.ForceCursorProperty,
        //FrameworkElement.FocusableProperty,
        FrameworkElement.ToolTipProperty,
        //FrameworkElement.ContextMenuProperty,

        // Inherits UIElement properties
        //UIElement.AllowDropProperty,
        UIElement.RenderTransformProperty,
        UIElement.RenderTransformOriginProperty,
        UIElement.OpacityProperty,
        UIElement.OpacityMaskProperty,
        UIElement.BitmapEffectProperty,
        UIElement.BitmapEffectInputProperty,
        UIElement.VisibilityProperty,
        UIElement.ClipToBoundsProperty,
        UIElement.ClipProperty,
        UIElement.SnapsToDevicePixelsProperty,

        // Inherits TextBlock properties
        TextBlock.BaselineOffsetProperty
    ];

    // List of structural properties.
    internal static DependencyProperty[] StructuralCharacterProperties { get; } =
    [
        Inline.FlowDirectionProperty
    ];


    private static bool IsValidChild(Type parentType, Type childType)
    {
        // Text Content
        if (parentType ==
            null || // Make sure that TextPointer.ParentType is never null. This happens in PasswordBox and in TextBox.
            typeof(Run).IsAssignableFrom(parentType) ||
            typeof(TextBox).IsAssignableFrom(parentType) ||
            typeof(PasswordBox).IsAssignableFrom(parentType))
            // NOTE: Even though we use TextBlock or FlowDocumentView for TextBox's render scope,
            // a parent for position will be directly TextBlock or PasswordBox, thus allowing
            // text content. Otherwise neither TextBlock nor FlowDocumentView allow direct text content -
            // only through Run.
            return childType == typeof(string);
        // TextBlock allowed children
        if (typeof(TextBlock).IsAssignableFrom(parentType))
            return typeof(Inline).IsAssignableFrom(childType) &&
                   !typeof(AnchoredBlock).IsAssignableFrom(childType);
        // Hyperlink allowed children
        if (typeof(Hyperlink).IsAssignableFrom(parentType))
            return typeof(Inline).IsAssignableFrom(childType) &&
                   !typeof(Hyperlink).IsAssignableFrom(childType) &&
                   !typeof(AnchoredBlock).IsAssignableFrom(childType);
        // Inline items
        if (typeof(Span).IsAssignableFrom(parentType) ||
            typeof(Paragraph).IsAssignableFrom(parentType) ||
            typeof(AccessText).IsAssignableFrom(parentType))
            return typeof(Inline).IsAssignableFrom(childType);
        // Inline UIElements
        if (typeof(InlineUIContainer).IsAssignableFrom(parentType))
            return typeof(UIElement).IsAssignableFrom(childType);
        // List Content
        if (typeof(List).IsAssignableFrom(parentType)) return typeof(ListItem).IsAssignableFrom(childType);
        // Table Content
        if (typeof(Table).IsAssignableFrom(parentType)) return typeof(TableRowGroup).IsAssignableFrom(childType);

        if (typeof(TableRowGroup).IsAssignableFrom(parentType)) return typeof(TableRow).IsAssignableFrom(childType);

        if (typeof(TableRow).IsAssignableFrom(parentType)) return typeof(TableCell).IsAssignableFrom(childType);
        // Block Content
        // We can move this test up to improve perf
        if (
            typeof(Section).IsAssignableFrom(parentType) ||
            typeof(ListItem).IsAssignableFrom(parentType) ||
            typeof(TableCell).IsAssignableFrom(parentType) ||
            typeof(Floater).IsAssignableFrom(parentType) ||
            typeof(Figure).IsAssignableFrom(parentType) ||
            typeof(FlowDocument).IsAssignableFrom(parentType))
            return typeof(Block).IsAssignableFrom(childType);
        // Block UIElements
        if (typeof(BlockUIContainer).IsAssignableFrom(parentType)) return typeof(UIElement).IsAssignableFrom(childType);

        return false;
    }

    // Returns true if passed textelement has any Hyperlink or AnchoredBlock descendant.
    // It this context, the element or one of its ancestors is a Hyperlink.
    private static bool HasIllegalHyperlinkDescendant(TextElement element, bool throwIfIllegalDescendent)
    {
        var start = element.ElementStart;
        var end = element.ElementEnd;

        while (start.CompareTo(end) < 0)
        {
            var forwardContext = start.GetPointerContext(LogicalDirection.Forward);
            if (forwardContext == TextPointerContext.ElementStart)
            {
                var nextElement = (TextElement)start.GetAdjacentElement(LogicalDirection.Forward);

                if (nextElement is Hyperlink or
                    AnchoredBlock)
                {
                    if (throwIfIllegalDescendent)
                        throw new InvalidOperationException(SR.Format(SR.TextSchema_IllegalHyperlinkChild,
                            nextElement.GetType()));
                    return true;
                }
            }

            start = start.GetNextContextPosition(LogicalDirection.Forward);
        }

        return false;
    }

    private static bool AreBrushesEqual(Brush brush1, Brush brush2)
    {
        if (brush1 is SolidColorBrush solidBrush1) return solidBrush1.Color.Equals(((SolidColorBrush)brush2).Color);

        // When the brush is not serializable to string, we consider values equal only is they are equal as objects
        var string1 = DPTypeDescriptorContext.GetStringValue(TextElement.BackgroundProperty, brush1);
        var string2 = DPTypeDescriptorContext.GetStringValue(TextElement.BackgroundProperty, brush2);
        return string1 != null && string2 != null ? string1 == string2 : false;
    }


    // List of all inheritable properties applicable to TextElement types
    private static readonly DependencyProperty[] _inheritableTextElementProperties;

    // Block element adds a few inhertiable properties that dont apply to other TextElement types, 
    // this list includes inheritable properties applicable to Block and also root FlowDocument types.
    private static readonly DependencyProperty[] _inheritableBlockProperties;

    // TableCell element adds inheritable TextAlignmentProperty that doesn't apply to other TextElement types.
    private static readonly DependencyProperty[] _inheritableTableCellProperties;

    // List of all non-inheritable properties applicable to Hyperlink element
    private static readonly DependencyProperty[] _hyperlinkProperties =
    [
        Hyperlink.NavigateUriProperty,
        Hyperlink.TargetNameProperty,
        Hyperlink.CommandProperty,
        Hyperlink.CommandParameterProperty,
        Hyperlink.CommandTargetProperty,

        // Inherits Inline Properties
        Inline.BaselineAlignmentProperty,
        Inline.TextDecorationsProperty,

        // Inherits TextElement properties
        TextElement.BackgroundProperty,
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor

        // Inherits FrameworkContentElement properties
        FrameworkContentElement.ToolTipProperty
    ];

    // List of all non-inheritable properties applicable to Inline element
    private static readonly DependencyProperty[] _inlineProperties =
    [
        Inline.BaselineAlignmentProperty,
        Inline.TextDecorationsProperty,

        // Inherits TextElement properties
        TextElement.BackgroundProperty
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor
    ];

    // List of all non-inheritable properties applicable to Paragraph element
    private static readonly DependencyProperty[] _paragraphProperties =
    [
        Paragraph.MinWidowLinesProperty,
        Paragraph.MinOrphanLinesProperty,
        Paragraph.TextIndentProperty,
        Paragraph.KeepWithNextProperty,
        Paragraph.KeepTogetherProperty,
        Paragraph.TextDecorationsProperty,

        // Inherits Block properties
        Block.MarginProperty,
        Block.PaddingProperty,
        Block.BorderThicknessProperty,
        Block.BorderBrushProperty,

        // Inherits TextElement properties
        TextElement.BackgroundProperty
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor
    ];

    // List of all non-inheritable properties applicable to List element
    private static readonly DependencyProperty[] _listProperties =
    [
        List.MarkerStyleProperty,
        List.MarkerOffsetProperty,
        List.StartIndexProperty,

        // Inherits Block properties
        Block.MarginProperty,
        Block.PaddingProperty,
        Block.BorderThicknessProperty,
        Block.BorderBrushProperty,

        // Inherits TextElement properties
        TextElement.BackgroundProperty
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor
    ];

    // List of all non-inheritable properties applicable to ListItem element
    private static readonly DependencyProperty[] _listItemProperties =
    [
        // Adds owner to Block properties
        ListItem.MarginProperty,
        ListItem.PaddingProperty,
        ListItem.BorderThicknessProperty,
        ListItem.BorderBrushProperty,

        // Inherits TextElement properties
        TextElement.BackgroundProperty
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor
    ];

    // List of all non-inheritable properties applicable to Table element
    private static readonly DependencyProperty[] _tableProperties =
    [
        Table.CellSpacingProperty,

        // Inherits Block properties
        Block.MarginProperty,
        Block.PaddingProperty,
        Block.BorderThicknessProperty,
        Block.BorderBrushProperty,

        // Inherits TextElement properties
        TextElement.BackgroundProperty
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor
    ];

    // List of all non-inheritable properties applicable to TableColumn element
    private static readonly DependencyProperty[] _tableColumnProperties =
    [
        TableColumn.WidthProperty,
        TableColumn.BackgroundProperty
    ];

    // List of all non-inheritable properties applicable to TableRowGroup element
    private static readonly DependencyProperty[] _tableRowGroupProperties =
    [
        // Inherits TextElement properties
        TextElement.BackgroundProperty
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor
    ];

    // List of all non-inheritable properties applicable to TableRow element
    private static readonly DependencyProperty[] _tableRowProperties =
    [
        // Inherits TextElement properties
        TextElement.BackgroundProperty
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor
    ];

    // List of all non-inheritable properties applicable to TableCell element
    private static readonly DependencyProperty[] _tableCellProperties =
    [
        TableCell.ColumnSpanProperty,
        TableCell.RowSpanProperty,

        // Adds ownership to Block properties
        TableCell.PaddingProperty,
        TableCell.BorderThicknessProperty,
        TableCell.BorderBrushProperty,

        // Inherits TextElement properties
        TextElement.BackgroundProperty
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor
    ];

    // List of all non-inheritable properties applicable to Floater element
    private static readonly DependencyProperty[] _floaterProperties =
    [
        Floater.HorizontalAlignmentProperty,
        Floater.WidthProperty,

        // Adds ownership to Block properties
        Floater.MarginProperty,
        Floater.PaddingProperty,
        Floater.BorderThicknessProperty,
        Floater.BorderBrushProperty,

        // Inherits TextElement properties
        TextElement.BackgroundProperty
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor
    ];

    // List of all non-inheritable properties applicable to Figure element
    private static readonly DependencyProperty[] _figureProperties =
    [
        Figure.HorizontalAnchorProperty,
        Figure.VerticalAnchorProperty,
        Figure.HorizontalOffsetProperty,
        Figure.VerticalOffsetProperty,
        Figure.CanDelayPlacementProperty,
        Figure.WrapDirectionProperty,
        Figure.WidthProperty,
        Figure.HeightProperty,

        // Adds ownership to Block properties
        Figure.MarginProperty,
        Figure.PaddingProperty,
        Figure.BorderThicknessProperty,
        Figure.BorderBrushProperty,

        // Inherits TextElement properties
        TextElement.BackgroundProperty
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor
    ];

    // List of all non-inheritable properties applicable to Block element
    private static readonly DependencyProperty[] _blockProperties =
    [
        Block.MarginProperty,
        Block.PaddingProperty,
        Block.BorderThicknessProperty,
        Block.BorderBrushProperty,
        Block.BreakPageBeforeProperty,
        Block.BreakColumnBeforeProperty,
        Block.ClearFloatersProperty,
        Block.IsHyphenationEnabledProperty,

        // Inherits TextElement properties
        TextElement.BackgroundProperty
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor
    ];

    // List of all non-inheritable properties applicable to TextElement element
    private static readonly DependencyProperty[] _textElementPropertyList =
    [
        TextElement.BackgroundProperty
        //TextElement.TextEffectsProperty, -- the property is not supported in text editor
    ];

    // List of all non-inheritable properties applicable to Image element

    // Behavioral property list

    // Structural property list.
    // NB: Existing code depends on these being inheritable properties.

    // List of inline properties (both inheritable or non-inheritable) that are "content" properties, not "formatting" properties.
    private static readonly DependencyProperty[] _nonFormattingCharacterProperties =
    [
        FrameworkElement.FlowDirectionProperty,
        FrameworkElement.LanguageProperty,
        Run.TextProperty
    ];
}