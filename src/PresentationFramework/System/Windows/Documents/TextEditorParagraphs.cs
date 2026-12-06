// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;
using MS.Internal.Commands;

// CommandHelpers

//
// Description: A component of TextEditor supporting paragraph formating commands
//

namespace System.Windows.Documents;

internal static class TextEditorParagraphs
{
    private const string KeyAlignCenter = "Ctrl+E";
    private const string KeyAlignJustify = "Ctrl+J";
    private const string KeyAlignLeft = "Ctrl+L";
    private const string KeyAlignRight = "Ctrl+R";
    private const string KeyApplyDoubleSpace = "Ctrl+2";
    private const string KeyApplyOneAndAHalfSpace = "Ctrl+5";
    private const string KeyApplySingleSpace = "Ctrl+1";


    // Registers all text editing command handlers for a given control type
    internal static void _RegisterClassHandlers(Type controlType, bool acceptsRichContent, bool registerEventListeners)
    {
        CanExecuteRoutedEventHandler onQueryStatusNYI = OnQueryStatusNYI;


        if (acceptsRichContent)
        {
            // Editing Commands: Paragraph Editing
            CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.AlignLeft, OnAlignLeft, onQueryStatusNYI,
                KeyGesture.CreateFromResourceStrings(KeyAlignLeft, nameof(SR.KeyAlignLeftDisplayString)));
            CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.AlignCenter, OnAlignCenter,
                onQueryStatusNYI,
                KeyGesture.CreateFromResourceStrings(KeyAlignCenter, nameof(SR.KeyAlignCenterDisplayString)));
            CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.AlignRight, OnAlignRight,
                onQueryStatusNYI,
                KeyGesture.CreateFromResourceStrings(KeyAlignRight, nameof(SR.KeyAlignRightDisplayString)));
            CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.AlignJustify, OnAlignJustify,
                onQueryStatusNYI,
                KeyGesture.CreateFromResourceStrings(KeyAlignJustify, nameof(SR.KeyAlignJustifyDisplayString)));
            CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ApplySingleSpace, OnApplySingleSpace,
                onQueryStatusNYI,
                KeyGesture.CreateFromResourceStrings(KeyApplySingleSpace, nameof(SR.KeyApplySingleSpaceDisplayString)));
            CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ApplyOneAndAHalfSpace,
                OnApplyOneAndAHalfSpace, onQueryStatusNYI,
                KeyGesture.CreateFromResourceStrings(KeyApplyOneAndAHalfSpace,
                    nameof(SR.KeyApplyOneAndAHalfSpaceDisplayString)));
            CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ApplyDoubleSpace, OnApplyDoubleSpace,
                onQueryStatusNYI,
                KeyGesture.CreateFromResourceStrings(KeyApplyDoubleSpace, nameof(SR.KeyApplyDoubleSpaceDisplayString)));
        }

        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ApplyParagraphFlowDirectionLTR,
            OnApplyParagraphFlowDirectionLTR, onQueryStatusNYI);
        CommandHelpers.RegisterCommandHandler(controlType, EditingCommands.ApplyParagraphFlowDirectionRTL,
            OnApplyParagraphFlowDirectionRTL, onQueryStatusNYI);
    }


    private static void OnAlignLeft(object sender, ExecutedRoutedEventArgs e)
    {
        var This = TextEditor._GetTextEditor(sender);

        if (This == null) return;

        TextEditorCharacters._OnApplyProperty(This, Block.TextAlignmentProperty,
            TextAlignment.Left, /*applyToParagraphs*/true);
    }

    private static void OnAlignCenter(object sender, ExecutedRoutedEventArgs e)
    {
        var This = TextEditor._GetTextEditor(sender);

        if (This == null) return;

        TextEditorCharacters._OnApplyProperty(This, Block.TextAlignmentProperty,
            TextAlignment.Center, /*applyToParagraphs*/true);
    }

    private static void OnAlignRight(object sender, ExecutedRoutedEventArgs e)
    {
        var This = TextEditor._GetTextEditor(sender);

        if (This == null) return;

        TextEditorCharacters._OnApplyProperty(This, Block.TextAlignmentProperty,
            TextAlignment.Right, /*applyToParagraphs*/true);
    }

    private static void OnAlignJustify(object sender, ExecutedRoutedEventArgs e)
    {
        var This = TextEditor._GetTextEditor(sender);

        if (This == null) return;

        TextEditorCharacters._OnApplyProperty(This, Block.TextAlignmentProperty,
            TextAlignment.Justify, /*applyToParagraphs*/true);
    }

    private static void OnApplySingleSpace(object sender, ExecutedRoutedEventArgs e)
    {
        //  Provide an implementation for this command
    }

    private static void OnApplyOneAndAHalfSpace(object sender, ExecutedRoutedEventArgs e)
    {
        //  Provide an implementation for this command
    }

    private static void OnApplyDoubleSpace(object sender, ExecutedRoutedEventArgs e)
    {
        //  Provide an implementation for this command
    }

    private static void OnApplyParagraphFlowDirectionLTR(object sender, ExecutedRoutedEventArgs e)
    {
        var This = TextEditor._GetTextEditor(sender);
        TextEditorCharacters._OnApplyProperty(This, FrameworkElement.FlowDirectionProperty,
            FlowDirection.LeftToRight, /*applyToParagraphs*/true);
    }

    private static void OnApplyParagraphFlowDirectionRTL(object sender, ExecutedRoutedEventArgs e)
    {
        var This = TextEditor._GetTextEditor(sender);
        TextEditorCharacters._OnApplyProperty(This, FrameworkElement.FlowDirectionProperty,
            FlowDirection.RightToLeft, /*applyToParagraphs*/true);
    }


    private static void OnQueryStatusNYI(object sender, CanExecuteRoutedEventArgs e)
    {
        var This = TextEditor._GetTextEditor(sender);

        if (This == null) return;

        e.CanExecute = true;
    }
}