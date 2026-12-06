// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal.Controls;
using MS.Internal.KnownBoxes;
using MS.Internal.PresentationFramework;
// IItemContainerGenerator
// IAddChild, ContentPropertyAttribute

namespace System.Windows.Controls;

[Localizability(LocalizationCategory.Ignore)]
[ContentProperty("Children")]
public abstract class Panel : FrameworkElement, IAddChild
{
    private const int c_zDefaultValue = 0; //  default ZIndexProperty value

    [CommonDependencyProperty] public static readonly DependencyProperty BackgroundProperty =
        DependencyProperty.Register("Background",
            typeof(Brush),
            typeof(Panel),
            new FrameworkPropertyMetadata(null,
                FrameworkPropertyMetadataOptions.AffectsRender |
                FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender));


    public static readonly DependencyProperty IsItemsHostProperty =
        DependencyProperty.Register(
            "IsItemsHost",
            typeof(bool),
            typeof(Panel),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox, // defaultValue
                FrameworkPropertyMetadataOptions.NotDataBindable,
                OnIsItemsHostChanged));

    public static readonly DependencyProperty ZIndexProperty =
        DependencyProperty.RegisterAttached(
            "ZIndex",
            typeof(int),
            typeof(Panel),
            new FrameworkPropertyMetadata(
                c_zDefaultValue,
                OnZIndexPropertyChanged));

    private BoolField _boolFieldStore;
    private ItemContainerGenerator _itemContainerGenerator;

    private UIElementCollection _uiElementCollection;
    private int _zConsonant; //  iff (_boolFieldStore.IsZStateDiverse == 0) then this is the value all children have
    private int[] _zLut; //  look up table for converting from logical to visual indices


    protected Panel()
    {
        _zConsonant = (int)ZIndexProperty.GetDefaultValue(DependencyObjectType);
    }


    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            if (VisualChildrenCount == 0 || IsItemsHost)
                // empty panel or a panel being used as the items
                // host has *no* logical children; give empty enumerator
                return EmptyEnumerator.Instance;

            // otherwise, its logical children is its visual children
            return Children.GetEnumerator();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public UIElementCollection Children =>
        //When we will change from UIElementCollection to IList<UIElement>, we might
        //consider returning a wrapper IList here which coudl be read-only for mutating methods
        //while INternalChildren could be R/W even in case of Generator attached.
        InternalChildren;

    [Bindable(false)]
    [Category("Behavior")]
    public bool IsItemsHost
    {
        get => (bool)GetValue(IsItemsHostProperty);
        set => SetValue(IsItemsHostProperty, BooleanBoxes.Box(value));
    }

    public Orientation LogicalOrientationPublic => LogicalOrientation;

    protected internal virtual Orientation LogicalOrientation => Orientation.Vertical;

    public bool HasLogicalOrientationPublic => HasLogicalOrientation;

    protected internal virtual bool HasLogicalOrientation => false;


    protected internal UIElementCollection InternalChildren
    {
        get
        {
            VerifyBoundState();

            if (IsItemsHost)
            {
                EnsureGenerator();
            }
            else
            {
                if (_uiElementCollection == null)
                    // First access on a regular panel
                    EnsureEmptyChildren( /* logicalParent = */this);
            }

            return _uiElementCollection;
        }
    }

    protected override int VisualChildrenCount
    {
        get
        {
            if (_uiElementCollection == null) return 0;

            return _uiElementCollection.Count;
        }
    }

    internal IItemContainerGenerator Generator => _itemContainerGenerator;


    //
    // Bool field used by VirtualizingStackPanel
    //
    internal bool VSP_IsVirtualizing
    {
        get => GetBoolField(BoolField.IsVirtualizing);

        set => SetBoolField(BoolField.IsVirtualizing, value);
    }

    //
    // Bool field used by VirtualizingStackPanel
    //
    internal bool VSP_HasMeasured
    {
        get => GetBoolField(BoolField.HasMeasured);

        set => SetBoolField(BoolField.HasMeasured, value);
    }


    //
    // Bool field used by VirtualizingStackPanel
    //
    internal bool VSP_MustDisableVirtualization
    {
        get => GetBoolField(BoolField.MustDisableVirtualization);

        set => SetBoolField(BoolField.MustDisableVirtualization, value);
    }

    //
    // Bool field used by VirtualizingStackPanel
    //
    internal bool VSP_IsPixelBased
    {
        get => GetBoolField(BoolField.IsPixelBased);

        set => SetBoolField(BoolField.IsPixelBased, value);
    }

    //
    // Bool field used by VirtualizingStackPanel
    //
    internal bool VSP_InRecyclingMode
    {
        get => GetBoolField(BoolField.InRecyclingMode);

        set => SetBoolField(BoolField.InRecyclingMode, value);
    }

    //
    // Bool field used by VirtualizingStackPanel
    //
    internal bool VSP_MeasureCaches
    {
        get => GetBoolField(BoolField.MeasureCaches);

        set => SetBoolField(BoolField.MeasureCaches, value);
    }

    //"actually data-bound and using generator" This is true if Panel is
    //not only marked as IsItemsHost but actually has requested Generator to
    //generate items and thus "owns" those items.
    //In this case, Children collection becomes read-only
    //Cases when it is not true include "direct" usage - IsItemsHost=false and
    //usages when panel is data-bound but derived class avoid accessing InternalChildren or Children
    //and rather calls CreateUIElementCollection and then drives Generator itself.
    internal bool IsDataBound => IsItemsHost && _itemContainerGenerator != null;

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 9;

    private bool IsZStateDirty
    {
        get => GetBoolField(BoolField.IsZStateDirty);
        set => SetBoolField(BoolField.IsZStateDirty, value);
    }

    private bool IsZStateDiverse
    {
        get => GetBoolField(BoolField.IsZStateDiverse);
        set => SetBoolField(BoolField.IsZStateDiverse, value);
    }

    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (IsItemsHost) throw new InvalidOperationException(SR.Panel_BoundPanel_NoChildren);


        if (value is not UIElement uie)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(UIElement)),
                nameof(value));

        Children.Add(uie);
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }


    protected override void OnRender(DrawingContext dc)
    {
        var background = Background;
        if (background != null)
        {
            // Using the Background brush, draw a rectangle that fills the
            // render bounds of the panel.
            var renderSize = RenderSize;
            dc.DrawRectangle(background,
                null,
                new Rect(0.0, 0.0, renderSize.Width, renderSize.Height));
        }
    }

    // Should serialize property Children only if it is non empty
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeChildren()
    {
        if (!IsItemsHost)
            if (Children != null && Children.Count > 0)
                return true;

        return false;
    }

    private static void OnIsItemsHostChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var panel = (Panel)d;

        panel.OnIsItemsHostChanged((bool)e.OldValue, (bool)e.NewValue);
    }

    protected virtual void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
    {
        // GetItemsOwner will check IsItemsHost first, so we don't have
        // to check that IsItemsHost == true before calling it.
        var parent = ItemsControl.GetItemsOwnerInternal(this);
        Panel oldItemsHost = null;

        if (parent is ItemsControl itemsControl)
        {
            // ItemsHost should be the "root" element which has
            // IsItemsHost = true on it.  In the case of grouping,
            // IsItemsHost is true on all panels which are generating
            // content.  Thus, we care only about the panel which
            // is generating content for the ItemsControl.
            if (itemsControl.ItemContainerGenerator is IItemContainerGenerator generator &&
                generator == generator.GetItemContainerGeneratorForPanel(this))
            {
                oldItemsHost = itemsControl.ItemsHost;
                itemsControl.ItemsHost = this;
            }
        }
        else
        {
            if (parent is GroupItem groupItem)
                if (groupItem.Generator is IItemContainerGenerator generator &&
                    generator == generator.GetItemContainerGeneratorForPanel(this))
                {
                    oldItemsHost = groupItem.ItemsHost;
                    groupItem.ItemsHost = this;
                }
        }

        if (oldItemsHost != null && oldItemsHost != this)
            // when changing ItemsHost panels, disconnect the old one
            oldItemsHost.VerifyBoundState();

        VerifyBoundState();
    }

    protected override Visual GetVisualChild(int index)
    {
        if (_uiElementCollection == null)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);

        if (IsZStateDirty) RecomputeZState();
        var visualIndex = _zLut != null ? _zLut[index] : index;
        return _uiElementCollection[visualIndex];
    }

    protected virtual UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent)
    {
        return new UIElementCollection(this, logicalParent);
    }


    private bool VerifyBoundState()
    {
        // If the panel becomes "unbound" while attached to a generator, this
        // method detaches it and makes it really behave like "unbound."  This
        // can happen because of a style change, a theme change, etc. It returns
        // the correct "bound" state, after the dust has settled.
        //
        // This is really a workaround for a more general problem that the panel
        // needs to release resources (an event handler) when it is "out of the tree."
        // Currently, there is no good notification for when this happens.

        var isItemsHost = ItemsControl.GetItemsOwnerInternal(this) != null;

        if (isItemsHost)
        {
            if (_itemContainerGenerator == null)
                // Transitioning from being unbound to bound
                ClearChildren();

            return _itemContainerGenerator != null;
        }

        if (_itemContainerGenerator != null)
        {
            // Transitioning from being bound to unbound
            DisconnectFromGenerator();
            ClearChildren();
        }

        return false;
    }

    internal static bool IsAboutToGenerateContent(Panel panel)
    {
        return panel.IsItemsHost && panel._itemContainerGenerator == null;
    }

    private void ConnectToGenerator()
    {
        Debug.Assert(_itemContainerGenerator == null,
            "Attempted to connect to a generator when Panel._itemContainerGenerator is non-null.");

        var itemsOwner = ItemsControl.GetItemsOwner(this);
        if (itemsOwner == null)
            // This can happen if IsItemsHost=true, but the panel is not nested in an ItemsControl
            throw new InvalidOperationException(SR.Panel_ItemsControlNotFound);

        IItemContainerGenerator itemsOwnerGenerator = itemsOwner.ItemContainerGenerator;
        if (itemsOwnerGenerator != null)
        {
            _itemContainerGenerator = itemsOwnerGenerator.GetItemContainerGeneratorForPanel(this);
            if (_itemContainerGenerator != null)
            {
                _itemContainerGenerator.ItemsChanged += OnItemsChanged;
                ((IItemContainerGenerator)_itemContainerGenerator).RemoveAll();
            }
        }
    }

    private void DisconnectFromGenerator()
    {
        Debug.Assert(_itemContainerGenerator != null,
            "Attempted to disconnect from a generator when Panel._itemContainerGenerator is null.");

        _itemContainerGenerator.ItemsChanged -= OnItemsChanged;
        ((IItemContainerGenerator)_itemContainerGenerator).RemoveAll();
        _itemContainerGenerator = null;
    }

    private void EnsureEmptyChildren(FrameworkElement logicalParent)
    {
        if (_uiElementCollection == null || _uiElementCollection.LogicalParent != logicalParent)
            _uiElementCollection = CreateUIElementCollection(logicalParent);
        else
            ClearChildren();
    }

    internal void EnsureGenerator()
    {
        Debug.Assert(IsItemsHost, "Should be invoked only on an ItemsHost panel");

        if (_itemContainerGenerator == null)
        {
            // First access on an items presenter panel
            ConnectToGenerator();

            // Children of this panel should not have their logical parent reset
            EnsureEmptyChildren( /* logicalParent = */ null);

            GenerateChildren();
        }
    }


    private void ClearChildren()
    {
        if (_itemContainerGenerator != null) ((IItemContainerGenerator)_itemContainerGenerator).RemoveAll();

        if (_uiElementCollection != null && _uiElementCollection.Count > 0)
        {
            _uiElementCollection.ClearInternal();
            OnClearChildrenInternal();
        }
    }

    internal virtual void OnClearChildrenInternal()
    {
    }

    internal virtual void GenerateChildren()
    {
        // This method is typically called during layout, which suspends the dispatcher.
        // Firing an assert causes an exception "Dispatcher processing has been suspended, but messages are still being processed."
        // Besides, the asserted condition can actually arise in practice, and the
        // code responds harmlessly.
        //Debug.Assert(_itemContainerGenerator != null, "Encountered a null _itemContainerGenerator while being asked to generate children.");

        var generator = (IItemContainerGenerator)_itemContainerGenerator;
        if (generator != null)
            using (generator.StartAt(new GeneratorPosition(-1, 0), GeneratorDirection.Forward))
            {
                while (generator.GenerateNext() is UIElement child)
                {
                    _uiElementCollection.AddInternal(child);
                    generator.PrepareItemContainer(child);
                }
            }
    }

    private void OnItemsChanged(object sender, ItemsChangedEventArgs args)
    {
        if (VerifyBoundState())
        {
            Debug.Assert(_itemContainerGenerator != null,
                "Encountered a null _itemContainerGenerator while receiving an ItemsChanged from a generator.");

            var affectsLayout = OnItemsChangedInternal(sender, args);

            if (affectsLayout) InvalidateMeasure();
        }
    }

    // This method returns a bool to indicate if or not the panel layout is affected by this collection change
    internal virtual bool OnItemsChangedInternal(object sender, ItemsChangedEventArgs args)
    {
        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Add:
                AddChildren(args.Position, args.ItemCount);
                break;
            case NotifyCollectionChangedAction.Remove:
                RemoveChildren(args.Position, args.ItemUICount);
                break;
            case NotifyCollectionChangedAction.Replace:
                ReplaceChildren(args.Position, args.ItemCount, args.ItemUICount);
                break;
            case NotifyCollectionChangedAction.Move:
                MoveChildren(args.OldPosition, args.Position, args.ItemUICount);
                break;

            case NotifyCollectionChangedAction.Reset:
                ResetChildren();
                break;
        }

        return true;
    }

    private void AddChildren(GeneratorPosition pos, int itemCount)
    {
        Debug.Assert(_itemContainerGenerator != null,
            "Encountered a null _itemContainerGenerator while receiving an Add action from a generator.");

        var generator = (IItemContainerGenerator)_itemContainerGenerator;
        using (generator.StartAt(pos, GeneratorDirection.Forward))
        {
            for (var i = 0; i < itemCount; i++)
                if (generator.GenerateNext() is UIElement e)
                {
                    _uiElementCollection.InsertInternal(pos.Index + 1 + i, e);
                    generator.PrepareItemContainer(e);
                }
                else
                {
                    _itemContainerGenerator.Verify();
                }
        }
    }

    private void RemoveChildren(GeneratorPosition pos, int containerCount)
    {
        // If anything is wrong, I think these collections should do parameter checking
        _uiElementCollection.RemoveRangeInternal(pos.Index, containerCount);
    }

    private void ReplaceChildren(GeneratorPosition pos, int itemCount, int containerCount)
    {
        Debug.Assert(itemCount == containerCount, "Panel expects Replace to affect only realized containers");
        Debug.Assert(_itemContainerGenerator != null,
            "Encountered a null _itemContainerGenerator while receiving an Replace action from a generator.");

        var generator = (IItemContainerGenerator)_itemContainerGenerator;
        using (generator.StartAt(pos, GeneratorDirection.Forward, true))
        {
            for (var i = 0; i < itemCount; i++)
            {
                var e = generator.GenerateNext(out var isNewlyRealized) as UIElement;

                Debug.Assert(e != null && !isNewlyRealized, "Panel expects Replace to affect only realized containers");
                if (e != null && !isNewlyRealized)
                {
                    _uiElementCollection.SetInternal(pos.Index + i, e);
                    generator.PrepareItemContainer(e);
                }
                else
                {
                    _itemContainerGenerator.Verify();
                }
            }
        }
    }

    private void MoveChildren(GeneratorPosition fromPos, GeneratorPosition toPos, int containerCount)
    {
        if (fromPos == toPos)
            return;

        Debug.Assert(_itemContainerGenerator != null,
            "Encountered a null _itemContainerGenerator while receiving an Move action from a generator.");

        var generator = (IItemContainerGenerator)_itemContainerGenerator;
        var toIndex = generator.IndexFromGeneratorPosition(toPos);

        var elements = new UIElement[containerCount];

        for (var i = 0; i < containerCount; i++)
            elements[i] = _uiElementCollection[fromPos.Index + i];

        _uiElementCollection.RemoveRangeInternal(fromPos.Index, containerCount);

        for (var i = 0; i < containerCount; i++) _uiElementCollection.InsertInternal(toIndex + i, elements[i]);
    }

    private void ResetChildren()
    {
        EnsureEmptyChildren(null);
        GenerateChildren();
    }

    private bool GetBoolField(BoolField field)
    {
        return (_boolFieldStore & field) != 0;
    }

    private void SetBoolField(BoolField field, bool value)
    {
        if (value)
            _boolFieldStore |= field;
        else
            _boolFieldStore &= ~field;
    }


    protected internal override void OnVisualChildrenChanged(
        DependencyObject visualAdded,
        DependencyObject visualRemoved)
    {
        if (!IsZStateDirty)
        {
            if (IsZStateDiverse)
            {
                //  if children have different ZIndex values,
                //  then _zLut have to be recomputed
                IsZStateDirty = true;
            }
            else if (visualAdded != null)
            {
                //  if current children have consonant ZIndex values,
                //  then _zLut have to be recomputed, only if the new
                //  child makes z state diverse
                var zNew = (int)visualAdded.GetValue(ZIndexProperty);
                if (zNew != _zConsonant) IsZStateDirty = true;
            }
        }

        base.OnVisualChildrenChanged(visualAdded, visualRemoved);
        // Recompute the zLut array and invalidate children rendering order.
        if (IsZStateDirty)
        {
            RecomputeZState();
            InvalidateZState();
        }
    }

    public static void SetZIndex(UIElement element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(ZIndexProperty, value);
    }

    public static int GetZIndex(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (int)element.GetValue(ZIndexProperty);
    }

    private static void OnZIndexPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var oldValue = (int)e.OldValue;
        var newValue = (int)e.NewValue;

        if (oldValue == newValue)
            return;

        if (d is not UIElement child)
            return;

        if (child.InternalVisualParent is not Panel panel)
            return;


        panel.InvalidateZState();
    }

    internal void InvalidateZState()
    {
        if (!IsZStateDirty
            && _uiElementCollection != null)
            InvalidateZOrder();

        IsZStateDirty = true;
    }

    //  Helper method to update this panel's state related to children rendering order handling
    private void RecomputeZState()
    {
        var count = _uiElementCollection != null ? _uiElementCollection.Count : 0;
        var isDiverse = false;
        var lutRequired = false;
        var zIndexDefaultValue = (int)ZIndexProperty.GetDefaultValue(DependencyObjectType);
        var consonant = zIndexDefaultValue;
        List<long> stableKeyValues = null;

        if (count > 0)
        {
            if (_uiElementCollection[0] != null) consonant = (int)_uiElementCollection[0].GetValue(ZIndexProperty);

            if (count > 1)
            {
                stableKeyValues = new List<long>(count);
                stableKeyValues.Add((long)consonant << 32);

                var prevZ = consonant;

                var i = 1;
                do
                {
                    var z = _uiElementCollection[i] != null
                        ? (int)_uiElementCollection[i].GetValue(ZIndexProperty)
                        : zIndexDefaultValue;

                    //  this way of calculating values of stableKeyValues required to
                    //  1)  workaround the fact that Array.Sort is not stable (does not preserve the original
                    //      order of elements if the keys are equal)
                    //  2)  avoid O(N^2) performance of Array.Sort, which is QuickSort, which is known to become O(N^2)
                    //      on sorting N eqial keys
                    stableKeyValues.Add(((long)z << 32) + i);
                    //  look-up-table is required iff z's are not monotonically increasing function of index.
                    //  in other words if stableKeyValues[i] >= stableKeyValues[i-1] then calculated look-up-table
                    //  is guaranteed to be degenerated...
                    lutRequired |= z < prevZ;
                    prevZ = z;

                    isDiverse |= z != consonant;
                } while (++i < count);
            }
        }

        if (lutRequired)
        {
            stableKeyValues.Sort();

            if (_zLut == null || _zLut.Length != count) _zLut = new int[count];

            for (var i = 0; i < count; ++i) _zLut[i] = (int)(stableKeyValues[i] & 0xffffffff);
        }
        else
        {
            _zLut = null;
        }

        IsZStateDiverse = isDiverse;
        _zConsonant = consonant;
        IsZStateDirty = false;
    }


    [Flags]
    private enum BoolField : byte
    {
        IsZStateDirty = 0x01, //  "1" when Z state needs to be recomputed
        IsZStateDiverse = 0x02, //  "1" when children have different ZIndexProperty values
        IsVirtualizing = 0x04, //  Used by VirtualizingStackPanel
        HasMeasured = 0x08, //  Used by VirtualizingStackPanel
        IsPixelBased = 0x10, //  Used by VirtualizingStackPanel
        InRecyclingMode = 0x20, //  Used by VirtualizingStackPanel
        MustDisableVirtualization = 0x40, //  Used by VirtualizingStackPanel
        MeasureCaches = 0x80 //  Used by VirtualizingStackPanel
    }
}