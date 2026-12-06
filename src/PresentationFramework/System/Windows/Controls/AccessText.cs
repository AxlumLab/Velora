// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Xml;
using MS.Internal;

namespace System.Windows.Controls;

[ContentProperty("Text")]
public class AccessText : FrameworkElement, IAddChild
{
    private const char _accessKeyMarker = '_';


    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            "Text",
            typeof(string),
            typeof(AccessText),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnTextChanged));


    public static readonly DependencyProperty FontFamilyProperty =
        TextElement.FontFamilyProperty.AddOwner(typeof(AccessText));

    public static readonly DependencyProperty FontStyleProperty =
        TextElement.FontStyleProperty.AddOwner(typeof(AccessText));

    public static readonly DependencyProperty FontWeightProperty =
        TextElement.FontWeightProperty.AddOwner(typeof(AccessText));

    public static readonly DependencyProperty FontStretchProperty =
        TextElement.FontStretchProperty.AddOwner(typeof(AccessText));

    public static readonly DependencyProperty FontSizeProperty =
        TextElement.FontSizeProperty.AddOwner(typeof(AccessText));

    public static readonly DependencyProperty ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner(typeof(AccessText));

    public static readonly DependencyProperty BackgroundProperty =
        TextElement.BackgroundProperty.AddOwner(
            typeof(AccessText),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender,
                OnPropertyChanged));

    public static readonly DependencyProperty TextDecorationsProperty =
        Inline.TextDecorationsProperty.AddOwner(
            typeof(AccessText),
            new FrameworkPropertyMetadata(
                new FreezableDefaultValueFactory(TextDecorationCollection.Empty),
                FrameworkPropertyMetadataOptions.AffectsRender,
                OnPropertyChanged));

    public static readonly DependencyProperty TextEffectsProperty =
        TextElement.TextEffectsProperty.AddOwner(
            typeof(AccessText),
            new FrameworkPropertyMetadata(
                new FreezableDefaultValueFactory(TextEffectCollection.Empty),
                FrameworkPropertyMetadataOptions.AffectsRender,
                OnPropertyChanged));

    public static readonly DependencyProperty LineHeightProperty =
        Block.LineHeightProperty.AddOwner(typeof(AccessText));

    public static readonly DependencyProperty LineStackingStrategyProperty =
        Block.LineStackingStrategyProperty.AddOwner(typeof(AccessText));

    public static readonly DependencyProperty TextAlignmentProperty =
        Block.TextAlignmentProperty.AddOwner(typeof(AccessText));

    public static readonly DependencyProperty TextTrimmingProperty =
        TextBlock.TextTrimmingProperty.AddOwner(
            typeof(AccessText),
            new FrameworkPropertyMetadata(
                TextTrimming.None,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnPropertyChanged));

    public static readonly DependencyProperty TextWrappingProperty =
        TextBlock.TextWrappingProperty.AddOwner(
            typeof(AccessText),
            new FrameworkPropertyMetadata(
                TextWrapping.NoWrap,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnPropertyChanged));

    public static readonly DependencyProperty BaselineOffsetProperty =
        TextBlock.BaselineOffsetProperty.AddOwner(typeof(AccessText), new FrameworkPropertyMetadata(OnPropertyChanged));

    private static Style _accessKeyStyle;

    private static readonly UncommonField<bool> HasCustomSerializationStorage = new();

    private Run _accessKey;

    private bool _accessKeyLocated;

    private string _currentlyRegistered;

    private TextBlock _textBlock;


    private TextContainer _textContainer;


    protected internal override IEnumerator LogicalChildren =>
        new RangeContentEnumerator(TextContainer.Start, TextContainer.End);


    public char AccessKey =>
        // future note: AccessKey should be string type to support char pairs like surrogate symbols and marked letters (two unicode chars)
        _accessKey != null && _accessKey.Text.Length > 0 ? _accessKey.Text[0] : (char)0;

    [DefaultValue("")]
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    [Localizability(
        LocalizationCategory.Font,
        Modifiability = Modifiability.Unmodifiable
    )]
    public FontFamily FontFamily
    {
        get => (FontFamily)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    public FontStyle FontStyle
    {
        get => (FontStyle)GetValue(FontStyleProperty);
        set => SetValue(FontStyleProperty, value);
    }

    public FontWeight FontWeight
    {
        get => (FontWeight)GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }

    public FontStretch FontStretch
    {
        get => (FontStretch)GetValue(FontStretchProperty);
        set => SetValue(FontStretchProperty, value);
    }

    [TypeConverter(typeof(FontSizeConverter))]
    [Localizability(LocalizationCategory.None)]
    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public TextDecorationCollection TextDecorations
    {
        get => (TextDecorationCollection)GetValue(TextDecorationsProperty);
        set => SetValue(TextDecorationsProperty, value);
    }

    public TextEffectCollection TextEffects
    {
        get => (TextEffectCollection)GetValue(TextEffectsProperty);
        set => SetValue(TextEffectsProperty, value);
    }

    [TypeConverter(typeof(LengthConverter))]
    public double LineHeight
    {
        get => (double)GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    public LineStackingStrategy LineStackingStrategy
    {
        get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty);
        set => SetValue(LineStackingStrategyProperty, value);
    }

    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    public TextTrimming TextTrimming
    {
        get => (TextTrimming)GetValue(TextTrimmingProperty);
        set => SetValue(TextTrimmingProperty, value);
    }

    public TextWrapping TextWrapping
    {
        get => (TextWrapping)GetValue(TextWrappingProperty);
        set => SetValue(TextWrappingProperty, value);
    }

    public double BaselineOffset
    {
        get => (double)GetValue(BaselineOffsetProperty);
        set => SetValue(BaselineOffsetProperty, value);
    }


    internal TextBlock TextBlock
    {
        get
        {
            if (_textBlock == null)
                CreateTextBlock();
            return _textBlock;
        }
    }


    internal static char AccessKeyMarker => _accessKeyMarker;


    private TextContainer TextContainer
    {
        get
        {
            if (_textContainer == null)
                CreateTextBlock();
            return _textContainer;
        }
    }

    protected override int VisualChildrenCount => 1;

    private static Style AccessKeyStyle
    {
        get
        {
            if (_accessKeyStyle == null)
            {
                Style accessKeyStyle = new(typeof(Run));
                Trigger trigger = new()
                {
                    Property = KeyboardNavigation.ShowKeyboardCuesProperty,
                    Value = true
                };
                trigger.Setters.Add(new Setter(TextDecorationsProperty, Windows.TextDecorations.Underline));
                accessKeyStyle.Triggers.Add(trigger);
                accessKeyStyle.Seal();
                _accessKeyStyle = accessKeyStyle;
            }

            return _accessKeyStyle;
        }
    }


    void IAddChild.AddChild(object value)
    {
        ((IAddChild)TextBlock).AddChild(value);
    }

    void IAddChild.AddText(string text)
    {
        ((IAddChild)TextBlock).AddText(text);
    }


    protected sealed override Size MeasureOverride(Size constraint)
    {
        TextBlock.Measure(constraint);
        return TextBlock.DesiredSize;
    }

    protected sealed override Size ArrangeOverride(Size arrangeSize)
    {
        TextBlock.Arrange(new Rect(arrangeSize));
        return arrangeSize;
    }


    internal static bool HasCustomSerialization(object o)
    {
        return o is Run accessKey && HasCustomSerializationStorage.GetValue(accessKey);
    }

    private static void OnPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((AccessText)d).TextBlock.SetValue(e.Property, e.NewValue);
    }

    private void CreateTextBlock()
    {
        _textContainer = new TextContainer(this, false /* plainTextOnly */);
        _textBlock = new TextBlock();
        AddVisualChild(_textBlock);
        _textBlock.IsContentPresenterContainer = true;
        _textBlock.SetTextContainer(_textContainer);
        InitializeTextContainerListener();
    }

    protected override Visual GetVisualChild(int index)
    {
        if (index != 0) throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
        return TextBlock;
    }

    // Provides custom serialization for this element
    internal static void SerializeCustom(XmlWriter xmlWriter, object o)
    {
        if (o is Run inlineScope) xmlWriter.WriteString(AccessKeyMarker + inlineScope.Text);
    }

    private void UpdateAccessKey()
    {
        TextPointer navigator = new(TextContainer.Start);

        while (!_accessKeyLocated && navigator.CompareTo(TextContainer.End) < 0)
        {
            var symbolType = navigator.GetPointerContext(LogicalDirection.Forward);
            switch (symbolType)
            {
                case TextPointerContext.Text:
                    var text = navigator.GetTextInRun(LogicalDirection.Forward);
                    var index = FindAccessKeyMarker(text);
                    if (index != -1 && index < text.Length - 1)
                    {
                        var keyText = StringInfo.GetNextTextElement(text, index + 1);
                        var keyEnd = navigator.GetPositionAtOffset(index + 1 + keyText.Length);

                        _accessKey = new Run(keyText)
                        {
                            Style = AccessKeyStyle
                        };

                        RegisterAccessKey();

                        HasCustomSerializationStorage.SetValue(_accessKey, true);
                        _accessKeyLocated = true;

                        UninitializeTextContainerListener();

                        TextContainer.BeginChange();
                        try
                        {
                            TextPointer underlineStart = new(navigator, index);
                            TextRangeEdit.DeleteInlineContent(underlineStart, keyEnd);
                            _accessKey.RepositionWithContent(underlineStart);
                        }
                        finally
                        {
                            TextContainer.EndChange();
                            InitializeTextContainerListener();
                        }
                    }

                    break;
            }

            navigator.MoveToNextContextPosition(LogicalDirection.Forward);
        }

        // Convert double _ to single _
        navigator = new TextPointer(TextContainer.Start);
        var accessKeyMarker = AccessKeyMarker.ToString();
        var doubleAccessKeyMarker = accessKeyMarker + accessKeyMarker;
        while (navigator.CompareTo(TextContainer.End) < 0)
        {
            var symbolType = navigator.GetPointerContext(LogicalDirection.Forward);
            switch (symbolType)
            {
                case TextPointerContext.Text:
                    var text = navigator.GetTextInRun(LogicalDirection.Forward);
                    var nexText = text.Replace(doubleAccessKeyMarker, accessKeyMarker);
                    if (text != nexText)
                    {
                        TextPointer keyStart = new(navigator, 0);
                        TextPointer keyEnd = new(navigator, text.Length);

                        UninitializeTextContainerListener();
                        TextContainer.BeginChange();
                        try
                        {
                            keyEnd.InsertTextInRun(nexText);
                            TextRangeEdit.DeleteInlineContent(keyStart, keyEnd);
                        }
                        finally
                        {
                            TextContainer.EndChange();
                            InitializeTextContainerListener();
                        }
                    }

                    break;
            }

            navigator.MoveToNextContextPosition(LogicalDirection.Forward);
        }
    }

    // Returns the index of _ marker.
    // _ can be escaped by double _
    private static int FindAccessKeyMarker(string text)
    {
        var lenght = text.Length;
        var startIndex = 0;
        while (startIndex < lenght)
        {
            var index = text.IndexOf(AccessKeyMarker, startIndex);
            if (index == -1)
                return -1;
            // If next char exist and different from _
            if (index + 1 < lenght && text[index + 1] != AccessKeyMarker)
                return index;
            startIndex = index + 2;
        }

        return -1;
    }

    internal static string RemoveAccessKeyMarker(string text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            var accessKeyMarker = AccessKeyMarker.ToString();
            var doubleAccessKeyMarker = accessKeyMarker + accessKeyMarker;
            var index = FindAccessKeyMarker(text);
            if (index >= 0 && index < text.Length - 1)
                text = text.Remove(index, 1);
            // Replace double _ with single _
            text = text.Replace(doubleAccessKeyMarker, accessKeyMarker);
        }

        return text;
    }

    private void RegisterAccessKey()
    {
        if (_currentlyRegistered != null)
        {
            AccessKeyManager.Unregister(_currentlyRegistered, this);
            _currentlyRegistered = null;
        }

        var key = _accessKey.Text;
        if (!string.IsNullOrEmpty(key))
        {
            AccessKeyManager.Register(key, this);
            _currentlyRegistered = key;
        }
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((AccessText)d).UpdateText((string)e.NewValue);
    }

    private void UpdateText(string text)
    {
        text ??= string.Empty;

        _accessKeyLocated = false;
        _accessKey = null;
        TextContainer.BeginChange();
        try
        {
            TextContainer.DeleteContentInternal(TextContainer.Start, TextContainer.End);
            var run = Inline.CreateImplicitRun(this);
            TextContainer.End.InsertTextElement(run);
            run.Text = text;
        }
        finally
        {
            TextContainer.EndChange();
        }
    }

    private void InitializeTextContainerListener()
    {
        TextContainer.Changed += OnTextContainerChanged;
    }

    private void UninitializeTextContainerListener()
    {
        TextContainer.Changed -= OnTextContainerChanged;
    }

    private void OnTextContainerChanged(object sender, TextContainerChangedEventArgs args)
    {
        // Skip changes that only affect properties.
        if (args.HasContentAddedOrRemoved) UpdateAccessKey();
    }
}