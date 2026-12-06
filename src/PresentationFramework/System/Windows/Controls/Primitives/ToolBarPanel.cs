// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.Specialized;
using System.Windows.Data;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Controls.Primitives;

// There is no need for this panel to be a StackPanel.
public class ToolBarPanel : StackPanel
{
    static ToolBarPanel()
    {
        ControlsTraceLogger.AddControl(TelemetryControls.ToolBarPanel);
    }


    internal double MinLength { get; private set; }

    internal double MaxLength { get; private set; }


    private ToolBar ToolBar => TemplatedParent as ToolBar;

    private ToolBarOverflowPanel ToolBarOverflowPanel
    {
        get
        {
            var tb = ToolBar;
            return tb?.ToolBarOverflowPanel;
        }
    }

    // Accessed by ToolBarOverflowPanel
    internal List<UIElement> GeneratedItemsCollection { get; private set; }

    private bool MeasureGeneratedItems(bool asNeededPass, Size constraint, bool horizontal, double maxExtent,
        ref Size panelDesiredSize, out double overflowExtent)
    {
        var overflowPanel = ToolBarOverflowPanel;
        var sendToOverflow = false; // Becomes true when the first AsNeeded does not fit
        var hasOverflowItems = false;
        var overflowNeedsInvalidation = false;
        overflowExtent = 0.0;
        var children = InternalChildren;
        var childrenCount = children.Count;
        var childrenIndex = 0;

        for (var i = 0; i < GeneratedItemsCollection.Count; i++)
        {
            var child = GeneratedItemsCollection[i];
            var overflowMode = ToolBar.GetOverflowMode(child);
            var asNeededMode = overflowMode == OverflowMode.AsNeeded;

            // MeasureGeneratedItems is called twice to do a complete measure.
            // The first pass measures Always and Never items -- items that
            // are guaranteed to be or not to be in the overflow menu.
            // The second pass measures AsNeeded items and determines whether
            // there is enough room for them in the main bar or if they should
            // be placed in the overflow menu.
            // Check here whether the overflow mode matches a mode we should be
            // examining in this pass.
            if (asNeededMode == asNeededPass)
            {
                var visualParent = VisualTreeHelper.GetParent(child);

                // In non-Always overflow modes, measure for main bar placement.
                if (overflowMode != OverflowMode.Always && !sendToOverflow)
                {
                    // Children may change their size depending on whether they are in the overflow
                    // menu or not. Ensure that when we measure, we are using the main bar size.
                    // If the item goes to overflow, this property will be updated later in this loop
                    // when it is removed from the visual tree.
                    ToolBar.SetIsOverflowItem(child, BooleanBoxes.FalseBox);
                    child.Measure(constraint);
                    var childDesiredSize = child.DesiredSize;

                    // If the child is an AsNeeded, check if it fits. If it doesn't then
                    // this child and all subsequent AsNeeded children should be sent
                    // to the overflow menu.
                    if (asNeededMode)
                    {
                        double newExtent;
                        if (horizontal)
                            newExtent = childDesiredSize.Width + panelDesiredSize.Width;
                        else
                            newExtent = childDesiredSize.Height + panelDesiredSize.Height;
                        if (DoubleUtil.GreaterThan(newExtent, maxExtent))
                            // It doesn't fit, send to overflow
                            sendToOverflow = true;
                    }

                    // The child has been validated as belonging in the main bar.
                    // Update the panel desired size dimensions, and ensure the child
                    // is in the main bar's visual tree.
                    if (!sendToOverflow)
                    {
                        if (horizontal)
                        {
                            panelDesiredSize.Width += childDesiredSize.Width;
                            panelDesiredSize.Height = Math.Max(panelDesiredSize.Height, childDesiredSize.Height);
                        }
                        else
                        {
                            panelDesiredSize.Width = Math.Max(panelDesiredSize.Width, childDesiredSize.Width);
                            panelDesiredSize.Height += childDesiredSize.Height;
                        }

                        if (visualParent != this)
                        {
                            if (visualParent == overflowPanel && overflowPanel != null)
                                overflowPanel.Children.Remove(child);

                            if (childrenIndex < childrenCount)
                                children.InsertInternal(childrenIndex, child);
                            else
                                children.AddInternal(child);
                            childrenCount++;
                        }

                        Debug.Assert(children[childrenIndex] == child,
                            "InternalChildren is out of sync with _generatedItemsCollection.");
                        childrenIndex++;
                    }
                }

                // The child should go to the overflow menu
                if (overflowMode == OverflowMode.Always || sendToOverflow)
                {
                    hasOverflowItems = true;

                    // If a child is in the overflow menu, we don't want to keep measuring.
                    // However, we need to calculate the MaxLength as well as set the desired height
                    // correctly. Thus, we will use the DesiredSize of the child. There is a problem
                    // that can occur if the child changes size while in the overflow menu and
                    // was recently displayed. It will be measure clean, yet its DesiredSize
                    // will not be accurate for the MaxLength calculation.
                    if (child.MeasureDirty)
                    {
                        // Set this temporarily in case the size is different while in the overflow area
                        ToolBar.SetIsOverflowItem(child, BooleanBoxes.FalseBox);
                        child.Measure(constraint);
                    }

                    // Even when in the overflow, we need two pieces of information:
                    // 1. We need to continue to track the maximum size of the non-logical direction
                    //    (i.e. height in horizontal bars). This way, ToolBars with everything in
                    //    the overflow will still have some height.
                    // 2. We want to track how much of the space we saved by placing the child in
                    //    the overflow menu. This is used to calculate MinLength and MaxLength.
                    var childDesiredSize = child.DesiredSize;
                    if (horizontal)
                    {
                        overflowExtent += childDesiredSize.Width;
                        panelDesiredSize.Height = Math.Max(panelDesiredSize.Height, childDesiredSize.Height);
                    }
                    else
                    {
                        overflowExtent += childDesiredSize.Height;
                        panelDesiredSize.Width = Math.Max(panelDesiredSize.Width, childDesiredSize.Width);
                    }

                    // Set the flag to indicate that the child is in the overflow menu
                    ToolBar.SetIsOverflowItem(child, BooleanBoxes.TrueBox);

                    // If the child is in this panel's visual tree, remove it.
                    if (visualParent == this)
                    {
                        Debug.Assert(children[childrenIndex] == child,
                            "InternalChildren is out of sync with _generatedItemsCollection.");
                        children.RemoveNoVerify(child);
                        childrenCount--;
                        overflowNeedsInvalidation = true;
                    }
                    // If the child isnt connected to the visual tree, notify the overflow panel to pick it up.
                    else if (visualParent == null)
                    {
                        overflowNeedsInvalidation = true;
                    }
                }
            }
            else
            {
                // We are not measure this child in this pass. Update the index into the
                // visual children collection.
                if (childrenIndex < childrenCount && children[childrenIndex] == child) childrenIndex++;
            }
        }

        // A child was added to the overflow panel, but since we don't add it
        // to the overflow panel's visual collection until that panel's measure
        // pass, we need to mark it as measure dirty.
        if (overflowNeedsInvalidation && overflowPanel != null) overflowPanel.InvalidateMeasure();

        return hasOverflowItems;
    }

