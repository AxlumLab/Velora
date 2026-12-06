// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Markup;
using MS.Internal.Documents;
using MS.Internal.PtsHost.UnsafeNativeMethods;

namespace System.Windows.Documents;

[ContentProperty("RowGroups")]
public class Table : Block, IAddChild, IAcceptInsertion
{
    static Table()
    {
        MarginProperty.OverrideMetadata(typeof(Table), new FrameworkPropertyMetadata(new Thickness(double.NaN)));
    }

    public Table()
    {
        PrivateInitialize();
    }


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is TableRowGroup rowGroup)
        {
            RowGroups.Add(rowGroup);
            return;
        }

        throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(TableRowGroup)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    public override void BeginInit()
    {
        base.BeginInit();
        _initializing = true;
    }

    public override void EndInit()
    {
        _initializing = false;
        OnStructureChanged();
        base.EndInit();
    }

    protected internal override IEnumerator LogicalChildren => new TableChildrenCollectionEnumeratorSimple(this);


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TableColumnCollection Columns { get; private set; }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeColumns()
    {
        return Columns.Count > 0;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TableRowGroupCollection RowGroups { get; private set; }

    [TypeConverter(typeof(LengthConverter))]
    public double CellSpacing
    {
        get => (double)GetValue(CellSpacingProperty);
        set => SetValue(CellSpacingProperty, value);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TableAutomationPeer(this);
    }


    internal double InternalCellSpacing => Math.Max(CellSpacing, 0);

    int IAcceptInsertion.InsertionIndex
    {
        get => InsertionIndex;
        set => InsertionIndex = value;
    }

    internal int InsertionIndex { get; set; }

    internal int ColumnCount { get; private set; }


    internal void EnsureColumnCount(int columnCount)
    {
        if (ColumnCount < columnCount)
            ColumnCount = columnCount;
    }

    internal void OnStructureChanged()
    {
        if (!_initializing)
        {
            if (TableStructureChanged != null) TableStructureChanged(this, EventArgs.Empty);

            ValidateStructure();

            // Table structure changes affect number of rows and colums. Need to notify peer about it.
            var peer = ContentElementAutomationPeer.FromElement(this) as TableAutomationPeer;
            peer?.OnStructureInvalidated();
        }
    }

    internal void ValidateStructure()
    {
        if (!_initializing)
        {
            //
            //  validate row groups structural cache
            //
            ColumnCount = 0;
            for (var i = 0; i < RowGroups.Count; ++i) RowGroups[i].ValidateStructure();

            _version++;
        }
    }

    internal void InvalidateColumns()
    {
        NotifyTypographicPropertyChanged(true /* affectsMeasureOrArrange */, true /* localValueChanged */, null);
    }

    internal bool IsFirstNonEmptyRowGroup(int rowGroupIndex)
    {
        rowGroupIndex--;

        while (rowGroupIndex >= 0)
        {
            if (RowGroups[rowGroupIndex].Rows.Count > 0) return false;

            rowGroupIndex--;
        }

        return true;
    }

    internal bool IsLastNonEmptyRowGroup(int rowGroupIndex)
    {
        rowGroupIndex++;

        while (rowGroupIndex < RowGroups.Count)
        {
            if (RowGroups[rowGroupIndex].Rows.Count > 0) return false;

            rowGroupIndex++;
        }

        return true;
    }


    internal event EventHandler TableStructureChanged;


    private void PrivateInitialize()
    {
        // Acquire new PTS Context.
        Columns = new TableColumnCollection(this);
        RowGroups = new TableRowGroupCollection(this);
        InsertionIndex = -1;
    }

    private static bool IsValidCellSpacing(object o)
    {
        var spacing = (double)o;
        double maxSpacing = Math.Min(1000000, PTS.MaxPageSize);
        if (double.IsNaN(spacing)) return false;
        if (spacing < 0 || spacing > maxSpacing) return false;
        return true;
    }


    private const double c_defaultCellSpacing = 2; //  default value of cell spacing
    private int _version;
    private bool _initializing; //  True if the table is being initialized


    private class TableChildrenCollectionEnumeratorSimple : IEnumerator, ICloneable
    {
        private readonly IEnumerator _columns;
        private readonly IEnumerator _rowGroups;

        private readonly Table _table;
        private readonly int _version;
        private object _currentChild;
        private ChildrenTypes _currentChildType;

        internal TableChildrenCollectionEnumeratorSimple(Table table)
        {
            Debug.Assert(table != null);
            _table = table;
            _version = _table._version;
            _columns = ((IEnumerable)_table.Columns).GetEnumerator();
            _rowGroups = ((IEnumerable)_table.RowGroups).GetEnumerator();
        }

        public object Clone()
        {
            return MemberwiseClone();
        }

        public bool MoveNext()
        {
            if (_version != _table._version) throw new InvalidOperationException(SR.EnumeratorVersionChanged);

            // Strange design, but iterator must spin on contained column iterator
            if (_currentChildType is not ChildrenTypes.Columns and not ChildrenTypes.RowGroups)
                _currentChildType++;

            object currentChild = null;

            while (_currentChildType < ChildrenTypes.AfterLast)
            {
                switch (_currentChildType)
                {
                    case ChildrenTypes.Columns:
                        if (_columns.MoveNext()) currentChild = _columns.Current;
                        break;
                    case ChildrenTypes.RowGroups:
                        if (_rowGroups.MoveNext()) currentChild = _rowGroups.Current;
                        break;
                }

                if (currentChild != null)
                {
                    _currentChild = currentChild;
                    break;
                }

                _currentChildType++;
            }

            Debug.Assert(_currentChildType != ChildrenTypes.BeforeFirst);
            return _currentChildType != ChildrenTypes.AfterLast;
        }

        public object Current
        {
            get
            {
                if (_currentChildType == ChildrenTypes.BeforeFirst)
                    // IEnumerator.Current is documented to throw this exception
                    throw new InvalidOperationException(SR.EnumeratorNotStarted);
                if (_currentChildType == ChildrenTypes.AfterLast)
                    // IEnumerator.Current is documented to throw this exception
                    throw new InvalidOperationException(SR.EnumeratorReachedEnd);

                return _currentChild;
            }
        }

        public void Reset()
        {
            if (_version != _table._version) throw new InvalidOperationException(SR.EnumeratorVersionChanged);

            _columns.Reset();
            _rowGroups.Reset();
            _currentChildType = ChildrenTypes.BeforeFirst;
            _currentChild = null;
        }

        private enum ChildrenTypes
        {
            BeforeFirst = 0,
            Columns = 1,
            RowGroups = 2,
            AfterLast = 3
        }
    }


    public static readonly DependencyProperty CellSpacingProperty =
        DependencyProperty.Register(
            "CellSpacing",
            typeof(double),
            typeof(Table),
            new FrameworkPropertyMetadata(
                c_defaultCellSpacing,
                FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsValidCellSpacing);


#if TABLEPARANOIA
    internal int ParanoiaVersion = 0;
#endif // TABLEPARANOIA
}