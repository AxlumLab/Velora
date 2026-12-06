// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Documents.DocumentStructures;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using MS.Internal.Documents;
using TypeConverterHelper = System.Windows.Markup.TypeConverterHelper;
using MS.Internal.PresentationFramework;
using MS.Internal.Utility;

//
// Description:
//      Implements the FixedPage element
// Spec FixedPanelPage.mht
//

namespace System.Windows.Documents;

[ContentProperty("Children")]
public sealed class FixedPage : FrameworkElement, IAddChildInternal, IFixedNavigate, IUriContext
{
    public static readonly DependencyProperty PrintTicketProperty =
        DependencyProperty.RegisterAttached(
            "PrintTicket",
            typeof(object),
            typeof(FixedPage),
            new FrameworkPropertyMetadata((object)null));

    public static readonly DependencyProperty BackgroundProperty =
        Panel.BackgroundProperty.AddOwner(
            typeof(FixedPage),
            new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty LeftProperty =
        DependencyProperty.RegisterAttached(
            "Left",
            typeof(double),
            typeof(FixedPage),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsParentArrange));

    public static readonly DependencyProperty TopProperty =
        DependencyProperty.RegisterAttached(
            "Top",
            typeof(double),
            typeof(FixedPage),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsParentArrange));

    public static readonly DependencyProperty RightProperty =
        DependencyProperty.RegisterAttached(
            "Right",
            typeof(double),
            typeof(FixedPage),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsParentArrange));


    public static readonly DependencyProperty BottomProperty =
        DependencyProperty.RegisterAttached(
            "Bottom",
            typeof(double),
            typeof(FixedPage),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsParentArrange));

    public static readonly DependencyProperty ContentBoxProperty =
        DependencyProperty.Register(
            "ContentBox",
            typeof(Rect),
            typeof(FixedPage),
            new FrameworkPropertyMetadata(Rect.Empty));

    public static readonly DependencyProperty BleedBoxProperty =
        DependencyProperty.Register(
            "BleedBox",
            typeof(Rect),
            typeof(FixedPage),
            new FrameworkPropertyMetadata(Rect.Empty));

    public static readonly DependencyProperty NavigateUriProperty =
        DependencyProperty.RegisterAttached(
            "NavigateUri",
            typeof(Uri),
            typeof(FixedPage),
            new FrameworkPropertyMetadata(
                null,
                Hyperlink.OnNavigateUriChanged,
                Hyperlink.CoerceNavigateUri));


    private UIElementCollection _uiElementCollection;

    static FixedPage()
    {
        FrameworkPropertyMetadata metadata =
            new(FlowDirection.LeftToRight, FrameworkPropertyMetadataOptions.AffectsParentArrange)
            {
                CoerceValueCallback = CoerceFlowDirection
            };
        FlowDirectionProperty.OverrideMetadata(typeof(FixedPage), metadata);
        // This puts the origin always at the top left of the page and prevents mirroring unless this is overridden.
    }

    public FixedPage()
    {
        Init();
    }

    protected internal override IEnumerator LogicalChildren => Children.GetEnumerator();


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public UIElementCollection Children
    {
        get
        {
            _uiElementCollection ??= CreateUIElementCollection(this);

            return _uiElementCollection;
        }
    }

    public object PrintTicket
    {
        get => GetValue(PrintTicketProperty);
        set => SetValue(PrintTicketProperty, value);
    }

    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public Rect ContentBox
    {
        get => (Rect)GetValue(ContentBoxProperty);
        set => SetValue(ContentBoxProperty, value);
    }

    public Rect BleedBox
    {
        get => (Rect)GetValue(BleedBoxProperty);
        set => SetValue(BleedBoxProperty, value);
    }


    protected override int VisualChildrenCount
    {
        get
        {
            if (_uiElementCollection == null) return 0;

            return _uiElementCollection.Count;
        }
    }


    internal string StartPartUriString { get; set; }

    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);


        if (value is not UIElement uie)
            throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(UIElement)),
                nameof(value));

        Children.Add(uie);
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }


    void IFixedNavigate.NavigateAsync(string elementID)
    {
        FixedHyperLink.NavigateToElement(this, elementID);
    }


    UIElement IFixedNavigate.FindElementByID(string elementID, out FixedPage rootFixedPage)
    {
        UIElement uiElementRet = null;
        rootFixedPage = this;

        // We need iterate through the PageContentCollect first.
        var elementCollection = Children;
        UIElement uiElement;
        DependencyObject node;

        for (int i = 0, n = elementCollection.Count; i < n; i++)
        {
            uiElement = elementCollection[i];

            node = LogicalTreeHelper.FindLogicalNode(uiElement, elementID);
            if (node != null)
            {
                uiElementRet = node as UIElement;
                break;
            }
        }

        return uiElementRet;
    }


    Uri IUriContext.BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }


    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new FixedPageAutomationPeer(this);
    }

    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
