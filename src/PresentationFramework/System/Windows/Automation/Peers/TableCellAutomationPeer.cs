// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Automation peer for TableCell
//

using System.Windows.Automation.Provider;
using System.Windows.Documents;
// IRawElementProviderSimple

namespace System.Windows.Automation.Peers;

public class TableCellAutomationPeer : TextElementAutomationPeer, IGridItemProvider
{
    public TableCellAutomationPeer(TableCell owner)
        : base(owner)
    {
    }


    int IGridItemProvider.Row => ((TableCell)Owner).RowIndex;

    int IGridItemProvider.Column => ((TableCell)Owner).ColumnIndex;

    int IGridItemProvider.RowSpan => ((TableCell)Owner).RowSpan;

    int IGridItemProvider.ColumnSpan => ((TableCell)Owner).ColumnSpan;

    IRawElementProviderSimple IGridItemProvider.ContainingGrid
    {
        get
        {
            if ((TableCell)Owner != null) return ProviderFromPeer(CreatePeerForElement(((TableCell)Owner).Table));

            return null;
        }
    }

    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.GridItem) return this;

        return base.GetPattern(patternInterface);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Custom;
    }

    protected override string GetLocalizedControlTypeCore()
    {
        return "cell";
    }

    protected override string GetClassNameCore()
    {
        return "TableCell";
    }

    protected override bool IsControlElementCore()
    {
        // We only want this peer to show up in the Control view if it is visible
        // For compat we allow falling back to legacy behavior (returning true always)
        // based on AppContext flags, IncludeInvisibleElementsInControlView evaluates them.
        return IncludeInvisibleElementsInControlView || IsTextViewVisible == true;
    }

    internal void OnColumnSpanChanged(int oldValue, int newValue)
    {
        RaisePropertyChangedEvent(GridItemPatternIdentifiers.ColumnSpanProperty, oldValue, newValue);
    }

    internal void OnRowSpanChanged(int oldValue, int newValue)
    {
        RaisePropertyChangedEvent(GridItemPatternIdentifiers.RowSpanProperty, oldValue, newValue);
    }
}