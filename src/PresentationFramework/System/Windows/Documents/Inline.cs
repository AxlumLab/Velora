// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Inline element. 
//

using MS.Internal;

namespace System.Windows.Documents;

[TextElementEditingBehaviorAttribute(IsMergeable = true, IsTypographicOnly = true)]
public abstract class Inline : TextElement
{
    public static readonly DependencyProperty BaselineAlignmentProperty =
        DependencyProperty.Register(
            "BaselineAlignment",
            typeof(BaselineAlignment),
            typeof(Inline),
            new FrameworkPropertyMetadata(
                BaselineAlignment.Baseline,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure),
            IsValidBaselineAlignment);

    public static readonly DependencyProperty TextDecorationsProperty =
        DependencyProperty.Register(
            "TextDecorations",
            typeof(TextDecorationCollection),
            typeof(Inline),
            new FrameworkPropertyMetadata(
                new FreezableDefaultValueFactory(TextDecorationCollection.Empty),
                FrameworkPropertyMetadataOptions.AffectsRender
            ));

    public static readonly DependencyProperty FlowDirectionProperty =
        FrameworkElement.FlowDirectionProperty.AddOwner(typeof(Inline));

    public InlineCollection SiblingInlines
    {
        get
        {
            if (Parent == null) return null;

            return new InlineCollection(this, /*isOwnerParent*/false);
        }
    }

    public Inline NextInline => NextElement as Inline;

    public Inline PreviousInline => PreviousElement as Inline;

    public BaselineAlignment BaselineAlignment
    {
        get => (BaselineAlignment)GetValue(BaselineAlignmentProperty);
        set => SetValue(BaselineAlignmentProperty, value);
    }

    public TextDecorationCollection TextDecorations
    {
        get => (TextDecorationCollection)GetValue(TextDecorationsProperty);
        set => SetValue(TextDecorationsProperty, value);
    }

    public FlowDirection FlowDirection
    {
        get => (FlowDirection)GetValue(FlowDirectionProperty);
        set => SetValue(FlowDirectionProperty, value);
    }


    internal static Run CreateImplicitRun(DependencyObject parent)
    {
        return new Run();
    }

    internal static InlineUIContainer CreateImplicitInlineUIContainer(DependencyObject parent)
    {
        return new InlineUIContainer();
    }


    private static bool IsValidBaselineAlignment(object o)
    {
        var value = (BaselineAlignment)o;
        return value is BaselineAlignment.Baseline
            or BaselineAlignment.Bottom
            or BaselineAlignment.Center
            or BaselineAlignment.Subscript
            or BaselineAlignment.Superscript
            or BaselineAlignment.TextBottom
            or BaselineAlignment.TextTop
            or BaselineAlignment.Top;
    }
}