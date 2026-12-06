// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.IO;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using System.Xml;
using MS.Internal;

// Parser

namespace System.Windows.Documents;

public class TextRange : ITextRange
{
    // Boolean flag, set to true via constructor when you want to use the RestrictiveXamlXmlReader  
    private readonly bool _useRestrictiveXamlXmlReader;

    // Generation id associated with this range. Remembers the state of TextContainer
    // at the moment of the last range building/normalization

    // Count of nested move sequences.

    // Undo unit associated with the current change block, if any.

    // Boolean flags, set with Flags enum.
    private Flags _flags;


    // A collection of TextSegments. Contains at least one segment.
    private List<TextSegment> _textSegments;


    public TextRange(TextPointer position1, TextPointer position2) :
        this(position1, (ITextPointer)position2)
    {
    }

    internal TextRange(ITextPointer position1, ITextPointer position2)
        : this(position1, position2, false /* ignoreTextUnitBoundaries */)
    {
    }

    internal TextRange(TextPointer position1, TextPointer position2, bool useRestrictiveXamlXmlReader) :
        this(position1, (ITextPointer)position2)
    {
        _useRestrictiveXamlXmlReader = useRestrictiveXamlXmlReader;
    }

    // ignoreTextUnitBoundaries - true if normalization should ignore text
    // normalization (surrogates, combining marks, etc).
    // Used for fine-grained control by IMEs.
    internal TextRange(ITextPointer position1, ITextPointer position2, bool ignoreTextUnitBoundaries)
    {
        ArgumentNullException.ThrowIfNull(position1);
        ArgumentNullException.ThrowIfNull(position2);

        SetFlags(ignoreTextUnitBoundaries, Flags.IgnoreTextUnitBoundaries);

        ValidationHelper.VerifyPosition(position1.TextContainer, position1, nameof(position1));
        ValidationHelper.VerifyPosition(position1.TextContainer, position2, nameof(position2));

        TextRangeBase.Select(this, position1, position2);
    }


    //......................................................
    //
    //  Boundary Positions
    //
    //......................................................

    public TextPointer Start => (TextPointer)((ITextRange)this).Start;

    public TextPointer End => (TextPointer)((ITextRange)this).End;

    public bool IsEmpty => ((ITextRange)this).IsEmpty;

    //......................................................
    //
    //  Content - rich and plain
    //
    //......................................................

    internal bool HasConcreteTextContainer => ((ITextRange)this).HasConcreteTextContainer;

    internal FrameworkElement ContainingFrameworkElement
    {
        get
        {
            if (HasConcreteTextContainer) return Start.ContainingFrameworkElement;

            return null;
        }
    }

    public string Text
    {
        get => ((ITextRange)this).Text;

        set => ((ITextRange)this).Text = value;
    }

    internal string Xml
    {
        get => ((ITextRange)this).Xml;

        set
        {
            // Note that setter for this property is not in ITextRange
            // so we use virtual mechanism for extensibility in TextSelection
            TextRangeBase.BeginChange(this);
            try
            {
                // Parse the fragment into a separate subtree
                var xamlObject = XamlReader.Load(new XmlTextReader(new StringReader(value)),
                    _useRestrictiveXamlXmlReader);

                if (xamlObject is TextElement fragment) SetXmlVirtual(fragment);
            }
            finally
            {
                TextRangeBase.EndChange(this);
            }
        }
    }

    //......................................................
    //
    //  Table Selection Properties
    //
    //......................................................

    internal bool IsTableCellRange => ((ITextRange)this).IsTableCellRange;

    // Set true if a Changed event is pending.
    // This method only intended for use by derived classes
    // (but may not be declared "protected" without public
    // exposure).
    internal bool _IsChanged
    {
        get => CheckFlags(Flags.IsChanged);

        set => SetFlags(value, Flags.IsChanged);
    }


    internal int ChangeBlockLevel { get; private set; }


    //......................................................
    //
    // Selection Building
    //
    //......................................................