#if DEBUG
        if (Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift))
        {
            var delta = e.Delta;
            e.Handled = true;

            if (delta > 0)
                DrawDebugVisualSelection--;
            else
                DrawDebugVisualSelection++;

            DrawDebugVisualSelection %= (int)DrawDebugVisual.LastOne;

            if (DrawDebugVisualSelection < 0) DrawDebugVisualSelection += (int)DrawDebugVisual.LastOne;

            InvalidateVisual();

            //
            // For container, the first child of element is always a Path with Fill.
            //
            if (_uiElementCollection.Count != 0)
                if (_uiElementCollection[0] is Path path)
                {
                    if (DrawDebugVisualSelection == 0)
                        path.Visibility = Visibility.Visible;
                    else
                        path.Visibility = Visibility.Hidden;
                }
        }
#endif
    }

    protected override void OnRender(DrawingContext dc)
    {
        // Draw background in rectangle inside border.
        var background = Background;
        if (background != null)
            dc.DrawRectangle(background,
                null,
                new Rect(0, 0, RenderSize.Width, RenderSize.Height));
#if DEBUG

        var al = AdornerLayer.GetAdornerLayer(this);

        if (al != null)
        {
            var adorners = al.GetAdorners(this);
            if (adorners != null && adorners.Length > 0) al.Update(this);
        }

#endif
    }

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [AttachedPropertyBrowsableForChildren]
    public static double GetLeft(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(LeftProperty);
    }

    public static void SetLeft(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(LeftProperty, length);
    }

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [AttachedPropertyBrowsableForChildren]
    public static double GetTop(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(TopProperty);
    }

    public static void SetTop(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TopProperty, length);
    }

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [AttachedPropertyBrowsableForChildren]
    public static double GetRight(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(RightProperty);
    }

    public static void SetRight(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RightProperty, length);
    }

    [TypeConverter(
        $"System.Windows.LengthConverter, PresentationFramework, Version={BuildInfo.WCP_VERSION}, Culture=neutral, PublicKeyToken={BuildInfo.WCP_PUBLIC_KEY_TOKEN}, Custom=null")]
    [AttachedPropertyBrowsableForChildren]
    public static double GetBottom(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(BottomProperty);
    }

    public static void SetBottom(UIElement element, double length)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(BottomProperty, length);
    }

    [AttachedPropertyBrowsableForChildren]
    public static Uri GetNavigateUri(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Uri)element.GetValue(NavigateUriProperty);
    }

    public static void SetNavigateUri(UIElement element, Uri uri)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(NavigateUriProperty, uri);
    }


    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);

        if (oldParent == null)
        {
            var highlightVisual = HighlightVisual.GetHighlightVisual(this);

            var al = AdornerLayer.GetAdornerLayer(this);

            if (highlightVisual == null && al != null)
                //Get Page Content
                if (LogicalTreeHelper.GetParent(this) is PageContent pc)
                    //Get FixedDocument
                    if (LogicalTreeHelper.GetParent(pc) is FixedDocument doc)
                        if (al != null)
                        {
                            //The Text Selection adorner must have predefined ZOrder MaxInt/2,
                            //we assign the ZOrder to annotation adorners respectively
                            var zOrder = int.MaxValue / 2;
                            al.Add(new HighlightVisual(doc, this), zOrder);
                        }
#if DEBUG
            var debugVisualAd = DebugVisualAdorner.GetDebugVisual(this);
            if (debugVisualAd == null && al != null) al.Add(new DebugVisualAdorner(this), int.MaxValue / 4);
#endif
        }
    }

    private static object CoerceFlowDirection(DependencyObject page, object flowDirection)
    {
        return FlowDirection.LeftToRight;
    }

    internal static Uri GetLinkUri(IInputElement element, Uri inputUri)
    {
        var dpo = element as DependencyObject;
        Debug.Assert(dpo != null, "GetLinkUri shouldn't be called for non-DependencyObjects.");

        if (inputUri != null)
        {
            //
            // First remove the fragment, this is to prevent escape in file URI case, for example,
            // if the inputUri = "..\..\myFile.xaml#fragment", without removing the fragment first,
            // the absoluteUri would be "file:///...../myFile.xaml%23fragment", note # is escaped to
            // %23.
            // If indeed the file contains # such as "This#File.xaml", it should set
            // FixedPage.NavigateUri="This%23File.xaml"
            //

            //
            // Copy from BindUriHelper.GetFragment STARTS.
            // It should have a version return #, otherwise, you can
            // not tell betweeen myFile.xaml and myFile.xaml#
            //
            var workuri = inputUri;
            if (!inputUri.IsAbsoluteUri)
                // this is a relative uri, and Fragement() doesn't work with relative uris.  The base uri is completley irrelevant
                // here and will never affect the returned fragment, but the method requires something to be there.  Therefore,
                // we will use "http://microsoft.com" as a convenient substitute.
                workuri = new Uri(new Uri("http://microsoft.com/"), inputUri);
            // Copy from BindUriHelper.GetFragment ENDS.

            // the fragmene will include # sign
            var fragment = workuri.Fragment;

            var fragmentLength = fragment == null ? 0 : fragment.Length;
            if (fragmentLength != 0)
            {
                var inputUriString = inputUri.ToString();
                var inputUriStringWithoutFragment = inputUriString[..inputUriString.IndexOf('#')];
                inputUri = new Uri(inputUriStringWithoutFragment, UriKind.RelativeOrAbsolute);

                //Only Check for the startpart uri if the hyperlink is relative, else it's not part of the package
                if (!inputUri.IsAbsoluteUri)
                {
                    var startPartUriString = GetStartPartUriString(dpo);
                    if (startPartUriString != null) inputUri = new Uri(startPartUriString, UriKind.RelativeOrAbsolute);
                }
            }

            //
            // Resolve to absolute URI
            //
            var baseUri = BaseUriHelper.GetBaseUri(dpo);
            Uri absoluteUri = BindUriHelper.GetUriToNavigate(dpo, baseUri, inputUri);
            if (fragmentLength != 0) absoluteUri = new Uri(absoluteUri + fragment, UriKind.RelativeOrAbsolute);

            return absoluteUri;
        }

        return null;
    }

    protected override Visual GetVisualChild(int index)
    {
        if (_uiElementCollection == null)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);
        return _uiElementCollection[index];
    }

    private UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent)
    {
        return new UIElementCollection(this, logicalParent);
    }


    protected override Size MeasureOverride(Size constraint)
    {
        Size childConstraint = new(double.PositiveInfinity, double.PositiveInfinity);

        foreach (UIElement child in Children) child.Measure(childConstraint);

        return new Size();
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        //Canvas arranges children at their DesiredSize.
        //This means that Margin on children is actually respected and added
        //to the size of layout partition for a child.
        //Therefore, is Margin is 10 and Left is 20, the child's ink will start at 30.

        foreach (UIElement child in Children)
        {
            double x = 0;
            double y = 0;


            //Compute offset of the child:
            //If Left is specified, then Right is ignored
            //If Left is not specified, then Right is used
            //If both are not there, then 0
            var left = GetLeft(child);
            if (!double.IsNaN(left))
            {
                x = left;
            }
            else
            {
                var right = GetRight(child);

                if (!double.IsNaN(right)) x = arrangeSize.Width - child.DesiredSize.Width - right;
            }

            var top = GetTop(child);
            if (!double.IsNaN(top))
            {
                y = top;
            }
            else
            {
                var bottom = GetBottom(child);

                if (!double.IsNaN(bottom)) y = arrangeSize.Height - child.DesiredSize.Height - bottom;
            }

            child.Arrange(new Rect(new Point(x, y), child.DesiredSize));
        }

        return arrangeSize;
    }

    // Create a FixedNode representing this glyphs or image
    internal FixedNode CreateFixedNode(int pageIndex, UIElement e)
    {
        // Should we check here to make sure this is a selectable element?
        Debug.Assert(e != null);
        return _CreateFixedNode(pageIndex, e);
    }

    internal Glyphs GetGlyphsElement(FixedNode node)
    {
        return GetElement(node) as Glyphs;
    }

    // FixedNode represents a leaf node. It contains a path
    // from root to the leaf in the form of child index.
    //  [Level1 ChildIndex] [Level2 ChildIndex] [Level3 ChildIndex]...
    internal DependencyObject GetElement(FixedNode node)
    {
        var currentLevelIndex = node[1];
        if (!(currentLevelIndex >= 0 && currentLevelIndex <= Children.Count)) return null;

#if DEBUG
        if (node.ChildLevels > 1)
            DocumentsTrace.FixedFormat.FixedDocument.Trace($"FixedPage.GetUIElement {node} is nested element");
#endif

        DependencyObject element = Children[currentLevelIndex];
        for (var level = 2; level <= node.ChildLevels; level++)
        {
            // Follow the path if necessary
            currentLevelIndex = node[level];
            if (element is Canvas)
            {
                // Canvas is a known S0 grouping element.
                // Boundary Node only would appear in first level!
                Debug.Assert(currentLevelIndex >= 0 && currentLevelIndex <= ((Canvas)element).Children.Count);
                element = ((Canvas)element).Children[currentLevelIndex];
            }
            else
            {
                DocumentsTrace.FixedFormat.FixedDocument.Trace(
                    $"FixedPage.GeElement {node} is non S0 grouping element in L[{level}]!");
                var currentChildrens = LogicalTreeHelper.GetChildren(element);
                if (currentChildrens == null)
                {
                    DocumentsTrace.FixedFormat.FixedDocument.Trace(
                        $"FixedPage.GetElement {node} is NOT a grouping element in L[{level}]!!!");
                    return null;
                }

                // We have no uniform way to do random access for this element.
                // This should never happen for S0 conforming document.
                var childIndex = -1;
                var itor = currentChildrens.GetEnumerator();
                while (itor.MoveNext())
                {
                    childIndex++;
                    if (childIndex == currentLevelIndex)
                    {
                        element = (DependencyObject)itor.Current;
                        break;
                    }
                }
            }
        }

#if DEBUG
        if (element is not Glyphs)
            DocumentsTrace.FixedFormat.FixedDocument.Trace($"FixedPage.GetElement{node} is non-Glyphs");
#endif
        return element;
    }


    private void Init()
    {
        if (XpsValidatingLoader.DocumentMode) InheritanceBehavior = InheritanceBehavior.SkipAllNext;
    }

    internal StoryFragments GetPageStructure()
    {
        StoryFragments sf;

        sf = FixedDocument.GetStoryFragments(this);

        return sf;
    }

    internal int[] _CreateChildIndex(DependencyObject e)
    {
        List<int> childPath = new();
        while (e != this)
        {
            var parent = LogicalTreeHelper.GetParent(e);
            var childIndex = -1;
            if (parent is FixedPage parentFP)
            {
                childIndex = parentFP.Children.IndexOf((UIElement)e);
            }
            else if (parent is Canvas parentC)
            {
                childIndex = parentC.Children.IndexOf((UIElement)e);
            }
            else
            {
                var currentChildrens = LogicalTreeHelper.GetChildren(parent);
                Debug.Assert(currentChildrens != null);

                // We have no uniform way to do random access for this element.
                // This should never happen for S0 conforming document.
                var itor = currentChildrens.GetEnumerator();
                while (itor.MoveNext())
                {
                    childIndex++;
                    if (itor.Current == e) break;
                }
            }

            childPath.Insert(0, childIndex);
            e = parent;
        }

        while (e != this) ;

        return [.. childPath];
    }

    // Making this function private and only expose the versions
    // that take S0 elements as parameter.
    private FixedNode _CreateFixedNode(int pageIndex, UIElement e)
    {
        return FixedNode.Create(pageIndex, _CreateChildIndex(e));
    }

    private static string GetStartPartUriString(DependencyObject current)
    {
        //1) Get FixedPage from DependcyObject's InheritanceObject property

        var obj = current;
        var fixedPage = current as FixedPage;
        while (fixedPage == null && obj != null)
        {
            obj = obj.InheritanceParent;
            fixedPage = obj as FixedPage;
        }

        if (fixedPage == null) return null;

        //2) Check if fixedPage StartPartUri is null
        if (fixedPage.StartPartUriString == null)
        {
            //3) Walk Logical Tree to the FixedDocumentSequence
            var parent = LogicalTreeHelper.GetParent(current);
            while (parent != null)
            {
                if (parent is FixedDocumentSequence docSequence)
                {
                    //4) Retrieve DocumentSequence Uri
                    var startPartUri = ((IUriContext)docSequence).BaseUri;
                    if (startPartUri != null)
                    {
                        var startPartUriString = startPartUri.ToString();

                        // If there is a fragment we need to strip it off
                        var fragment = startPartUri.Fragment;

                        var fragmentLength = fragment == null ? 0 : fragment.Length;
                        if (fragmentLength != 0)
                            fixedPage.StartPartUriString = startPartUriString[..startPartUriString.IndexOf('#')];
                        else
                            fixedPage.StartPartUriString = startPartUri.ToString();
                    }

                    break;
                }

                parent = LogicalTreeHelper.GetParent(parent);
            }

            //If we don't have a starting part Uri, assign fixedPage.StartPartUriString to Empty so
            //we don't try to look it up again.
            fixedPage.StartPartUriString ??= string.Empty;
        }

        if (fixedPage.StartPartUriString == string.Empty) return null;

        return fixedPage.StartPartUriString;
    }