    protected override Size MeasureOverride(Size constraint)
    {
        Size stackDesiredSize = new();

        if (IsItemsHost)
        {
            var layoutSlotSize = constraint;
            double maxExtent;
            var horizontal = Orientation == Orientation.Horizontal;

            if (horizontal)
            {
                layoutSlotSize.Width = double.PositiveInfinity;
                maxExtent = constraint.Width;
            }
            else
            {
                layoutSlotSize.Height = double.PositiveInfinity;
                maxExtent = constraint.Height;
            }

            // This first call will measure all of the non-AsNeeded elements (i.e. we know
            // whether they're going into the overflow or not.
            // overflowExtent will be the size of the Always elements, which is not actually
            // needed for subsequent calculations.
            var hasAlwaysOverflowItems = MeasureGeneratedItems( /* asNeeded = */ false, layoutSlotSize, horizontal,
                maxExtent, ref stackDesiredSize, out var overflowExtent);

            // At this point, the desired size is the minimum size of the ToolBar.
            MinLength = horizontal ? stackDesiredSize.Width : stackDesiredSize.Height;

            // This second call will measure all of the AsNeeded elements and place
            // them in the appropriate location.
            var hasAsNeededOverflowItems = MeasureGeneratedItems( /* asNeeded = */ true, layoutSlotSize, horizontal,
                maxExtent, ref stackDesiredSize, out overflowExtent);

            // At this point, the desired size is complete. The desired size plus overflowExtent
            // is the maximum size of the ToolBar.
            MaxLength = (horizontal ? stackDesiredSize.Width : stackDesiredSize.Height) + overflowExtent;

            var toolbar = ToolBar;
            toolbar?.SetValue(ToolBar.HasOverflowItemsPropertyKey, hasAlwaysOverflowItems || hasAsNeededOverflowItems);
        }
        else
        {
            stackDesiredSize = base.MeasureOverride(constraint);
        }

        return stackDesiredSize;
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var children = InternalChildren;
        var fHorizontal = Orientation == Orientation.Horizontal;
        Rect rcChild = new(arrangeSize);
        var previousChildSize = 0.0d;

        //
        // Arrange and Position Children.
        //
        for (int i = 0, count = children.Count; i < count; ++i)
        {
            var child = children[i];

            if (fHorizontal)
            {
                rcChild.X += previousChildSize;
                previousChildSize = child.DesiredSize.Width;
                rcChild.Width = previousChildSize;
                rcChild.Height = Math.Max(arrangeSize.Height, child.DesiredSize.Height);
            }
            else
            {
                rcChild.Y += previousChildSize;
                previousChildSize = child.DesiredSize.Height;
                rcChild.Height = previousChildSize;
                rcChild.Width = Math.Max(arrangeSize.Width, child.DesiredSize.Width);
            }

            child.Arrange(rcChild);
        }

        return arrangeSize;
    }

