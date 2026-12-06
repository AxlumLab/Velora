// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Automation Identifiers for Text pattern

using System.Runtime.InteropServices;
using MS.Internal.Automation;

namespace System.Windows.Automation;

[Flags]
[ComVisible(true)]
[Guid("3d9e3d8f-bfb0-484f-84ab-93ff4280cbc4")]
#if NO_INTERNAL_COMPILE_BUG1080665
internal enum SupportedTextSelection
#else
public enum SupportedTextSelection
#endif
{
    None = 0,
    Single = 1,
    Multiple = 2
}

#if INTERNAL_COMPILE
internal static class TextPatternIdentifiers
#else
public static class TextPatternIdentifiers
#endif
{
    public static readonly object MixedAttributeValue = UiaCoreTypesApi.UiaGetReservedMixedAttributeValue();


    // IMPORTANT: if you add or remove AutomationTextAttributes be sure to make the corresponding changes in 
    // AutomationComInteropProvider.cs' AutomationConstants struct and AutomationComInteropProvider.InitializeConstants.

    public static readonly AutomationTextAttribute AnimationStyleAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.AnimationStyle,
            "TextPatternIdentifiers.AnimationStyleAttribute");

    public static readonly AutomationTextAttribute BackgroundColorAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.BackgroundColor,
            "TextPatternIdentifiers.BackgroundColorAttribute");

    public static readonly AutomationTextAttribute BulletStyleAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.BulletStyle,
            "TextPatternIdentifiers.BulletStyleAttribute");

    public static readonly AutomationTextAttribute CapStyleAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.CapStyle,
            "TextPatternIdentifiers.CapStyleAttribute");

    public static readonly AutomationTextAttribute CultureAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.Culture,
            "TextPatternIdentifiers.CultureAttribute");

    public static readonly AutomationTextAttribute FontNameAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.FontName,
            "TextPatternIdentifiers.FontNameAttribute");

    public static readonly AutomationTextAttribute FontSizeAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.FontSize,
            "TextPatternIdentifiers.FontSizeAttribute");

    public static readonly AutomationTextAttribute FontWeightAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.FontWeight,
            "TextPatternIdentifiers.FontWeightAttribute");

    public static readonly AutomationTextAttribute ForegroundColorAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.ForegroundColor,
            "TextPatternIdentifiers.ForegroundColorAttribute");

    public static readonly AutomationTextAttribute HorizontalTextAlignmentAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.HorizontalTextAlignment,
            "TextPatternIdentifiers.HorizontalTextAlignmentAttribute");

    public static readonly AutomationTextAttribute IndentationFirstLineAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.IndentationFirstLine,
            "TextPatternIdentifiers.IndentationFirstLineAttribute");

    public static readonly AutomationTextAttribute IndentationLeadingAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.IndentationLeading,
            "TextPatternIdentifiers.IndentationLeadingAttribute");

    public static readonly AutomationTextAttribute IndentationTrailingAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.IndentationTrailing,
            "TextPatternIdentifiers.IndentationTrailingAttribute");

    public static readonly AutomationTextAttribute IsHiddenAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.IsHidden,
            "TextPatternIdentifiers.IsHiddenAttribute");

    public static readonly AutomationTextAttribute IsItalicAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.IsItalic,
            "TextPatternIdentifiers.IsItalicAttribute");

    public static readonly AutomationTextAttribute IsReadOnlyAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.IsReadOnly,
            "TextPatternIdentifiers.IsReadOnlyAttribute");

    public static readonly AutomationTextAttribute IsSubscriptAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.IsSubscript,
            "TextPatternIdentifiers.IsSubscriptAttribute");

    public static readonly AutomationTextAttribute IsSuperscriptAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.IsSuperscript,
            "TextPatternIdentifiers.IsSuperscriptAttribute");

    public static readonly AutomationTextAttribute MarginBottomAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.MarginBottom,
            "TextPatternIdentifiers.MarginBottomAttribute");

    public static readonly AutomationTextAttribute MarginLeadingAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.MarginLeading,
            "TextPatternIdentifiers.MarginLeadingAttribute");

    public static readonly AutomationTextAttribute MarginTopAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.MarginTop,
            "TextPatternIdentifiers.MarginTopAttribute");

    public static readonly AutomationTextAttribute MarginTrailingAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.MarginTrailing,
            "TextPatternIdentifiers.MarginTrailingAttribute");

    public static readonly AutomationTextAttribute OutlineStylesAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.OutlineStyles,
            "TextPatternIdentifiers.OutlineStylesAttribute");

    public static readonly AutomationTextAttribute OverlineColorAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.OverlineColor,
            "TextPatternIdentifiers.OverlineColorAttribute");

    public static readonly AutomationTextAttribute OverlineStyleAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.OverlineStyle,
            "TextPatternIdentifiers.OverlineStyleAttribute");

    public static readonly AutomationTextAttribute StrikethroughColorAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.StrikethroughColor,
            "TextPatternIdentifiers.StrikethroughColorAttribute");

    public static readonly AutomationTextAttribute StrikethroughStyleAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.StrikethroughStyle,
            "TextPatternIdentifiers.StrikethroughStyleAttribute");

    public static readonly AutomationTextAttribute TabsAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.Tabs,
            "TextPatternIdentifiers.TabsAttribute");

    public static readonly AutomationTextAttribute TextFlowDirectionsAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.TextFlowDirections,
            "TextPatternIdentifiers.TextFlowDirectionsAttribute");

    public static readonly AutomationTextAttribute UnderlineColorAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.UnderlineColor,
            "TextPatternIdentifiers.UnderlineColorAttribute");

    public static readonly AutomationTextAttribute UnderlineStyleAttribute =
        AutomationTextAttribute.Register(AutomationIdentifierConstants.TextAttributes.UnderlineStyle,
            "TextPatternIdentifiers.UnderlineStyleAttribute");


    public static readonly AutomationPattern Pattern =
        AutomationPattern.Register(AutomationIdentifierConstants.Patterns.Text, "TextPatternIdentifiers.Pattern");


    public static readonly AutomationEvent TextSelectionChangedEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.Text_TextSelectionChanged,
            "TextPatternIdentifiers.TextSelectionChangedEvent");


    public static readonly AutomationEvent TextChangedEvent =
        AutomationEvent.Register(AutomationIdentifierConstants.Events.Text_TextChanged,
            "TextPatternIdentifiers.TextChangedEvent");
}