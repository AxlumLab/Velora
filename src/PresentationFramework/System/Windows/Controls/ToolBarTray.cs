// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.KnownBoxes;
using MS.Internal.Telemetry.PresentationFramework;

// IAddChild, ContentPropertyAttribute

namespace System.Windows.Controls;

[ContentProperty("ToolBars")]
public class ToolBarTray : FrameworkElement, IAddChild
{
    public static readonly DependencyProperty BackgroundProperty =
        Panel.BackgroundProperty.AddOwner(typeof(ToolBarTray),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(
            "Orientation",
            typeof(Orientation),
            typeof(ToolBarTray),
            new FrameworkPropertyMetadata(
                Orientation.Horizontal,
                FrameworkPropertyMetadataOptions.AffectsParentMeasure,
                OnOrientationPropertyChanged),
            ScrollBar.IsValidOrientation);

    public static readonly DependencyProperty IsLockedProperty =
        DependencyProperty.RegisterAttached(
            "IsLocked",
            typeof(bool),
            typeof(ToolBarTray),
            new FrameworkPropertyMetadata(
                BooleanBoxes.FalseBox,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.Inherits));

    private static readonly DependencyObjectType _dType;


    // ToolBarTray generates list of bands depend on ToolBar.Band property.
    // Each band is a list of toolbars sorted by ToolBar.BandIndex property.
    private readonly List<BandInfo> _bands = new(0);
    private bool _bandsDirty = true;
    private ToolBarCollection _toolBarsCollection;


    static ToolBarTray()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ToolBarTray),
            new FrameworkPropertyMetadata(typeof(ToolBarTray)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(ToolBarTray));


        EventManager.RegisterClassHandler(typeof(ToolBarTray), Thumb.DragDeltaEvent,
            new DragDeltaEventHandler(OnThumbDragDelta));
        KeyboardNavigation.ControlTabNavigationProperty.OverrideMetadata(typeof(ToolBarTray),
            new FrameworkPropertyMetadata(KeyboardNavigationMode.Cycle));

