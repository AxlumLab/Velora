// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: LocalizationCategory enum used by LocalizabilityAttribute 
//

#if PBTCOMPILER
namespace MS.Internal.Globalization
#else
namespace System.Windows;
#endif

// NOTE: Enum values must be made in sync with the enum parsing logic in 
// Framework/MS/Internal/Globalization/LocalizationComments.cs    
#if PBTCOMPILER
internal enum LocalizationCategory
#else
public enum LocalizationCategory
#endif
{
    None = 0,


    Text,

    Title,

    Label,


    Button,

    CheckBox,

    ComboBox,

    ListBox,

    Menu,

    RadioButton,

    ToolTip,

    Hyperlink,

    TextFlow,

    XmlData,

    Font,


    Inherit,

    Ignore,

    NeverLocalize
}