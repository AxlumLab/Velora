// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Localization comments related class
//

using System.Text;
#if !PBTCOMPILER
using System.Windows;
#endif

namespace MS.Internal.Globalization;

internal static class LocComments
{
    private const char CommentStart = '(';
    private const char CommentEnd = ')';
    private const char EscapeChar = '\\';

    // loc comments file recognized element
    internal const string LocDocumentRoot = "LocalizableAssembly";
    internal const string LocResourcesElement = "LocalizableFile";
    internal const string LocCommentsElement = "LocalizationDirectives";
    internal const string LocFileNameAttribute = "Name";
    internal const string LocCommentIDAttribute = "Uid";
    internal const string LocCommentsAttribute = "Comments";
    internal const string LocLocalizabilityAttribute = "Attributes";

    //
    // Tables that map the enum string names into their enum indices.
    // Each index table contains the list of enum names in the exact
    // order of their enum indices. They must be consistent with the enum
    // declarations in core.
    //
    private static readonly EnumNameIndexTable ReadabilityIndexTable = new(
        "Readability.",
        [
            "Unreadable",
            "Readable",
            "Inherit"
        ]
    );

    private static readonly EnumNameIndexTable ModifiabilityIndexTable = new(
        "Modifiability.",
        [
            "Unmodifiable",
            "Modifiable",
            "Inherit"
        ]
    );

    private static readonly EnumNameIndexTable LocalizationCategoryIndexTable = new(
        "LocalizationCategory.",
        [
            "None",
            "Text",
            "Title",
            "Label",
            "Button",
            "CheckBox",
            "ComboBox",
            "ListBox",
            "Menu",
            "RadioButton",
            "ToolTip",
            "Hyperlink",
            "TextFlow",
            "XmlData",
            "Font",
            "Inherit",
            "Ignore",
            "NeverLocalize"
        ]
    );

    internal static bool IsLocLocalizabilityProperty(string type, string property)
    {
        return "Attributes" == property
               && "System.Windows.Localization" == type;
    }

    internal static bool IsLocCommentsProperty(string type, string property)
    {
        return "Comments" == property
               && "System.Windows.Localization" == type;
    }

    internal static PropertyComment[] ParsePropertyLocalizabilityAttributes(string input)
    {
        var pairs = ParsePropertyComments(input);

        if (pairs != null)
            for (var i = 0; i < pairs.Length; i++)
                pairs[i].Value = LookupAndSetLocalizabilityAttribute((string)pairs[i].Value);

        return pairs;
    }

    internal static PropertyComment[] ParsePropertyComments(string input)
    {
        //
        // Localization comments consist of repeating "[PropertyName]([Value])"
        // e.g. $Content (abc) FontSize(def)
        //
        if (input == null) return null;

        List<PropertyComment> tokens = new(8);
        StringBuilder tokenBuffer = new();
        PropertyComment currentPair = new();
        var escaped = false;

        for (var i = 0; i < input.Length; i++)
            if (currentPair.PropertyName == null)
            {
                // parsing "PropertyName" section
                if (char.IsWhiteSpace(input[i]) && !escaped)
                {
                    if (tokenBuffer.Length > 0)
                    {
                        // terminate the PropertyName by an unesacped whitespace
                        currentPair.PropertyName = tokenBuffer.ToString();
                        tokenBuffer.Clear();
                    }
                    // else ignore whitespace at the beginning of the PropertyName name
                }
                else
                {
                    if (input[i] == CommentStart && !escaped)
                    {
                        if (i > 0)
                        {
                            // terminate the PropertyName by an unescaped CommentStart char
                            currentPair.PropertyName = tokenBuffer.ToString();
                            tokenBuffer.Clear();
                            i--; // put back this char and continue
                        }
                        else
                        {
                            // can't begin with unescaped comment start char.
                            throw new FormatException(SR.Format(SR.InvalidLocCommentTarget, input));
                        }
                    }
                    else if (input[i] == EscapeChar && !escaped)
                    {
                        escaped = true;
                    }
                    else
                    {
                        tokenBuffer.Append(input[i]);
                        escaped = false;
                    }
                }
            }
            else
            {
                // parsing the "Value" part
                if (tokenBuffer.Length == 0)
                {
                    if (input[i] == CommentStart && !escaped)
                    {
                        // comment must begin with unescaped CommentStart
                        tokenBuffer.Append(input[i]);
                        escaped = false;
                    }
                    else if (!char.IsWhiteSpace(input[i]))
                    {
                        // else, only white space is allows before an unescaped comment start char
                        throw new FormatException(SR.Format(SR.InvalidLocCommentValue, currentPair.PropertyName,
                            input));
                    }
                }
                else
                {
                    // inside the comment
                    if (input[i] == CommentEnd)
                    {
                        if (!escaped)
                        {
                            // terminated by unescaped Comment
                            currentPair.Value = tokenBuffer.ToString(1, tokenBuffer.Length - 1);
                            tokens.Add(currentPair);
                            tokenBuffer.Clear();
                            currentPair = new PropertyComment();
                        }
                        else
                        {
                            // continue on escaped end char
                            tokenBuffer.Append(input[i]);
                            escaped = false;
                        }
                    }
                    else if (input[i] == CommentStart && !escaped)
                    {
                        // throw if there is unescape start in comment
                        throw new FormatException(SR.Format(SR.InvalidLocCommentValue, currentPair.PropertyName,
                            input));
                    }
                    else
                    {
                        // comment
                        if (input[i] == EscapeChar && !escaped)
                        {
                            escaped = true;
                        }
                        else
                        {
                            tokenBuffer.Append(input[i]);
                            escaped = false;
                        }
                    }
                }
            }

        if (currentPair.PropertyName != null || tokenBuffer.Length != 0)
            // unmatched PropertyName and Value pair
            throw new FormatException(SR.Format(SR.UnmatchedLocComment, input));

        return [.. tokens];
    }