        ControlsTraceLogger.AddControl(TelemetryControls.ToolBarTray);
    }

    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }


    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public bool IsLocked
    {
        get => (bool)GetValue(IsLockedProperty);
        set => SetValue(IsLockedProperty, value);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Collection<ToolBar> ToolBars
    {
        get
        {
            _toolBarsCollection ??= new ToolBarCollection(this);

            return _toolBarsCollection;
        }
    }


    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            if (VisualChildrenCount == 0) return EmptyEnumerator.Instance;

            return ToolBars.GetEnumerator();
        }
    }

    protected override int VisualChildrenCount
    {
        get
        {
            if (_toolBarsCollection == null) return 0;

            return _toolBarsCollection.Count;
        }
    }


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;


    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is not ToolBar toolBar)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(ToolBar)),
                nameof(value));

        ToolBars.Add(toolBar);
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    // Then ToolBarTray Orientation is changing we need to invalidate its ToolBars Orientation
    private static void OnOrientationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var toolbarCollection = ((ToolBarTray)d).ToolBars;
        for (var i = 0; i < toolbarCollection.Count; i++) toolbarCollection[i].CoerceValue(ToolBar.OrientationProperty);
    }

    public static void SetIsLocked(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsLockedProperty, value);
    }

    public static bool GetIsLocked(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsLockedProperty);
    }


    protected override void OnRender(DrawingContext dc)
    {
        // Draw background in rectangle inside border.
        var background = Background;
        if (background != null)
            dc.DrawRectangle(background,
                null,
                new Rect(0, 0, RenderSize.Width, RenderSize.Height));
    }

    protected override Size MeasureOverride(Size constraint)
    {
        GenerateBands();

        Size toolBarTrayDesiredSize = new();
        int bandIndex;
        int toolBarIndex;
        var fHorizontal = Orientation == Orientation.Horizontal;
        Size childConstraint = new(double.PositiveInfinity, double.PositiveInfinity);

        for (bandIndex = 0; bandIndex < _bands.Count; bandIndex++)
        {
            // Calculate the available size before we measure the children.
            // remainingLength is the constraint minus sum of all minimum sizes
            var remainingLength = fHorizontal ? constraint.Width : constraint.Height;
            var band = _bands[bandIndex].Band;
            var bandThickness = 0d;
            var bandLength = 0d;
            for (toolBarIndex = 0; toolBarIndex < band.Count; toolBarIndex++)
            {
                var toolBar = band[toolBarIndex];
                remainingLength -= toolBar.MinLength;
                if (DoubleUtil.LessThan(remainingLength, 0))
                {
                    remainingLength = 0;
                    break;
                }
            }

            // Measure all children passing the remainingLength as a constraint
            for (toolBarIndex = 0; toolBarIndex < band.Count; toolBarIndex++)
            {
                var toolBar = band[toolBarIndex];
                remainingLength += toolBar.MinLength;
                if (fHorizontal)
                    childConstraint.Width = remainingLength;
                else
                    childConstraint.Height = remainingLength;
                toolBar.Measure(childConstraint);
                bandThickness = Math.Max(bandThickness,
                    fHorizontal ? toolBar.DesiredSize.Height : toolBar.DesiredSize.Width);
                bandLength += fHorizontal ? toolBar.DesiredSize.Width : toolBar.DesiredSize.Height;
                remainingLength -= fHorizontal ? toolBar.DesiredSize.Width : toolBar.DesiredSize.Height;
                if (DoubleUtil.LessThan(remainingLength, 0)) remainingLength = 0;
            }

            // Store band thickness in the BandInfo property
            _bands[bandIndex].Thickness = bandThickness;

            if (fHorizontal)
            {
                toolBarTrayDesiredSize.Height += bandThickness;
                toolBarTrayDesiredSize.Width = Math.Max(toolBarTrayDesiredSize.Width, bandLength);
            }
            else
            {
                toolBarTrayDesiredSize.Width += bandThickness;
                toolBarTrayDesiredSize.Height = Math.Max(toolBarTrayDesiredSize.Height, bandLength);
            }
        }

        return toolBarTrayDesiredSize;
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        int bandIndex;
        int toolBarIndex;
        var fHorizontal = Orientation == Orientation.Horizontal;
        Rect rcChild = new();

        for (bandIndex = 0; bandIndex < _bands.Count; bandIndex++)
        {
            var band = _bands[bandIndex].Band;

            var bandThickness = _bands[bandIndex].Thickness;

            if (fHorizontal)
                rcChild.X = 0;
            else
                rcChild.Y = 0;

            for (toolBarIndex = 0; toolBarIndex < band.Count; toolBarIndex++)
            {
                var toolBar = band[toolBarIndex];
                Size toolBarArrangeSize = new(fHorizontal ? toolBar.DesiredSize.Width : bandThickness,
                    fHorizontal ? bandThickness : toolBar.DesiredSize.Height);
                rcChild.Size = toolBarArrangeSize;
                toolBar.Arrange(rcChild);
                if (fHorizontal)
                    rcChild.X += toolBarArrangeSize.Width;
                else
                    rcChild.Y += toolBarArrangeSize.Height;
            }

            if (fHorizontal)
                rcChild.Y += bandThickness;
            else
                rcChild.X += bandThickness;
        }

        return arrangeSize;
    }

    protected override Visual GetVisualChild(int index)
    {
        if (_toolBarsCollection == null)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
        return _toolBarsCollection[index];
    }


    // Event handler to listen to thumb events.
    private static void OnThumbDragDelta(object sender, DragDeltaEventArgs e)
    {
        var toolBarTray = (ToolBarTray)sender;

        // Don't move toolbars if IsLocked == true
        if (toolBarTray.IsLocked)
            return;

        toolBarTray.ProcessThumbDragDelta(e);
    }

    private void ProcessThumbDragDelta(DragDeltaEventArgs e)
    {
        // Process thumb event only if Thumb styled parent is a ToolBar under the TollBarTray
        if (e.OriginalSource is Thumb thumb)
            if (thumb.TemplatedParent is ToolBar toolBar && toolBar.Parent == this)
            {
                // _bandsDirty would be true at this time only when a Measure gets
                // skipped between two mouse moves. Ideally that should not happen
                // but VS has proved that it can. Hence making the code more robust.
                // Uncomment the line below if the measure skip issue ever gets fixed.
                // Debug.Assert(!_bandsDirty, "Bands should not be dirty at this point");
                if (_bandsDirty) GenerateBands();

                var fHorizontal = Orientation == Orientation.Horizontal;
                var currentBand = toolBar.Band;
                var pointRelativeToToolBarTray = Mouse.PrimaryDevice.GetPosition(this);
                var pointRelativeToToolBar = TransformPointToToolBar(toolBar, pointRelativeToToolBarTray);
                var hittestBand =
                    GetBandFromOffset(fHorizontal ? pointRelativeToToolBarTray.Y : pointRelativeToToolBarTray.X);
                double newPosition;
                var thumbChange = fHorizontal ? e.HorizontalChange : e.VerticalChange;
                double toolBarPosition;
                if (fHorizontal)
                    toolBarPosition = pointRelativeToToolBarTray.X - pointRelativeToToolBar.X;
                else
                    toolBarPosition = pointRelativeToToolBarTray.Y - pointRelativeToToolBar.Y;
                newPosition = toolBarPosition + thumbChange; // New toolBar position

                // Move within the band
                if (hittestBand == currentBand)
                {
                    var band = _bands[currentBand].Band;
                    var toolBarIndex = toolBar.BandIndex;

                    // Move ToolBar within the band
                    if (DoubleUtil.LessThan(thumbChange, 0)) // Move left/up
                    {
                        var toolBarsTotalMinimum = ToolBarsTotalMinimum(band, 0, toolBarIndex - 1);
                        // Check if minimized toolbars will fit in the range
                        if (DoubleUtil.LessThanOrClose(toolBarsTotalMinimum, newPosition))
                        {
                            ShrinkToolBars(band, 0, toolBarIndex - 1, -thumbChange);
                        }
                        else if (toolBarIndex > 0) // Swap toolbars
                        {
                            var prevToolBar = band[toolBarIndex - 1];
                            var pointRelativeToPreviousToolBar =
                                TransformPointToToolBar(prevToolBar, pointRelativeToToolBarTray);
                            // if pointer in on the left side of previous toolbar
                            if (DoubleUtil.LessThan(
                                    fHorizontal ? pointRelativeToPreviousToolBar.X : pointRelativeToPreviousToolBar.Y,
                                    0))
                            {
                                prevToolBar.BandIndex = toolBarIndex;
                                band[toolBarIndex] = prevToolBar;

                                toolBar.BandIndex = toolBarIndex - 1;
                                band[toolBarIndex - 1] = toolBar;

                                if (toolBarIndex + 1 == band.Count) // If toolBar was the last item in the band
                                    prevToolBar.ClearValue(fHorizontal ? WidthProperty : HeightProperty);
                            }
                            else
                            {
                                // Move to the left/up and shring the other toolbars
                                if (fHorizontal)
                                {
                                    if (DoubleUtil.LessThan(toolBarsTotalMinimum,
                                            pointRelativeToToolBarTray.X - pointRelativeToToolBar.X))
                                        ShrinkToolBars(band, 0, toolBarIndex - 1,
                                            pointRelativeToToolBarTray.X - pointRelativeToToolBar.X -
                                            toolBarsTotalMinimum);
                                }
                                else
                                {
                                    if (DoubleUtil.LessThan(toolBarsTotalMinimum,
                                            pointRelativeToToolBarTray.Y - pointRelativeToToolBar.Y))
                                        ShrinkToolBars(band, 0, toolBarIndex - 1,
                                            pointRelativeToToolBarTray.Y - pointRelativeToToolBar.Y -
                                            toolBarsTotalMinimum);
                                }
                            }
                        }
                    }
                    else // Move right/down
                    {
                        var toolBarsTotalMaximum = ToolBarsTotalMaximum(band, 0, toolBarIndex - 1);

                        if (DoubleUtil.GreaterThan(toolBarsTotalMaximum, newPosition))
                        {
                            ExpandToolBars(band, 0, toolBarIndex - 1, thumbChange);
                        }
                        else
                        {
                            if (toolBarIndex < band.Count - 1) // Swap toolbars
                            {
                                var nextToolBar = band[toolBarIndex + 1];
                                var pointRelativeToNextToolBar =
                                    TransformPointToToolBar(nextToolBar, pointRelativeToToolBarTray);
                                // if pointer in on the right side of next toolbar
                                if (DoubleUtil.GreaterThanOrClose(
                                        fHorizontal ? pointRelativeToNextToolBar.X : pointRelativeToNextToolBar.Y, 0))
                                {
                                    nextToolBar.BandIndex = toolBarIndex;
                                    band[toolBarIndex] = nextToolBar;

                                    toolBar.BandIndex = toolBarIndex + 1;
                                    band[toolBarIndex + 1] = toolBar;
                                    if (toolBarIndex + 2 == band.Count) // If toolBar becomes the last item in the band
                                        toolBar.ClearValue(fHorizontal ? WidthProperty : HeightProperty);
                                }
                                else
                                {
                                    ExpandToolBars(band, 0, toolBarIndex - 1, thumbChange);
                                }
                            }
                            else
                            {
                                ExpandToolBars(band, 0, toolBarIndex - 1, thumbChange);
                            }
                        }
                    }
                }
                else // Move ToolBar to another band
                {
                    _bandsDirty = true;
                    toolBar.Band = hittestBand;
                    toolBar.ClearValue(fHorizontal ? WidthProperty : HeightProperty);

                    // move to another existing band
                    if (hittestBand >= 0 && hittestBand < _bands.Count) MoveToolBar(toolBar, hittestBand, newPosition);

                    var oldBand = _bands[currentBand].Band;
                    // currentBand should restore sizes to Auto
                    for (var i = 0; i < oldBand.Count; i++)
                    {
                        var currentToolBar = oldBand[i];
                        currentToolBar.ClearValue(fHorizontal ? WidthProperty : HeightProperty);
                    }
                }

                e.Handled = true;
            }
    }

    private Point TransformPointToToolBar(ToolBar toolBar, Point point)
    {
        var p = point;
        var transform = TransformToDescendant(toolBar);
        transform?.TryTransform(point, out p);
        return p;
    }

    private void ShrinkToolBars(List<ToolBar> band, int startIndex, int endIndex, double shrinkAmount)
    {
        if (Orientation == Orientation.Horizontal)
            for (var i = endIndex; i >= startIndex; i--)
            {
                var toolBar = band[i];
                if (DoubleUtil.GreaterThanOrClose(toolBar.RenderSize.Width - shrinkAmount, toolBar.MinLength))
                {
                    toolBar.Width = toolBar.RenderSize.Width - shrinkAmount;
                    break;
                }

                toolBar.Width = toolBar.MinLength;
                shrinkAmount -= toolBar.RenderSize.Width - toolBar.MinLength;
            }
        else
            for (var i = endIndex; i >= startIndex; i--)
            {
                var toolBar = band[i];
                if (DoubleUtil.GreaterThanOrClose(toolBar.RenderSize.Height - shrinkAmount, toolBar.MinLength))
                {
                    toolBar.Height = toolBar.RenderSize.Height - shrinkAmount;
                    break;
                }

                toolBar.Height = toolBar.MinLength;
                shrinkAmount -= toolBar.RenderSize.Height - toolBar.MinLength;
            }
    }

    private double ToolBarsTotalMinimum(List<ToolBar> band, int startIndex, int endIndex)
    {
        var totalMinLenght = 0d;
        for (var i = startIndex; i <= endIndex; i++) totalMinLenght += band[i].MinLength;
        return totalMinLenght;
    }

    private void ExpandToolBars(List<ToolBar> band, int startIndex, int endIndex, double expandAmount)
    {
        if (Orientation == Orientation.Horizontal)
            for (var i = endIndex; i >= startIndex; i--)
            {
                var toolBar = band[i];
                if (DoubleUtil.LessThanOrClose(toolBar.RenderSize.Width + expandAmount, toolBar.MaxLength))
                {
                    toolBar.Width = toolBar.RenderSize.Width + expandAmount;
                    break;
                }

                toolBar.Width = toolBar.MaxLength;
                expandAmount -= toolBar.MaxLength - toolBar.RenderSize.Width;
            }
        else
            for (var i = endIndex; i >= startIndex; i--)
            {
                var toolBar = band[i];
                if (DoubleUtil.LessThanOrClose(toolBar.RenderSize.Height + expandAmount, toolBar.MaxLength))
                {
                    toolBar.Height = toolBar.RenderSize.Height + expandAmount;
                    break;
                }

                toolBar.Height = toolBar.MaxLength;
                expandAmount -= toolBar.MaxLength - toolBar.RenderSize.Height;
            }
    }

    private double ToolBarsTotalMaximum(List<ToolBar> band, int startIndex, int endIndex)
    {
        var totalMaxLength = 0d;
        for (var i = startIndex; i <= endIndex; i++) totalMaxLength += band[i].MaxLength;
        return totalMaxLength;
    }

    private void MoveToolBar(ToolBar toolBar, int newBandNumber, double position)
    {
        int i;
        var fHorizontal = Orientation == Orientation.Horizontal;

        var newBand = _bands[newBandNumber].Band;
        // calculate the new BandIndex where toolBar should insert
        // calculate Width (layout) of the items before the toolBar
        if (DoubleUtil.LessThanOrClose(position, 0))
        {
            toolBar.BandIndex = -1; // This will position toolBar at the first place
        }
        else
        {
            var toolBarOffset = 0d;
            var newToolBarIndex = -1;
            for (i = 0; i < newBand.Count; i++)
            {
                var currentToolBar = newBand[i];
                if (newToolBarIndex == -1)
                {
                    toolBarOffset +=
                        fHorizontal
                            ? currentToolBar.RenderSize.Width
                            : currentToolBar.RenderSize.Height; // points at the end of currentToolBar
                    if (DoubleUtil.GreaterThan(toolBarOffset, position))
                    {
                        newToolBarIndex = i + 1;
                        toolBar.BandIndex = newToolBarIndex;
                        // Update the currentToolBar width
                        if (fHorizontal)
                            currentToolBar.Width = Math.Max(currentToolBar.MinLength,
                                currentToolBar.RenderSize.Width - toolBarOffset + position);
                        else
                            currentToolBar.Height = Math.Max(currentToolBar.MinLength,
                                currentToolBar.RenderSize.Height - toolBarOffset + position);
                    }
                }
                else // After we insert the toolBar we need to increase the indexes
                {
                    currentToolBar.BandIndex = i + 1;
                }
            }

            if (newToolBarIndex == -1) toolBar.BandIndex = i;
        }
    }

    private int GetBandFromOffset(double toolBarOffset)
    {
        if (DoubleUtil.LessThan(toolBarOffset, 0))
            return -1;

        var bandOffset = 0d;
        for (var i = 0; i < _bands.Count; i++)
        {
            bandOffset += _bands[i].Thickness;
            if (DoubleUtil.GreaterThan(bandOffset, toolBarOffset))
                return i;
        }

        return _bands.Count;
    }


    // Generate all bands and normalize Band and BandIndex properties
    private void GenerateBands()
    {
        if (!IsBandsDirty())
            return;

        var toolbarCollection = ToolBars;

        _bands.Clear();
        for (var i = 0; i < toolbarCollection.Count; i++) InsertBand(toolbarCollection[i], i);

        // Normalize bands (make Band and BandIndex property 0,1,2,...)
        for (var bandIndex = 0; bandIndex < _bands.Count; bandIndex++)
        {
            var band = _bands[bandIndex].Band;
            for (var toolBarIndex = 0; toolBarIndex < band.Count; toolBarIndex++)
            {
                var toolBar = band[toolBarIndex];
                // This will cause measure/arrange if some property changes
                toolBar.Band = bandIndex;
                toolBar.BandIndex = toolBarIndex;
            }
        }

        _bandsDirty = false;
    }

    // Verify is all toolbars are normalized (sorted in _bands by Band and BandIndex properties)
    private bool IsBandsDirty()
    {
        if (_bandsDirty)
            return true;

        var totalNumber = 0;
        var toolbarCollection = ToolBars;
        for (var bandIndex = 0; bandIndex < _bands.Count; bandIndex++)
        {
            var band = _bands[bandIndex].Band;
            for (var toolBarIndex = 0; toolBarIndex < band.Count; toolBarIndex++)
            {
                var toolBar = band[toolBarIndex];
                if (toolBar.Band != bandIndex || toolBar.BandIndex != toolBarIndex ||
                    !toolbarCollection.Contains(toolBar))
                    return true;
            }

            totalNumber += band.Count;
        }

        return totalNumber != toolbarCollection.Count;
    }

    // if toolBar.Band does not exist in bands collection when we create a new band
    private void InsertBand(ToolBar toolBar, int toolBarIndex)
    {
        var bandNumber = toolBar.Band;
        for (var i = 0; i < _bands.Count; i++)
        {
            var currentBandNumber = _bands[i].Band[0].Band;
            if (bandNumber == currentBandNumber)
                return;
            if (bandNumber < currentBandNumber)
            {
                // Band number does not exist - Insert
                _bands.Insert(i, CreateBand(toolBarIndex));
                return;
            }
        }

        // Band number does not exist - Add band at trhe end
        _bands.Add(CreateBand(toolBarIndex));
    }

    // Create new band and add all toolbars with the same Band and toolbar with index startIndex
    private BandInfo CreateBand(int startIndex)
    {
        var toolbarCollection = ToolBars;
        BandInfo bandInfo = new();
        var toolBar = toolbarCollection[startIndex];
        bandInfo.Band.Add(toolBar);
        var bandNumber = toolBar.Band;
        for (var i = startIndex + 1; i < toolbarCollection.Count; i++)
        {
            toolBar = toolbarCollection[i];
            if (bandNumber == toolBar.Band)
                InsertToolBar(toolBar, bandInfo.Band);
        }

        return bandInfo;
    }

    // Insert toolbar into band list so band remains sorted
    private void InsertToolBar(ToolBar toolBar, List<ToolBar> band)
    {
        for (var i = 0; i < band.Count; i++)
            if (toolBar.BandIndex < band[i].BandIndex)
            {
                band.Insert(i, toolBar);
                return;
            }

        band.Add(toolBar);
    }

    private class ToolBarCollection : Collection<ToolBar>
    {
        // Ref to a visual/logical ToolBarTray parent
        private readonly ToolBarTray _parent;

        public ToolBarCollection(ToolBarTray parent)
        {
            _parent = parent;
        }

        protected override void InsertItem(int index, ToolBar toolBar)
        {
            base.InsertItem(index, toolBar);

            _parent.AddLogicalChild(toolBar);
            _parent.AddVisualChild(toolBar);
            _parent.InvalidateMeasure();
        }

        protected override void SetItem(int index, ToolBar toolBar)
        {
            var currentToolBar = Items[index];
            if (toolBar != currentToolBar)
            {
                base.SetItem(index, toolBar);

                // remove old item visual and logical links
                _parent.RemoveVisualChild(currentToolBar);
                _parent.RemoveLogicalChild(currentToolBar);

                // add new item visual and logical links
                _parent.AddLogicalChild(toolBar);
                _parent.AddVisualChild(toolBar);
                _parent.InvalidateMeasure();
            }
        }

        protected override void RemoveItem(int index)
        {
            var currentToolBar = this[index];
            base.RemoveItem(index);

            // remove old item visual and logical links
            _parent.RemoveVisualChild(currentToolBar);
            _parent.RemoveLogicalChild(currentToolBar);
            _parent.InvalidateMeasure();
        }

        protected override void ClearItems()
        {
            var count = Count;
            if (count > 0)
            {
                for (var i = 0; i < count; i++)
                {
                    var currentToolBar = this[i];
                    _parent.RemoveVisualChild(currentToolBar);
                    _parent.RemoveLogicalChild(currentToolBar);
                }

                _parent.InvalidateMeasure();
            }

            base.ClearItems();
        }
    }


    private class BandInfo
    {
        public List<ToolBar> Band { get; } = new();

        public double Thickness { get; set; }
    }
}