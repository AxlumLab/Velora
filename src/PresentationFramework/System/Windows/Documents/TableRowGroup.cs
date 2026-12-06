// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Windows.Markup;
using MS.Internal.Documents;
using MS.Internal.PtsTable;

namespace System.Windows.Documents;

[ContentProperty("Rows")]
public class TableRowGroup : TextElement, IAddChild, IIndexedChild<Table>, IAcceptInsertion
{
    private int _columnCount; //  Column count.
    private int _parentIndex; //  row group's index in parent's children collection


    public TableRowGroup()
    {
        Initialize();
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TableRowCollection Rows { get; private set; }


    internal Table Table => Parent as Table;

    internal int Index
    {
        get => _parentIndex;
        set
        {
            Debug.Assert(value >= -1 && _parentIndex != value);
            _parentIndex = value;
        }
    }

    internal int InsertionIndex { get; set; }

    internal override bool IsIMEStructuralElement => true;

    int IAcceptInsertion.InsertionIndex
    {
        get => InsertionIndex;
        set => InsertionIndex = value;
    }


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is TableRow row)
        {
            Rows.Add(row);

            return;
        }

        throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(TableRow)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }


    void IIndexedChild<Table>.OnEnterParentTree()
    {
        OnEnterParentTree();
    }

    void IIndexedChild<Table>.OnExitParentTree()
    {
        OnExitParentTree();
    }

    void IIndexedChild<Table>.OnAfterExitParentTree(Table parent)
    {
        OnAfterExitParentTree(parent);
    }

    int IIndexedChild<Table>.Index
    {
        get => Index;
        set => Index = value;
    }

    // common initialization for all constructors
    private void Initialize()
    {
        Rows = new TableRowCollection(this);
        InsertionIndex = -1;
        _parentIndex = -1;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeRows()
    {
        return Rows.Count > 0;
    }


    internal void OnEnterParentTree()
    {
        Table?.OnStructureChanged();
    }

    internal void OnExitParentTree()
    {
    }

    internal void OnAfterExitParentTree(Table table)
    {
        table.OnStructureChanged();
    }

    internal void ValidateStructure()
    {
        RowSpanVector rowSpanVector = new();

        _columnCount = 0;

        for (var i = 0; i < Rows.Count; ++i)
        {
            Rows[i].ValidateStructure(rowSpanVector);

            _columnCount = Math.Max(_columnCount, Rows[i].ColumnCount);
        }

        Table.EnsureColumnCount(_columnCount);
    }


    internal override void OnNewParent(DependencyObject newParent)
    {
        var oldParent = Parent;

        if (newParent is not null and not Documents.Table)
            throw new InvalidOperationException(
                SR.Format(SR.TableInvalidParentNodeType, newParent.GetType().ToString()));

        if (oldParent != null)
        {
            OnExitParentTree();
            ((Table)oldParent).RowGroups.InternalRemove(this);
            OnAfterExitParentTree(oldParent as Table);
        }

        base.OnNewParent(newParent);

        if (newParent != null)
        {
            ((Table)newParent).RowGroups.InternalAdd(this);
            OnEnterParentTree();
        }
    }
}