    private static LocalizabilityGroup LookupAndSetLocalizabilityAttribute(string input)
    {
        //
        // For Localization.Attributes, values are seperated by spaces, e.g.
        // $Content (Modifiable Readable)
        // We are breaking the content and convert it to corresponding enum values.
        //
        LocalizabilityGroup attributeGroup = new();

        StringBuilder builder = new();
        for (var i = 0; i < input.Length; i++)
            if (char.IsWhiteSpace(input[i]))
            {
                if (builder.Length > 0)
                {
                    ParseLocalizabilityString(
                        builder.ToString(),
                        attributeGroup
                    );

                    builder.Clear();
                }
            }
            else
            {
                builder.Append(input[i]);
            }

        if (builder.Length > 0)
            ParseLocalizabilityString(
                builder.ToString(),
                attributeGroup
            );

        return attributeGroup;
    }

    private static void ParseLocalizabilityString(
        string value,
        LocalizabilityGroup attributeGroup
    )
    {
        if (ReadabilityIndexTable.TryGet(value, out var enumValue))
        {
            attributeGroup.Readability = (Readability)enumValue;
            return;
        }

        if (ModifiabilityIndexTable.TryGet(value, out enumValue))
        {
            attributeGroup.Modifiability = (Modifiability)enumValue;
            return;
        }

        if (LocalizationCategoryIndexTable.TryGet(value, out enumValue))
        {
            attributeGroup.Category = (LocalizationCategory)enumValue;
            return;
        }

        throw new FormatException(SR.Format(SR.InvalidLocalizabilityValue, value));
    }

    private class EnumNameIndexTable
    {
        private readonly string[] _enumNames;
        private readonly string _enumPrefix;

        internal EnumNameIndexTable(
            string enumPrefix,
            string[] enumNames
        )
        {
            Debug.Assert(enumPrefix != null && enumNames != null);
            _enumPrefix = enumPrefix;
            _enumNames = enumNames;
        }

        internal bool TryGet(string enumName, out int enumIndex)
        {
            enumIndex = 0;
            if (enumName.StartsWith(_enumPrefix, StringComparison.Ordinal))
                // get the real enum name after the prefix.
                enumName = enumName[_enumPrefix.Length..];

            for (var i = 0; i < _enumNames.Length; i++)
                if (string.Equals(enumName, _enumNames[i], StringComparison.Ordinal))
                {
                    enumIndex = i;
                    return true;
                }

            return false;
        }
    }
}

internal class PropertyComment
{
    internal string PropertyName { get; set; }

    internal object Value { get; set; }
}

internal class LocalizabilityGroup
{
    private const int InvalidValue = -1;
    internal LocalizationCategory Category;

    internal Modifiability Modifiability;
    internal Readability Readability;

    internal LocalizabilityGroup()
    {
        Modifiability = (Modifiability)InvalidValue;
        Readability = (Readability)InvalidValue;
        Category = (LocalizationCategory)InvalidValue;
    }

#if !PBTCOMPILER
    // Helper to override a localizability attribute. Not needed for compiler
    internal LocalizabilityAttribute Override(LocalizabilityAttribute attribute)
    {
        var modifiability = attribute.Modifiability;
        var readability = attribute.Readability;
        var category = attribute.Category;

        var overridden = false;
        if ((int)Modifiability != InvalidValue)
        {
            modifiability = Modifiability;
            overridden = true;
        }

        if ((int)Readability != InvalidValue)
        {
            readability = Readability;
            overridden = true;
        }

        if ((int)Category != InvalidValue)
        {
            category = Category;
            overridden = true;
        }

        if (overridden)
            attribute = new LocalizabilityAttribute(category)
            {
                Modifiability = modifiability,
                Readability = readability
            };

        return attribute;
    }
#endif
}