#if DEBUG
    internal FixedPageStructure FixedPageStructure { get; set; }

    internal int DrawDebugVisualSelection { get; private set; }

#endif


#if DEBUG

    //
    // The debugging features: set to true will draw the bounding box for each
    // line from the analyzed layout results.
    //

#endif
}

#if DEBUG

internal sealed class DebugVisualAdorner : Adorner
{
    private readonly FixedPage _fixedPage;

    internal DebugVisualAdorner(FixedPage page) : base(page)
    {
        _fixedPage = page;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_fixedPage.DrawDebugVisualSelection == (int)DrawDebugVisual.None) return;

        var pageStructure = _fixedPage.FixedPageStructure;
        Debug.Assert(pageStructure != null);

        if (_fixedPage.DrawDebugVisualSelection == (int)DrawDebugVisual.Glyphs)
        {
            if (pageStructure.FixedNodes != null) _RenderMarkupOrder(dc, pageStructure.FixedNodes);
        }
        else if (_fixedPage.DrawDebugVisualSelection == (int)DrawDebugVisual.Lines)
        {
            pageStructure.RenderLines(dc);
        }
        else
        {
            if (pageStructure.FixedSOMPage != null)
            {
                pageStructure.FixedSOMPage.Render(dc, null, (DrawDebugVisual)_fixedPage.DrawDebugVisualSelection);
            }
            else
            {
                //Explicit document structure
                var pageNodes = _fixedPage.FixedPageStructure.FlowNodes;
                var flowOrder = 0;

                foreach (var node in pageNodes)
                    if (node != null && node.FixedSOMElements != null)
                        foreach (var somElement in node.FixedSOMElements)
                        {
                            somElement.Render(dc, flowOrder.ToString(),
                                (DrawDebugVisual)_fixedPage.DrawDebugVisualSelection);
                            flowOrder++;
                        }
            }
        }
    }

    internal static DebugVisualAdorner GetDebugVisual(FixedPage page)
    {
        var al = AdornerLayer.GetAdornerLayer(page);
        DebugVisualAdorner debugVisualAd;

        if (al == null) return null;

        var adorners = al.GetAdorners(page);

        if (adorners != null)
            foreach (var ad in adorners)
            {
                debugVisualAd = ad as DebugVisualAdorner;
                if (debugVisualAd != null) return debugVisualAd;
            }

        return null;
    }

    private void _RenderMarkupOrder(DrawingContext dc, List<FixedNode> markupOrder)
    {
        var order = 0;
        foreach (var node in markupOrder)
        {
            var ob = _fixedPage.GetElement(node);
            if (ob is Glyphs glyphs)
            {
                var glyphRun = glyphs.ToGlyphRun();
                var alignmentBox = glyphRun.ComputeAlignmentBox();
                alignmentBox.Offset(glyphs.OriginX, glyphs.OriginY);
                var transform = glyphs.TransformToAncestor(_fixedPage);
                alignmentBox = transform.TransformBounds(alignmentBox);

                Pen pen = new(Brushes.Green, 1);
                dc.DrawRectangle(null, pen, alignmentBox);
                _RenderLabel(dc, order.ToString(), alignmentBox);

                ++order;
            }
            else if (ob is Path path)
            {
                var renderGeom = path.RenderedGeometry;
                Pen backgroundPen = new(Brushes.Black, 1);
                dc.DrawGeometry(null, backgroundPen, renderGeom);
                _RenderLabel(dc, order.ToString(), renderGeom.Bounds);
                ++order;
            }
        }
    }

    private void _RenderLabel(DrawingContext dc, string label, Rect boundingRect)
    {
        FormattedText ft = new(label,
            TypeConverterHelper.InvariantEnglishUS,
            FlowDirection.LeftToRight,
            new Typeface("Arial"),
            10,
            Brushes.White,
            GetDpi().PixelsPerDip);
        Point labelLocation = new(boundingRect.Left - 25, (boundingRect.Bottom + boundingRect.Top) / 2 - 10);
        var geom = ft.BuildHighlightGeometry(labelLocation);
        Pen backgroundPen = new(Brushes.Black, 1);
        dc.DrawGeometry(Brushes.Black, backgroundPen, geom);
        dc.DrawText(ft, labelLocation);
    }
}

internal enum DrawDebugVisual
{
    None = 0,
    Glyphs = 1,
    Lines = 2,
    TextRuns = 3,
    Paragraphs = 4,
    Groups = 5,
    LastOne = 6
}
#endif