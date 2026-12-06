// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: 
//
//              See spec at: AdornerLayer Spec.htm
// 

using System.Collections;
using System.Collections.Specialized;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Controls;
using MS.Internal.Media;

namespace System.Windows.Documents;

public class AdornerLayer : FrameworkElement
{
    private const int DefaultZOrder = int.MaxValue;
    private readonly VisualCollection _children;


    private readonly SortedList _zOrderMap = new(10);


    internal AdornerLayer() : this(Dispatcher.CurrentDispatcher)
    {
    }

    internal AdornerLayer(Dispatcher context)
    {
        ArgumentNullException.ThrowIfNull(context);

        LayoutUpdated += OnLayoutUpdated;
        _children = new VisualCollection(this);
    }


    protected override int VisualChildrenCount =>
        //_children cannot be null as its initialized in the constructor
        _children.Count;

    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            if (VisualChildrenCount == 0) return EmptyEnumerator.Instance;

            return _children.GetEnumerator();
        }
    }


    internal HybridDictionary ElementMap { get; } = new(10);

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 4;


    public void Add(Adorner adorner)
    {
        Add(adorner, DefaultZOrder);
    }

    public void Remove(Adorner adorner)
    {
        ArgumentNullException.ThrowIfNull(adorner);

        if (ElementMap[adorner.AdornedElement] is not ArrayList adornerInfos)
            // We currently allow adorners to be added on elements that can't be adorned, then
            // throw those away later without notifying anyone.  Consequently, Remove() shouldn't throw.
            return;
        var adornerInfo = GetAdornerInfo(adornerInfos, adorner);
        if (adornerInfo == null)
            // We currently allow adorners to be added on elements that can't be adorned, then
            // throw those away later without notifying anyone.  Consequently, Remove() shouldn't throw.
            return;

        RemoveAdornerInfo(ElementMap, adorner, adorner.AdornedElement);
        RemoveAdornerInfo(_zOrderMap, adorner, adornerInfo.ZOrder);
        _children.Remove(adorner);
        RemoveLogicalChild(adorner);
    }

    public void Update()
    {
        foreach (UIElement key in ElementMap.Keys)
        {
            var adornerInfos = (ArrayList)ElementMap[key];
            var i = 0;

            if (adornerInfos != null)
                while (i < adornerInfos.Count)
                    InvalidateAdorner((AdornerInfo)adornerInfos[i++]);
        }

        UpdateAdorner(null);
    }

    public void Update(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);


        if (ElementMap[element] is not ArrayList adornerInfos)
            throw new InvalidOperationException(SR.AdornedElementNotFound);

        var i = 0;

        while (i < adornerInfos.Count) InvalidateAdorner((AdornerInfo)adornerInfos[i++]);

        UpdateAdorner(element);
    }

    public Adorner[] GetAdorners(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);


        if (ElementMap[element] is not ArrayList adornerInfos || adornerInfos.Count == 0)
            return null;

        var adorners = new Adorner[adornerInfos.Count];

        for (var i = 0; i < adornerInfos.Count; i++)
            adorners[i] = ((AdornerInfo)adornerInfos[i]).Adorner;

        return adorners;
    }

    public AdornerHitTestResult AdornerHitTest(Point point)
    {
        var result = VisualTreeUtils.AsNearestPointHitTestResult(VisualTreeHelper.HitTest(this, point, false));

        if (result != null && result.VisualHit != null)
        {
            var visual = result.VisualHit;

            while (visual != this)
            {
                if (visual is Adorner)
                    return new AdornerHitTestResult(result.VisualHit, result.PointHit, visual as Adorner);

                // we intentionally separate adorners from spanning 3D boundaries
                // and if the parent is ever 3D there was a mistake
                visual = (Visual)VisualTreeHelper.GetParent(visual);
            }

            return null;
        }

        return null;
    }

    public static AdornerLayer GetAdornerLayer(Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);

        var parent = VisualTreeHelper.GetParent(visual) as Visual;

        while (parent != null)
        {
            if (parent is AdornerDecorator)
                return ((AdornerDecorator)parent).AdornerLayer;
            if (parent is ScrollContentPresenter)
                return ((ScrollContentPresenter)parent).AdornerLayer;

            parent = VisualTreeHelper.GetParent(parent) as Visual;
        }

        return null;
    }

    protected override Visual GetVisualChild(int index)
    {
        //_children cannot be null as its initialized in the constructor
        // index range check done by VisualCollection        
        return _children[index];
    }

    protected override Size MeasureOverride(Size constraint)
    {
        // Not using an enumerator because the list can be modified during the loop when we call out.
        var zOrderMapEntries = new DictionaryEntry[_zOrderMap.Count];
        _zOrderMap.CopyTo(zOrderMapEntries, 0);

        for (var i = 0; i < zOrderMapEntries.Length; i++)
        {
            var adornerInfos = (ArrayList)zOrderMapEntries[i].Value;
            Debug.Assert(adornerInfos != null, "No adorners found for element in AdornerLayer._zOrderMap");

            var j = 0;
            while (j < adornerInfos.Count)
            {
                var adornerInfo = (AdornerInfo)adornerInfos[j++];
                adornerInfo.Adorner.Measure(constraint);
            }
        }

        // Returning 0,0 prevents an invalidation of Measure for AdornerLayer from unnecessarily dirtying the parent.
        return new Size();
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        // Not using an enumerator because the list can be modified during the loop when we call out.
        var zOrderMapEntries = new DictionaryEntry[_zOrderMap.Count];
        _zOrderMap.CopyTo(zOrderMapEntries, 0);

        for (var i = 0; i < zOrderMapEntries.Length; i++)
        {
            var adornerInfos = (ArrayList)zOrderMapEntries[i].Value;

            Debug.Assert(adornerInfos != null, "No adorners found for element in AdornerLayer._zOrderMap");

            var j = 0;
            while (j < adornerInfos.Count)
            {
                var adornerInfo = (AdornerInfo)adornerInfos[j++];

                if (!adornerInfo.Adorner.IsArrangeValid) // optimization
                {
                    // We're dependent on Arrange to get the rendersize of the adorner, so Arrange before
                    // doing our transform magic.
                    adornerInfo.Adorner.Arrange(new Rect(new Point(), adornerInfo.Adorner.DesiredSize));
                    var proposedTransform = adornerInfo.Adorner.GetDesiredTransform(adornerInfo.Transform);
                    var adornerTransform = GetProposedTransform(adornerInfo.Adorner, proposedTransform);

                    var index = _children.IndexOf(adornerInfo.Adorner);

                    if (index >= 0)
                    {
                        // Get the matrix transform out, skip all non affine transforms
                        var transform = adornerTransform?.AffineTransform;

                        ((Adorner)_children[index]).AdornerTransform = transform;
                    }
                }

                if (adornerInfo.Adorner.IsClipEnabled)
                    adornerInfo.Adorner.AdornerClip = adornerInfo.Clip;
                else if (adornerInfo.Adorner.AdornerClip != null) adornerInfo.Adorner.AdornerClip = null;
            }
        }

        return finalSize;
    }


    internal void Add(Adorner adorner, int zOrder)
    {
        ArgumentNullException.ThrowIfNull(adorner);

        AdornerInfo adornerInfo = new(adorner)
        {
            ZOrder = zOrder
        };

        AddAdornerInfo(ElementMap, adornerInfo, adorner.AdornedElement);

        AddAdornerToVisualTree(adornerInfo, zOrder);

        AddLogicalChild(adorner);

        UpdateAdorner(adorner.AdornedElement);
    }

    internal void InvalidateAdorner(AdornerInfo adornerInfo)
    {
        Debug.Assert(adornerInfo != null, "Adorner should not be null");
        adornerInfo.Adorner.InvalidateMeasure();
        adornerInfo.Adorner.InvalidateVisual();
        adornerInfo.RenderSize = new Size(double.NaN, double.NaN);
        adornerInfo.Transform = null;
    }

    internal void OnLayoutUpdated(object sender, EventArgs args)
    {
        if (ElementMap.Count == 0)
            return;

        UpdateAdorner(null);
    }

    internal void SetAdornerZOrder(Adorner adorner, int zOrder)
    {
        if (ElementMap[adorner.AdornedElement] is not ArrayList adornerInfos)
            throw new InvalidOperationException(SR.AdornedElementNotFound);
        var adornerInfo = GetAdornerInfo(adornerInfos, adorner);
        if (adornerInfo == null) throw new InvalidOperationException(SR.AdornerNotFound);

        RemoveAdornerInfo(_zOrderMap, adorner, adornerInfo.ZOrder);
        _children.Remove(adorner);
        adornerInfo.ZOrder = zOrder;
        AddAdornerToVisualTree(adornerInfo, zOrder);
        InvalidateAdorner(adornerInfo);
        UpdateAdorner(adorner.AdornedElement);
    }

    internal int GetAdornerZOrder(Adorner adorner)
    {
        if (ElementMap[adorner.AdornedElement] is not ArrayList adornerInfos)
            throw new InvalidOperationException(SR.AdornedElementNotFound);
        var adornerInfo = GetAdornerInfo(adornerInfos, adorner);
        if (adornerInfo == null) throw new InvalidOperationException(SR.AdornerNotFound);

        return adornerInfo.ZOrder;
    }


    private void AddAdornerToVisualTree(AdornerInfo adornerInfo, int zOrder)
    {
        var adorner = adornerInfo.Adorner;
        Debug.Assert(adorner != null);

        AddAdornerInfo(_zOrderMap, adornerInfo, zOrder);

        // We've already added the adorner to the zOrderMap, so we can't get null back
        var adornerInfos = (ArrayList)_zOrderMap[zOrder];
        if (adornerInfos.Count > 1)
        {
            // The easy case.  Find the index of the adorner immediately in front of the
            // new one and insert the new one after it.
            var index = adornerInfos.IndexOf(adornerInfo);
            var insertionIndex = _children.IndexOf(((AdornerInfo)adornerInfos[index - 1]).Adorner) + 1;
            _children.Insert(insertionIndex, adorner);
        }
        else
        {
            // The hard case.  Find the set of adorners with the closest, but lower, zOrder.
            var keys = _zOrderMap.GetKeyList();
            var index = keys.IndexOf(zOrder) - 1;
            if (index < 0)
            {
                // nothing's lower than the new adorner.  Make it the first child.
                _children.Insert(0, adorner);
            }
            else
            {
                // find the last adorner at this zOrder and add the new one after it.
                adornerInfos = (ArrayList)_zOrderMap[keys[index]];
                var insertionIndex = _children.IndexOf(((AdornerInfo)adornerInfos[^1]).Adorner) + 1;
                _children.Insert(insertionIndex, adorner);
            }
        }
    }

    private void Clear(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);


        if (ElementMap[element] is not ArrayList adornerInfos)
            throw new InvalidOperationException(SR.AdornedElementNotFound);

        while (adornerInfos.Count > 0)
        {
            var info = adornerInfos[0] as AdornerInfo;

            Remove(info.Adorner);
        }

        ElementMap.Remove(element);
    }

    private void UpdateElementAdorners(UIElement element)
    {
        Size size;

        // we intentionally do not ascend in to a 3D scene
        if (VisualTreeHelper.GetParent(this) is not Visual adornerLayerParent) return;

        Debug.Assert(element != null);
        if (ElementMap[element] is not ArrayList adornerInfos) return;

        var dirty = false;

        //
        // See if the adorners need to be rerendered due to object resizing
        //
        var transform = element.TransformToAncestor(adornerLayerParent);

        for (var i = 0; i < adornerInfos.Count; i++)
        {
            var adornerInfo = (AdornerInfo)adornerInfos[i];
            size = element.RenderSize;
            Geometry clip = null;
            var clipChanged = false;
            if (adornerInfo.Adorner.IsClipEnabled)
            {
                clip = GetClipGeometry(adornerInfo.Adorner.AdornedElement, adornerInfo.Adorner);
                if ((adornerInfo.Clip == null && clip != null) || (adornerInfo.Clip != null && clip == null) ||
                    (adornerInfo.Clip != null && clip != null && adornerInfo.Clip.Bounds != clip.Bounds))
                    clipChanged = true;
            }

            if (adornerInfo.Adorner.NeedsUpdate(adornerInfo.RenderSize) || adornerInfo.Transform == null ||
                transform.AffineTransform == null || adornerInfo.Transform.AffineTransform == null ||
                transform.AffineTransform.Value != adornerInfo.Transform.AffineTransform.Value ||
                clipChanged)
            {
                InvalidateAdorner(adornerInfo);
                adornerInfo.RenderSize = size;
                adornerInfo.Transform = transform;
                if (adornerInfo.Adorner.IsClipEnabled) adornerInfo.Clip = clip;
                dirty = true;
            }
        }

        if (dirty)
            InvalidateMeasure();
    }

    private void UpdateAdorner(UIElement element)
    {
        if (VisualTreeHelper.GetParent(this) is not Visual adornerLayerParent)
            // Never update when the adorner layer is not part of a visual tree.
            return;

        // We only expect one to have been removed on any one call.
        ArrayList removeList = new(1);

        if (element != null)
        {
            // Make sure element is still beneath the adorner decorator
            if (!element.IsDescendantOf(adornerLayerParent))
                removeList.Add(element);
            else
                UpdateElementAdorners(element);
        }
        else
        {
            var keyCollection = ElementMap.Keys;
            var keys = new UIElement[keyCollection.Count];
            keyCollection.CopyTo(keys,
                0); // make a static copy of the keys to prevent any possible enumerator exceptions

            for (var i = 0; i < keys.Length; i++)
            {
                var elTemp = keys[i];

                // Make sure element is still beneath the adorner decorator
                if (!elTemp.IsDescendantOf(adornerLayerParent))
                    removeList.Add(elTemp);
                else
                    UpdateElementAdorners(elTemp);
            }
        }

        for (var i = 0; i < removeList.Count; i++) Clear((UIElement)removeList[i]);
    }

    private CombinedGeometry GetClipGeometry(Visual element, Adorner adorner)
    {
        Visual oldElement = null;

        // we intentionally do not ascend in to a 3D scene            
        if (VisualTreeHelper.GetParent(this) is not Visual adornerLayerParent) return null;

        CombinedGeometry combinedGeometry = null;

        // If the element has been removed from the tree and we've not yet had a chance
        // to remove the adorner, there's obviously no clipping
        if (!adornerLayerParent.IsAncestorOf(element)) return null;

        while (element != adornerLayerParent && element != null)
        {
            var geometry = VisualTreeHelper.GetClip(element);
            if (geometry != null)
            {
                if (combinedGeometry == null)
                {
                    combinedGeometry = new CombinedGeometry(geometry, null);
                }
                else
                {
                    var transform = oldElement.TransformToAncestor(element);
                    combinedGeometry.Transform = transform.AffineTransform;
                    combinedGeometry = new CombinedGeometry(combinedGeometry, geometry)
                    {
                        GeometryCombineMode = GeometryCombineMode.Intersect
                    };
                }

                oldElement = element;
            }

            // we intentionally separate adorners from spanning 3D boundaries
            // and if the parent is ever 3D there was a mistake
            element = (Visual)VisualTreeHelper.GetParent(element);
        }

        if (combinedGeometry != null)
        {
            // transform the last combined geometry up to the top
            var transform = oldElement.TransformToAncestor(adornerLayerParent);
            if (transform == null)
            {
                combinedGeometry = null;
            }
            else
            {
                TransformGroup transformGroup = new();
                transformGroup.Children.Add(transform.AffineTransform);

                // Now transform back down to the adorner
                transform = adornerLayerParent.TransformToDescendant(adorner);
                if (transform == null)
                {
                    combinedGeometry = null;
                }
                else
                {
                    transformGroup.Children.Add(transform.AffineTransform);
                    combinedGeometry.Transform = transformGroup;
                }
            }
        }

        return combinedGeometry;
    }

    private bool RemoveAdornerInfo(IDictionary infoMap, Adorner adorner, object key)
    {
        if (infoMap[key] is ArrayList adornerInfos)
        {
            var adornerInfo = GetAdornerInfo(adornerInfos, adorner);
            if (adornerInfo != null)
            {
                adornerInfos.Remove(adornerInfo);
                if (adornerInfos.Count == 0) infoMap.Remove(key);
                return true;
            }
        }

        return false;
    }

    private AdornerInfo GetAdornerInfo(ArrayList adornerInfos, Adorner adorner)
    {
        if (adornerInfos != null)
        {
            var i = 0;

            while (i < adornerInfos.Count)
            {
                if (((AdornerInfo)adornerInfos[i]).Adorner == adorner) return (AdornerInfo)adornerInfos[i];
                i++;
            }
        }

        return null;
    }

    private void AddAdornerInfo(IDictionary infoMap, AdornerInfo adornerInfo, object key)
    {
        ArrayList adornerInfos;

        if (infoMap[key] == null)
        {
            adornerInfos = new ArrayList(1);
            infoMap[key] = adornerInfos;
        }
        else
        {
            adornerInfos = (ArrayList)infoMap[key];
        }

        adornerInfos.Add(adornerInfo);
    }

    private GeneralTransform GetProposedTransform(Adorner adorner, GeneralTransform sourceTransform)
    {
        // Flip horizontally if Right to Left.
        if (adorner.FlowDirection != FlowDirection)
        {
            GeneralTransformGroup group;
            MatrixTransform matrixTransform;
            Matrix matrix;

            group = new GeneralTransformGroup();

            matrix = new Matrix(-1.0, 0.0, 0.0, 1.0, adorner.RenderSize.Width, 0.0);
            matrixTransform = new MatrixTransform(matrix);
            group.Children.Add(matrixTransform);

            if (sourceTransform != null && sourceTransform != Transform.Identity) group.Children.Add(sourceTransform);

            return group;
        }

        return sourceTransform;
    }

    internal class AdornerInfo
    {
        internal AdornerInfo(Adorner adorner)
        {
            Invariant.Assert(adorner != null);

            Adorner = adorner;
        }

        internal Adorner Adorner { get; }

        internal Size RenderSize { get; set; }

        internal GeneralTransform Transform { get; set; }

        internal int ZOrder { get; set; }

        internal Geometry Clip { get; set; }
    }
}