// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description: Identifier for Automation ControlTypes


using MS.Internal.Automation;

namespace System.Windows.Automation;

#if INTERNAL_COMPILE
internal class ControlType : AutomationIdentifier
#else
public class ControlType : AutomationIdentifier
#endif
{
    public static readonly ControlType Button = Register(AutomationIdentifierConstants.ControlTypes.Button,
        "ControlType.Button", nameof(SR.LocalizedControlTypeButton), [
            [InvokePatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType Calendar = Register(AutomationIdentifierConstants.ControlTypes.Calendar,
        "ControlType.Calendar", nameof(SR.LocalizedControlTypeCalendar), [
            [GridPatternIdentifiers.Pattern, ValuePatternIdentifiers.Pattern, SelectionPatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType CheckBox = Register(AutomationIdentifierConstants.ControlTypes.CheckBox,
        "ControlType.CheckBox", nameof(SR.LocalizedControlTypeCheckBox), [
            [TogglePatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType ComboBox = Register(AutomationIdentifierConstants.ControlTypes.ComboBox,
        "ControlType.ComboBox", nameof(SR.LocalizedControlTypeComboBox), [
            [SelectionPatternIdentifiers.Pattern, ExpandCollapsePatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType Edit = Register(AutomationIdentifierConstants.ControlTypes.Edit,
        "ControlType.Edit", nameof(SR.LocalizedControlTypeEdit), [
            [ValuePatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType Hyperlink = Register(AutomationIdentifierConstants.ControlTypes.Hyperlink,
        "ControlType.Hyperlink", nameof(SR.LocalizedControlTypeHyperlink), [
            [InvokePatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType Image = Register(AutomationIdentifierConstants.ControlTypes.Image,
        "ControlType.Image", nameof(SR.LocalizedControlTypeImage));

    public static readonly ControlType ListItem = Register(AutomationIdentifierConstants.ControlTypes.ListItem,
        "ControlType.ListItem", nameof(SR.LocalizedControlTypeListItem), [
            [SelectionItemPatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType List = Register(AutomationIdentifierConstants.ControlTypes.List,
        "ControlType.List", nameof(SR.LocalizedControlTypeListView), [
            [
                SelectionPatternIdentifiers.Pattern, TablePatternIdentifiers.Pattern, GridPatternIdentifiers.Pattern,
                MultipleViewPatternIdentifiers.Pattern
            ]
        ]);

    public static readonly ControlType Menu = Register(AutomationIdentifierConstants.ControlTypes.Menu,
        "ControlType.Menu", nameof(SR.LocalizedControlTypeMenu));

    public static readonly ControlType MenuBar = Register(AutomationIdentifierConstants.ControlTypes.MenuBar,
        "ControlType.MenuBar", nameof(SR.LocalizedControlTypeMenuBar));

    public static readonly ControlType MenuItem = Register(AutomationIdentifierConstants.ControlTypes.MenuItem,
        "ControlType.MenuItem", nameof(SR.LocalizedControlTypeMenuItem), [
            [InvokePatternIdentifiers.Pattern],
            [ExpandCollapsePatternIdentifiers.Pattern],
            [TogglePatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType ProgressBar = Register(AutomationIdentifierConstants.ControlTypes.ProgressBar,
        "ControlType.ProgressBar", nameof(SR.LocalizedControlTypeProgressBar), [
            [ValuePatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType RadioButton = Register(AutomationIdentifierConstants.ControlTypes.RadioButton,
        "ControlType.RadioButton", nameof(SR.LocalizedControlTypeRadioButton));

    public static readonly ControlType ScrollBar = Register(AutomationIdentifierConstants.ControlTypes.ScrollBar,
        "ControlType.ScrollBar", nameof(SR.LocalizedControlTypeScrollBar));

    public static readonly ControlType Slider = Register(AutomationIdentifierConstants.ControlTypes.Slider,
        "ControlType.Slider", nameof(SR.LocalizedControlTypeSlider), [
            [RangeValuePatternIdentifiers.Pattern],
            [SelectionPatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType Spinner = Register(AutomationIdentifierConstants.ControlTypes.Spinner,
        "ControlType.Spinner", nameof(SR.LocalizedControlTypeSpinner), [
            [RangeValuePatternIdentifiers.Pattern],
            [SelectionPatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType StatusBar = Register(AutomationIdentifierConstants.ControlTypes.StatusBar,
        "ControlType.StatusBar", nameof(SR.LocalizedControlTypeStatusBar));

    public static readonly ControlType Tab = Register(AutomationIdentifierConstants.ControlTypes.Tab, "ControlType.Tab",
        nameof(SR.LocalizedControlTypeTab));

    public static readonly ControlType TabItem = Register(AutomationIdentifierConstants.ControlTypes.TabItem,
        "ControlType.TabItem", nameof(SR.LocalizedControlTypeTabItem));

    public static readonly ControlType Text = Register(AutomationIdentifierConstants.ControlTypes.Text,
        "ControlType.Text", nameof(SR.LocalizedControlTypeText));

    public static readonly ControlType ToolBar = Register(AutomationIdentifierConstants.ControlTypes.ToolBar,
        "ControlType.ToolBar", nameof(SR.LocalizedControlTypeToolBar));

    public static readonly ControlType ToolTip = Register(AutomationIdentifierConstants.ControlTypes.ToolTip,
        "ControlType.ToolTip", nameof(SR.LocalizedControlTypeToolTip));

    public static readonly ControlType Tree = Register(AutomationIdentifierConstants.ControlTypes.Tree,
        "ControlType.Tree", nameof(SR.LocalizedControlTypeTreeView));

    public static readonly ControlType TreeItem = Register(AutomationIdentifierConstants.ControlTypes.TreeItem,
        "ControlType.TreeItem", nameof(SR.LocalizedControlTypeTreeViewItem));

    public static readonly ControlType Custom = Register(AutomationIdentifierConstants.ControlTypes.Custom,
        "ControlType.Custom", nameof(SR.LocalizedControlTypeCustom));

    public static readonly ControlType Group = Register(AutomationIdentifierConstants.ControlTypes.Group,
        "ControlType.Group", nameof(SR.LocalizedControlTypeGroup));

    public static readonly ControlType Thumb = Register(AutomationIdentifierConstants.ControlTypes.Thumb,
        "ControlType.Thumb", nameof(SR.LocalizedControlTypeThumb));

    public static readonly ControlType DataGrid = Register(AutomationIdentifierConstants.ControlTypes.DataGrid,
        "ControlType.DataGrid", nameof(SR.LocalizedControlTypeDataGrid), [
            [GridPatternIdentifiers.Pattern],
            [SelectionPatternIdentifiers.Pattern],
            [TablePatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType DataItem = Register(AutomationIdentifierConstants.ControlTypes.DataItem,
        "ControlType.DataItem", nameof(SR.LocalizedControlTypeDataItem), [
            [SelectionItemPatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType Document = Register(AutomationIdentifierConstants.ControlTypes.Document,
        "ControlType.Document", nameof(SR.LocalizedControlTypeDocument), [],
        [ValuePatternIdentifiers.Pattern],
        [
            [ScrollPatternIdentifiers.Pattern],
            [TextPatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType SplitButton = Register(AutomationIdentifierConstants.ControlTypes.SplitButton,
        "ControlType.SplitButton", nameof(SR.LocalizedControlTypeSplitButton), [
            [InvokePatternIdentifiers.Pattern],
            [ExpandCollapsePatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType Window = Register(AutomationIdentifierConstants.ControlTypes.Window,
        "ControlType.Window", nameof(SR.LocalizedControlTypeWindow), [
            [TransformPatternIdentifiers.Pattern],
            [WindowPatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType Pane = Register(AutomationIdentifierConstants.ControlTypes.Pane,
        "ControlType.Pane", nameof(SR.LocalizedControlTypePane), [
            [TransformPatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType Header = Register(AutomationIdentifierConstants.ControlTypes.Header,
        "ControlType.Header", nameof(SR.LocalizedControlTypeHeader));

    public static readonly ControlType HeaderItem = Register(AutomationIdentifierConstants.ControlTypes.HeaderItem,
        "ControlType.HeaderItem", nameof(SR.LocalizedControlTypeHeaderItem));

    public static readonly ControlType Table = Register(AutomationIdentifierConstants.ControlTypes.Table,
        "ControlType.Table", nameof(SR.LocalizedControlTypeTable), [
            [GridPatternIdentifiers.Pattern],
            [SelectionPatternIdentifiers.Pattern],
            [TablePatternIdentifiers.Pattern]
        ]);

    public static readonly ControlType TitleBar = Register(AutomationIdentifierConstants.ControlTypes.TitleBar,
        "ControlType.TitleBar", nameof(SR.LocalizedControlTypeTitleBar));

    public static readonly ControlType Separator = Register(AutomationIdentifierConstants.ControlTypes.Separator,
        "ControlType.Separator", nameof(SR.LocalizedControlTypeSeparator));

    private AutomationPattern[] _neverSupportedPatterns;

    private AutomationPattern[][] _requiredPatternsSets;
    private AutomationProperty[] _requiredProperties;
    private string _stId;

    internal ControlType(int id, string programmaticName)
        : base(UiaCoreTypesApi.AutomationIdType.ControlType, id, programmaticName)
    {
    }


    public string LocalizedControlType => SR.GetResourceString(_stId, null);

    internal static ControlType Register(AutomationIdentifierConstants.ControlTypes id, string programmaticName)
    {
        return (ControlType)Register(UiaCoreTypesApi.AutomationIdType.ControlType, (int)id, programmaticName);
    }


    public static ControlType LookupById(int id)
    {
        return (ControlType)LookupById(UiaCoreTypesApi.AutomationIdType.ControlType, id);
    }

    //Registers a control type.
    internal static ControlType Register(AutomationIdentifierConstants.ControlTypes id, string programmaticName,
        string stId,
        AutomationProperty[] requiredProperties,
        AutomationPattern[] neverSupportedPatterns,
        AutomationPattern[][] requiredPatternsSets)
    {
        var controlType =
            (ControlType)Register(UiaCoreTypesApi.AutomationIdType.ControlType, (int)id, programmaticName);

        controlType._stId = stId;
        controlType._requiredPatternsSets = requiredPatternsSets;
        controlType._neverSupportedPatterns = neverSupportedPatterns;
        controlType._requiredProperties = requiredProperties;
        return controlType;
    }

    //Never supported patterns and required properties are set to an empty array
    internal static ControlType Register(AutomationIdentifierConstants.ControlTypes id, string programmaticName,
        string stId,
        AutomationPattern[][] requiredPatternsSets)
    {
        return Register(id, programmaticName, stId, [], [], requiredPatternsSets);
    }

    //Never supported patterns and required patterns are set to an empty array
    internal static ControlType Register(AutomationIdentifierConstants.ControlTypes id, string programmaticName,
        string stId,
        AutomationProperty[] requiredProperties)
    {
        return Register(id, programmaticName, stId, requiredProperties, [], []);
    }

    //Required patterns, never supported patterns and required properties are set to an empty array
    internal static ControlType Register(AutomationIdentifierConstants.ControlTypes id, string programmaticName,
        string stId)
    {
        return Register(id, programmaticName, stId, [], [], []);
    }

    public AutomationPattern[][] GetRequiredPatternSets()
    {
        var totalRows = _requiredPatternsSets.Length;
        var clone = new AutomationPattern[totalRows][];

        for (var i = 0; i < totalRows; i++) clone[i] = (AutomationPattern[])_requiredPatternsSets[i].Clone();

        return clone;
    }

    public AutomationPattern[] GetNeverSupportedPatterns()
    {
        return (AutomationPattern[])_neverSupportedPatterns.Clone();
    }

    public AutomationProperty[] GetRequiredProperties()
    {
        return (AutomationProperty[])_requiredProperties.Clone();
    }
}