    internal override void OnPreApplyTemplate()
    {
        base.OnPreApplyTemplate();

        if (TemplatedParent is ToolBar && !HasNonDefaultValue(OrientationProperty))
        {
            Binding binding = new()
            {
                RelativeSource = RelativeSource.TemplatedParent,
                Path = new PropertyPath(ToolBar.OrientationProperty)
            };
            SetBinding(OrientationProperty, binding);
        }
    }


    internal override void GenerateChildren()
    {
        base.GenerateChildren();

        // This could re-enter InternalChildren, but after base.GenerateChildren, the collection
        // should be fully instantiated and ready to go.
        var children = InternalChildren;
        if (GeneratedItemsCollection == null)
            GeneratedItemsCollection = new List<UIElement>(children.Count);
        else
            GeneratedItemsCollection.Clear();

        var overflowPanel = ToolBarOverflowPanel;
        if (overflowPanel != null)
        {
            overflowPanel.Children.Clear();
            overflowPanel.InvalidateMeasure();
        }

        var childrenCount = children.Count;
        for (var i = 0; i < childrenCount; i++)
        {
            var child = children[i];

            // Reset the overflow decision. This will be re-evaluated on the next measure
            // by ToolBarPanel.MeasureOverride.
            ToolBar.SetIsOverflowItem(child, BooleanBoxes.FalseBox);

            GeneratedItemsCollection.Add(child);
        }
    }

    // This method returns a bool to indicate if or not the panel layout is affected by this collection change
    internal override bool OnItemsChangedInternal(object sender, ItemsChangedEventArgs args)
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
                base.OnItemsChangedInternal(sender, args);
                break;
        }

        return true;
    }

    private void AddChildren(GeneratorPosition pos, int itemCount)
    {
        var generator = Generator;
        using (generator.StartAt(pos, GeneratorDirection.Forward))
        {
            for (var i = 0; i < itemCount; i++)
                if (generator.GenerateNext() is UIElement e)
                {
                    GeneratedItemsCollection.Insert(pos.Index + 1 + i, e);
                    generator.PrepareItemContainer(e);
                }
                else
                {
                    var icg = Generator as ItemContainerGenerator;
                    icg?.Verify();
                }
        }
    }

    private void RemoveChild(UIElement child)
    {
        var visualParent = VisualTreeHelper.GetParent(child);

        if (visualParent == this)
        {
            InternalChildren.RemoveInternal(child);
        }
        else
        {
            var overflowPanel = ToolBarOverflowPanel;
            if (visualParent == overflowPanel && overflowPanel != null) overflowPanel.Children.Remove(child);
        }
    }

    private void RemoveChildren(GeneratorPosition pos, int containerCount)
    {
        for (var i = 0; i < containerCount; i++) RemoveChild(GeneratedItemsCollection[pos.Index + i]);

        GeneratedItemsCollection.RemoveRange(pos.Index, containerCount);
    }

    private void ReplaceChildren(GeneratorPosition pos, int itemCount, int containerCount)
    {
        Debug.Assert(itemCount == containerCount, "ToolBarPanel expects Replace to affect only realized containers");

        var generator = Generator;
        using (generator.StartAt(pos, GeneratorDirection.Forward, true))
        {
            for (var i = 0; i < itemCount; i++)
            {
                var e = generator.GenerateNext(out var isNewlyRealized) as UIElement;

                Debug.Assert(e != null && !isNewlyRealized,
                    "ToolBarPanel expects Replace to affect only realized containers");
                if (e != null && !isNewlyRealized)
                {
                    RemoveChild(GeneratedItemsCollection[pos.Index + i]);
                    GeneratedItemsCollection[pos.Index + i] = e;
                    generator.PrepareItemContainer(e);
                }
                else
                {
                    var icg = Generator as ItemContainerGenerator;
                    icg?.Verify();
                }
            }
        }
    }

    private void MoveChildren(GeneratorPosition fromPos, GeneratorPosition toPos, int containerCount)
    {
        if (fromPos == toPos)
            return;

        var generator = Generator;
        var toIndex = generator.IndexFromGeneratorPosition(toPos);

        var elements = new UIElement[containerCount];

        for (var i = 0; i < containerCount; i++)
        {
            var child = GeneratedItemsCollection[fromPos.Index + i];
            RemoveChild(child);
            elements[i] = child;
        }

        GeneratedItemsCollection.RemoveRange(fromPos.Index, containerCount);

        for (var i = 0; i < containerCount; i++) GeneratedItemsCollection.Insert(toIndex + i, elements[i]);
    }
}