    bool ITextRange.Contains(ITextPointer position)
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        return TextRangeBase.Contains(this, position);
    }

    void ITextRange.Select(ITextPointer position1, ITextPointer position2)
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.Select(this, position1, position2);
    }

    void ITextRange.SelectWord(ITextPointer position)
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.SelectWord(this, position);
    }

    void ITextRange.SelectParagraph(ITextPointer position)
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.SelectParagraph(this, position);
    }

    void ITextRange.ApplyTypingHeuristics(bool overType)
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.ApplyTypingHeuristics(this, overType);
    }

    object ITextRange.GetPropertyValue(DependencyProperty formattingProperty)
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        return TextRangeBase.GetPropertyValue(this, formattingProperty);
    }

    UIElement ITextRange.GetUIElementSelected()
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        return TextRangeBase.GetUIElementSelected(this);
    }

    //......................................................
    //
    // Range Content Serialization
    //
    //......................................................

    bool ITextRange.CanSave(string dataFormat)
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        return TextRangeBase.CanSave(this, dataFormat);
    }

    void ITextRange.Save(Stream stream, string dataFormat)
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.Save(this, stream, dataFormat, false);
    }

    void ITextRange.Save(Stream stream, string dataFormat, bool preserveTextElements)
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.Save(this, stream, dataFormat, preserveTextElements);
    }

    //......................................................
    //
    // Change Notifications
    //
    //......................................................

    void ITextRange.BeginChange()
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.BeginChange(this);
    }

    void ITextRange.BeginChangeNoUndo()
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.BeginChangeNoUndo(this);
    }

    void ITextRange.EndChange()
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.EndChange(this, false /* disableScroll */, false /* skipEvents */);
    }

    void ITextRange.EndChange(bool disableScroll, bool skipEvents)
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.EndChange(this, disableScroll, skipEvents);
    }

    IDisposable ITextRange.DeclareChangeBlock()
    {
        return new ChangeBlock(this, false /* disableScroll */);
    }

    IDisposable ITextRange.DeclareChangeBlock(bool disableScroll)
    {
        return new ChangeBlock(this, disableScroll);
    }

    void ITextRange.NotifyChanged(bool disableScroll, bool skipEvents)
    {
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.NotifyChanged(this, disableScroll);
    }


    bool ITextRange.IgnoreTextUnitBoundaries => CheckFlags(Flags.IgnoreTextUnitBoundaries);

    //......................................................
    //
    //  Boundary Positions
    //
    //......................................................

    ITextPointer ITextRange.Start =>
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.GetStart(this);

    ITextPointer ITextRange.End =>
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.GetEnd(this);

    bool ITextRange.IsEmpty =>
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.GetIsEmpty(this);

    List<TextSegment> ITextRange.TextSegments =>
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.GetTextSegments(this);

    //......................................................
    //
    //  Content - rich and plain
    //
    //......................................................

    bool ITextRange.HasConcreteTextContainer
    {
        get
        {
            Invariant.Assert(_textSegments != null, "_textSegments must not be null");
            Invariant.Assert(_textSegments.Count > 0, "_textSegments.Count must be > 0");
            return _textSegments[0].Start is TextPointer;
        }
    }

    string ITextRange.Text
    {
        get =>
            // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
            // DO NOT ANY CODE IN THIS METHOD!
            TextRangeBase.GetText(this);

        set =>
            // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
            // DO NOT ANY CODE IN THIS METHOD!
            TextRangeBase.SetText(this, value);
    }

    string ITextRange.Xml =>
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.GetXml(this);

    int ITextRange.ChangeBlockLevel =>
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.GetChangeBlockLevel(this);

    //......................................................
    //
    //  Table Selection Properties
    //
    //......................................................

    bool ITextRange.IsTableCellRange =>
        // ATTENTION: This implementation *must* be pure redirect to TextRangeBase. Otherwise TextSelection extensibility is broken
        // DO NOT ANY CODE IN THIS METHOD!
        TextRangeBase.GetIsTableCellRange(this);


    event EventHandler ITextRange.Changed
    {
        add => Changed += value;

        remove => Changed -= value;
    }

    void ITextRange.FireChanged()
    {
        if (Changed != null) Changed(this, EventArgs.Empty);
    }


    bool ITextRange._IsTableCellRange
    {
        get => CheckFlags(Flags.IsTableCellRange);
        set => SetFlags(value, Flags.IsTableCellRange);
    }

    List<TextSegment> ITextRange._TextSegments
    {
        get => _textSegments;
        set => _textSegments = value;
    }

    int ITextRange._ChangeBlockLevel
    {
        get => ChangeBlockLevel;

        set => ChangeBlockLevel = value;
    }

    ChangeBlockUndoRecord ITextRange._ChangeBlockUndoRecord { get; set; }

    bool ITextRange._IsChanged
    {
        get => _IsChanged;

        set => _IsChanged = value;
    }

    uint ITextRange._ContentGeneration { get; set; }


    //......................................................
    //
    // Selection Building
    //
    //......................................................

    // This is behavior we want to eventually support:
    //
    // If textPointer is exactly at the edge of this TextRange (ie,
    // textPointer == this.Start or textPointer == this.End),
    // textPointer.LogicalDirection is used to determine whether or not
    // the TextPointer is contained.  If the LogicalDirection points to
    // content inside the TextRange, this method returns true.
    // Because of this rule, an empty TextRange will never contain
    // any TextPointer.
    public bool Contains(TextPointer textPointer)
    {
        return ((ITextRange)this).Contains(textPointer);
    }

    public void Select(TextPointer position1, TextPointer position2)
    {
        ((ITextRange)this).Select(position1, position2);
    }

    internal void SelectWord(TextPointer textPointer)
    {
        ((ITextRange)this).SelectWord(textPointer);
    }

    internal void SelectParagraph(ITextPointer position)
    {
        ((ITextRange)this).SelectParagraph(position);
    }

    //......................................................
    //
    // Plain Text Modification
    //
    //......................................................

    //......................................................
    //
    // Rich Text Formatting
    //
    //......................................................

    public void ApplyPropertyValue(DependencyProperty formattingProperty, object value)
    {
        ApplyPropertyValue(formattingProperty, value, /*applyToParagraphs*/false, PropertyValueAction.SetValue);
    }

    internal void ApplyPropertyValue(DependencyProperty formattingProperty, object value, bool applyToParagraphs)
    {
        ApplyPropertyValue(formattingProperty, value, applyToParagraphs, PropertyValueAction.SetValue);
    }

    internal void ApplyPropertyValue(DependencyProperty formattingProperty, object value, bool applyToParagraphs,
        PropertyValueAction propertyValueAction)
    {
        Invariant.Assert(HasConcreteTextContainer, "Can't apply property to non-TextContainer range!");

        ArgumentNullException.ThrowIfNull(formattingProperty);

        if (!TextSchema.IsCharacterProperty(formattingProperty) &&
            !TextSchema.IsParagraphProperty(formattingProperty))
            throw new ArgumentException(SR.Format(SR.TextEditorPropertyIsNotApplicableForTextFormatting,
                formattingProperty.Name));

        // Convert property value from a string to object if needed
        if (value is string && formattingProperty.PropertyType != typeof(string))
        {
            var typeConverter = TypeDescriptor.GetConverter(formattingProperty.PropertyType);
            Invariant.Assert(typeConverter != null);
            value = typeConverter.ConvertFromString((string)value);
        }

        // Check if the value is appropriate for the property
        if (!formattingProperty.IsValidValue(value) &&
            !(formattingProperty.PropertyType == typeof(Thickness) && value is Thickness))
            // We exclude checking thcickness values because we have special treatment for negative values
            // in TextRangeEdit.SetParagraphProperty - negative values mean: "leave the value as is".
            throw new ArgumentException(
                SR.Format(SR.TextEditorTypeOfParameterIsNotAppropriateForFormattingProperty,
                    value == null ? "null" : value.GetType().Name, formattingProperty.Name), nameof(value));

        // Check propertyValueAction validity
        if (propertyValueAction is not PropertyValueAction.SetValue and
            not PropertyValueAction.IncreaseByAbsoluteValue and
            not PropertyValueAction.DecreaseByAbsoluteValue and
            not PropertyValueAction.IncreaseByPercentageValue and
            not PropertyValueAction.DecreaseByPercentageValue)
            throw new ArgumentException(SR.TextRange_InvalidParameterValue, nameof(propertyValueAction));
        // Check if propertyValueAction is applicable to this property
        if (propertyValueAction != PropertyValueAction.SetValue &&
            !TextSchema.IsPropertyIncremental(formattingProperty))
            throw new ArgumentException(
                SR.Format(SR.TextRange_PropertyCannotBeIncrementedOrDecremented, formattingProperty.Name),
                nameof(propertyValueAction));

        ApplyPropertyToTextVirtual(formattingProperty, value, applyToParagraphs, propertyValueAction);
    }

    public void ClearAllProperties()
    {
        Invariant.Assert(HasConcreteTextContainer, "Can't clear properties in non-TextContainer range");

        ClearAllPropertiesVirtual();
    }

    public object GetPropertyValue(DependencyProperty formattingProperty)
    {
        ArgumentNullException.ThrowIfNull(formattingProperty);
        if (!TextSchema.IsCharacterProperty(formattingProperty) &&
            !TextSchema.IsParagraphProperty(formattingProperty))
            throw new ArgumentException(SR.Format(SR.TextEditorPropertyIsNotApplicableForTextFormatting,
                formattingProperty.Name));

        // Redirect to virtual implementation - to allow extensiblity on TextSelection level
        return ((ITextRange)this).GetPropertyValue(formattingProperty);
    }

    internal UIElement GetUIElementSelected()
    {
        return ((ITextRange)this).GetUIElementSelected();
    }

    //......................................................
    //
    //  Data Conversion Support
    //
    //......................................................

    public bool CanSave(string dataFormat)
    {
        return ((ITextRange)this).CanSave(dataFormat);
    }


    public bool CanLoad(string dataFormat)
    {
        return TextRangeBase.CanLoad(this, dataFormat);
    }

    public void Save(Stream stream, string dataFormat)
    {
        ((ITextRange)this).Save(stream, dataFormat);
    }

    public void Save(Stream stream, string dataFormat, bool preserveTextElements)
    {
        ((ITextRange)this).Save(stream, dataFormat, preserveTextElements);
    }

    public void Load(Stream stream, string dataFormat)
    {
        LoadVirtual(stream, dataFormat);
    }

    //......................................................
    //
    //  Image support
    //
    //......................................................

    // Implements smart insertion logic for embedded elements:
    // when inserted into an empty paragraph uses BlockUIContainer wrapper,
    // otherwise uses InlineUIContainer wrapper.
    internal void InsertEmbeddedUIElement(FrameworkElement embeddedElement)
    {
        Invariant.Assert(embeddedElement != null);

        InsertEmbeddedUIElementVirtual(embeddedElement);
    }

    // Inserts an image maintaining its size within a hard-coded predefined limit,
    // and keeping its aspect ratio. Uses a smart insertion logic - same
    // as in InsertEmbeddedUIElement method.
    // This method is called from Lexicon to insert the image.
    internal void InsertImage(Image image)
    {
        // The following code may change some of the properties of passed Image. 
        // So, we should really assert here that the image element is not parented by another tree
        // and all caller code should obey that contract.
        // However, for the time being this is an internal helper and only copy/paste code invokes this.
        // Note that this same comment applies to InsertEmbeddedUIElement() as well.

        var bitmapSource = (BitmapSource)image.Source;

        Invariant.Assert(bitmapSource != null);

        const double MaxImageHeight = 300.0;

        if (double.IsNaN(image.Height))
        {
            // Define image dimenstions maintaining its native aspect ratio,
            // but not bigger than a predefined maximum.
            if (bitmapSource.PixelHeight < MaxImageHeight)
                image.Height = bitmapSource.PixelHeight;
            else
                image.Height = MaxImageHeight;
        }

        if (double.IsNaN(image.Width))
        {
            // Define image dimenstions maintaining its native aspect ratio,
            // but not bigger than a predefined maximum.
            if (bitmapSource.PixelHeight < MaxImageHeight)
                image.Width = bitmapSource.PixelWidth;
            else
                image.Width = MaxImageHeight / bitmapSource.PixelHeight * bitmapSource.PixelWidth;
        }

        InsertEmbeddedUIElement(image);
    }

    //......................................................
    //
    //  Range Serialization
    //
    //......................................................

    // Worker for Xml property setter; enables extensibility for TextSelection
    internal virtual void SetXmlVirtual(TextElement fragment)
    {
        if (!IsTableCellRange) TextRangeSerialization.PasteXml(this, fragment);
    }

    // Worker for Load public method; enables extensibility for TextSelection
    internal virtual void LoadVirtual(Stream stream, string dataFormat)
    {
        TextRangeBase.Load(this, stream, dataFormat);
    }

    //......................................................
    //
    //  Table Editing
    //
    //......................................................

    internal Table InsertTable(int rowCount, int columnCount)
    {
        Invariant.Assert(HasConcreteTextContainer, "InsertTable: TextRange must belong to non-abstract TextContainer");

        return InsertTableVirtual(rowCount, columnCount);
    }

    internal TextRange InsertRows(int rowCount)
    {
        Invariant.Assert(HasConcreteTextContainer, "InsertRows: TextRange must belong to non-abstract TextContainer");

        return InsertRowsVirtual(rowCount);
    }

    internal bool DeleteRows()
    {
        Invariant.Assert(HasConcreteTextContainer, "DeleteRows: TextRange must belong to non-abstract TextContainer");

        return DeleteRowsVirtual();
    }

    internal TextRange InsertColumns(int columnCount)
    {
        Invariant.Assert(HasConcreteTextContainer,
            "InsertColumns: TextRange must belong to non-abstract TextContainer");

        return InsertColumnsVirtual(columnCount);
    }

    internal bool DeleteColumns()
    {
        Invariant.Assert(HasConcreteTextContainer,
            "DeleteColumns: TextRange must belong to non-abstract TextContainer");

        return DeleteColumnsVirtual();
    }

    internal TextRange MergeCells()
    {
        Invariant.Assert(HasConcreteTextContainer, "MergeCells: TextRange must belong to non-abstract TextContainer");

        return MergeCellsVirtual();
    }

    internal TextRange SplitCell(int splitCountHorizontal, int splitCountVertical)
    {
        Invariant.Assert(HasConcreteTextContainer, "SplitCells: TextRange must belong to non-abstract TextContainer");

        return SplitCellVirtual(splitCountHorizontal, splitCountVertical);
    }


    public event EventHandler Changed;


    //......................................................
    //
    // Change Notifications
    //
    //......................................................

    internal void BeginChange()
    {
        ((ITextRange)this).BeginChange();
    }

    internal void EndChange()
    {
        ((ITextRange)this).EndChange();
    }

    internal IDisposable DeclareChangeBlock()
    {
        return ((ITextRange)this).DeclareChangeBlock();
    }

    internal IDisposable DeclareChangeBlock(bool disableScroll)
    {
        return ((ITextRange)this).DeclareChangeBlock(disableScroll);
    }


    //......................................................
    //
    //  Formatting
    //
    //......................................................

    // Worker for AppendEmbeddedElement; enabled extensibility for TextSelection
    internal virtual void InsertEmbeddedUIElementVirtual(FrameworkElement embeddedElement)
    {
        Invariant.Assert(HasConcreteTextContainer, "Can't insert embedded object to non-TextContainer range!");
        Invariant.Assert(embeddedElement != null);

        TextRangeBase.BeginChange(this);
        try
        {
            // Delete existing selected content
            Text = string.Empty;

            // Calling EnsureInsertionPosition has the effect of inserting a paragraph 
            // before insert the embedded UIElement at BlockUIContainer or InlineUIConatiner.
            var startPosition = TextRangeEditTables.EnsureInsertionPosition(Start);

            // Choose what wrapper to use - BlockUIContainer or InlineUIContainer -
            // depending on the current paragraph emptiness
            var paragraph = startPosition.Paragraph;

            if (paragraph != null)
            {
                if (Paragraph.HasNoTextContent(paragraph))
                {
                    // Use BlockUIContainer as a replacement of the current paragraph
                    BlockUIContainer blockUIContainer = new(embeddedElement)
                    {
                        // Translate embedded element's horizontal alignment property to the BlockUIContainer's text alignment
                        TextAlignment =
                            TextRangeEdit.GetTextAlignmentFromHorizontalAlignment(embeddedElement.HorizontalAlignment)
                    };

                    // Replace paragraph with BlockUIContainer
                    paragraph.SiblingBlocks.InsertAfter(paragraph, blockUIContainer);
                    paragraph.SiblingBlocks.Remove(paragraph);
                    Select(blockUIContainer.ContentStart, blockUIContainer.ContentEnd);
                }
                else
                {
                    // Use InlineUIContainer
                    InlineUIContainer inlineUIContainer = new(embeddedElement);
                    var insertionPosition = TextRangeEdit.SplitFormattingElements(Start, /*keepEmptyFormatting:*/false);
                    insertionPosition.InsertTextElement(inlineUIContainer);
                    Select(inlineUIContainer.ElementStart, inlineUIContainer.ElementEnd);
                }
            }
        }
        finally
        {
            TextRangeBase.EndChange(this);
        }
    }

    // Worker for ApplyProperty; enables extensibility for TextSelection
    internal virtual void ApplyPropertyToTextVirtual(DependencyProperty formattingProperty, object value,
        bool applyToParagraphs, PropertyValueAction propertyValueAction)
    {
        TextRangeBase.BeginChange(this);
        try
        {
            for (var i = 0; i < _textSegments.Count; i++)
            {
                var textSegment = _textSegments[i];

                if (formattingProperty == FrameworkElement.FlowDirectionProperty)
                {
                    // FlowDirection is an overlapping inheritable property that needs special handling. 
                    // We apply it as a paragraph property when:
                    //  1. applyToParagraphs = true or
                    //  2. range is empty or
                    //  3. range crossed paragraph boundary
                    // Otherwise, apply as inline property.
                    if (applyToParagraphs || IsEmpty || TextRangeBase.IsParagraphBoundaryCrossed(this))
                        TextRangeEdit.SetParagraphProperty((TextPointer)textSegment.Start, (TextPointer)textSegment.End,
                            formattingProperty, value, propertyValueAction);
                    else
                        TextRangeEdit.SetInlineProperty((TextPointer)textSegment.Start, (TextPointer)textSegment.End,
                            formattingProperty, value, propertyValueAction);
                }
                else if (TextSchema.IsCharacterProperty(formattingProperty))
                {
                    TextRangeEdit.SetInlineProperty((TextPointer)textSegment.Start, (TextPointer)textSegment.End,
                        formattingProperty, value, propertyValueAction);
                }
                else if (TextSchema.IsParagraphProperty(formattingProperty))
                {
                    // We must check for paragraph properties after character ones,
                    // to account for overlapping inheritable properties.

                    // Thinkness properties (Margin, Padding, BorderThickness) have special treatment
                    // in SetParagraphProperty method: it swaps Left and Right values for paragraphs
                    // with RightToLeft flow direction. So we need to set them appropriatly -
                    // depending on the FlowDirection of the first paragraph.
                    if (formattingProperty.PropertyType == typeof(Thickness) &&
                        (FlowDirection)textSegment.Start.GetValue(Paragraph.FlowDirectionProperty) ==
                        FlowDirection.RightToLeft)
                        value = new Thickness(
                            ((Thickness)value).Right, ((Thickness)value).Top, ((Thickness)value).Left,
                            ((Thickness)value).Bottom);
                    TextRangeEdit.SetParagraphProperty((TextPointer)textSegment.Start, (TextPointer)textSegment.End,
                        formattingProperty, value, propertyValueAction);
                }
            }
        }
        finally
        {
            TextRangeBase.EndChange(this);
        }
    }

    // Worker for ClearAllProperties method; enables extensibility for TextSelection
    internal virtual void ClearAllPropertiesVirtual()
    {
        TextRangeBase.BeginChange(this);
        try
        {
            // Clear all inline formattings
            TextRangeEdit.CharacterResetFormatting(Start, End);
        }
        finally
        {
            TextRangeBase.EndChange(this);
        }
    }


    // Worker for InsertTable; enables extensibility for TextSelection
    internal virtual Table InsertTableVirtual(int rowCount, int columnCount)
    {
        TextRangeBase.BeginChange(this);
        try
        {
            return TextRangeEditTables.InsertTable(End, rowCount, columnCount);
        }
        finally
        {
            TextRangeBase.EndChange(this);
        }
    }

    // Worker for InsertRows; enables extensibility for TextSelection
    internal virtual TextRange InsertRowsVirtual(int rowCount)
    {
        TextRangeBase.BeginChange(this);
        try
        {
            return TextRangeEditTables.InsertRows(this, rowCount);
        }
        finally
        {
            TextRangeBase.EndChange(this);
        }
    }

    // Worker for DeleteRows; enables extensibility for TextSelection
    internal virtual bool DeleteRowsVirtual()
    {
        TextRangeBase.BeginChange(this);
        try
        {
            return TextRangeEditTables.DeleteRows(this);
        }
        finally
        {
            TextRangeBase.EndChange(this);
        }
    }

    // Worker for InsertColumns; enables extensibility for TextSelection
    internal virtual TextRange InsertColumnsVirtual(int columnCount)
    {
        TextRangeBase.BeginChange(this);
        try
        {
            return TextRangeEditTables.InsertColumns(this, columnCount);
        }
        finally
        {
            TextRangeBase.EndChange(this);
        }
    }

    // Worker for DeleteColumns; enables extensibility for TextSelection
    internal virtual bool DeleteColumnsVirtual()
    {
        TextRangeBase.BeginChange(this);
        try
        {
            return TextRangeEditTables.DeleteColumns(this);
        }
        finally
        {
            TextRangeBase.EndChange(this);
        }
    }

    // Worker for MergeCells; enables extensibility for TextSelection
    internal virtual TextRange MergeCellsVirtual()
    {
        TextRangeBase.BeginChange(this);
        try
        {
            return TextRangeEditTables.MergeCells(this);
        }
        finally
        {
            TextRangeBase.EndChange(this);
        }
    }

    // Worker for SplitCells; enables extensibility for TextSelection
    internal virtual TextRange SplitCellVirtual(int splitCountHorizontal, int splitCountVertical)
    {
        TextRangeBase.BeginChange(this);
        try
        {
            return TextRangeEditTables.SplitCell(this, splitCountHorizontal, splitCountVertical);
        }
        finally
        {
            TextRangeBase.EndChange(this);
        }
    }


    // Sets boolean state.
    private void SetFlags(bool value, Flags flags)
    {
        _flags = value ? _flags | flags : _flags & ~flags;
    }

    // Reads boolean state.
    private bool CheckFlags(Flags flags)
    {
        return (_flags & flags) == flags;
    }


    private class ChangeBlock : IDisposable
    {
        private readonly bool _disableScroll;

        private readonly ITextRange _range;

        internal ChangeBlock(ITextRange range, bool disableScroll)
        {
            _range = range;
            _disableScroll = disableScroll;
            _range.BeginChange();
        }

        void IDisposable.Dispose()
        {
            _range.EndChange(_disableScroll, false /* skipEvents */);
            GC.SuppressFinalize(this);
        }
    }

    // Booleans for the _flags field.
    [Flags]
    private enum Flags
    {
        // True if normalization should ignore text normalization (surrogates, combining marks, etc).
        // Used for fine-grained control by IMEs.
        IgnoreTextUnitBoundaries = 0x1,

        // True if a Changed event is pending.
        IsChanged = 0x2,

        // True if this range covers a TableCell.
        IsTableCellRange = 0x4
    }
}