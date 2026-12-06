// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.Documents;

namespace System.Windows.Controls.Primitives;

public class BulletDecorator : Decorator
{
    public static readonly DependencyProperty BackgroundProperty =
        Panel.BackgroundProperty.AddOwner(typeof(BulletDecorator),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsRender));


    private UIElement _bullet;

    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public UIElement Bullet
    {
        get => _bullet;
        set
        {
            if (_bullet != value)
            {
                if (_bullet != null)
                {
                    // notify the visual layer that the old bullet has been removed.
                    RemoveVisualChild(_bullet);

                    //need to remove old element from logical tree
                    RemoveLogicalChild(_bullet);
                }

                _bullet = value;

                AddLogicalChild(value);
                // notify the visual layer about the new child.
                AddVisualChild(value);

                // If we decorator content exists we need to move it at the end of the visual tree
                var child = Child;
                if (child != null)
                {
                    RemoveVisualChild(child);
                    AddVisualChild(child);
                }

                InvalidateMeasure();
            }
        }
    }


    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            if (_bullet == null) return base.LogicalChildren;

            if (Child == null) return new SingleChildEnumerator(_bullet);

            return new DoubleChildEnumerator(_bullet, Child);
        }
    }

    protected override int VisualChildrenCount => (Child == null ? 0 : 1) + (_bullet == null ? 0 : 1);

    protected override void OnRender(DrawingContext dc)
    {
        // Draw background in rectangle inside border.
        var background = Background;
        if (background != null)
            dc.DrawRectangle(background,
                null,
                new Rect(0, 0, RenderSize.Width, RenderSize.Height));
    }

    protected override Visual GetVisualChild(int index)
    {
        if (index < 0 || index > VisualChildrenCount - 1)
            throw new ArgumentOutOfRangeException(nameof(index), index, SR.Visual_ArgumentOutOfRange);

        if (index == 0 && _bullet != null) return _bullet;

        return Child;
    }

    protected override Size MeasureOverride(Size constraint)
    {
        Size bulletSize = new();
        Size contentSize = new();
        var bullet = Bullet;
        var content = Child;

        // If we have bullet we should measure it first
        if (bullet != null)
        {
            bullet.Measure(constraint);
            bulletSize = bullet.DesiredSize;
        }

        // If we have second child (content) we should measure it
        if (content != null)
        {
            var contentConstraint = constraint;
            contentConstraint.Width = Math.Max(0.0, contentConstraint.Width - bulletSize.Width);

            content.Measure(contentConstraint);
            contentSize = content.DesiredSize;
        }

        Size desiredSize = new(bulletSize.Width + contentSize.Width, Math.Max(bulletSize.Height, contentSize.Height));
        return desiredSize;
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var bullet = Bullet;
        var content = Child;
        double contentOffsetX = 0;

        double bulletOffsetY = 0;

        Size bulletSize = new();

        // Arrange the bullet if exist
        if (bullet != null)
        {
            bullet.Arrange(new Rect(bullet.DesiredSize));
            bulletSize = bullet.RenderSize;

            contentOffsetX = bulletSize.Width;
        }

        // Arrange the content if exist
        if (content != null)
        {
            // Helper arranges child and may substitute a child's explicit properties for its DesiredSize.
            // The actual size the child takes up is stored in its RenderSize.
            var contentSize = arrangeSize;
            if (bullet != null)
            {
                contentSize.Width = Math.Max(content.DesiredSize.Width, arrangeSize.Width - bullet.DesiredSize.Width);
                contentSize.Height = Math.Max(content.DesiredSize.Height, arrangeSize.Height);
            }

            content.Arrange(new Rect(contentOffsetX, 0, contentSize.Width, contentSize.Height));

            var centerY = GetFirstLineHeight(content) * 0.5d;
            bulletOffsetY += Math.Max(0d, centerY - bulletSize.Height * 0.5d);
        }

        // Re-Position the bullet if exist
        if (bullet != null && !DoubleUtil.IsZero(bulletOffsetY))
            bullet.Arrange(new Rect(0, bulletOffsetY, bullet.DesiredSize.Width, bullet.DesiredSize.Height));

        return arrangeSize;
    }


    // This method calculates the height of the first line if the element is TextBlock or FlowDocumentScrollViewer
    // Otherwise returns the element height
    private double GetFirstLineHeight(UIElement element)
    {
        // We need to find TextBlock/FlowDocumentScrollViewer if it is nested inside ContentPresenter
        // Common scenario when used in styles is that BulletDecorator content is a ContentPresenter
        UIElement text = FindText(element);
        ReadOnlyCollection<LineResult> lr = null;
        if (text != null)
        {
            var textElement = (TextBlock)text;
            if (textElement.IsLayoutDataValid)
                lr = textElement.GetLineResults();
        }
        else
        {
            text = FindFlowDocumentScrollViewer(element);
            if (text != null)
                if (((IServiceProvider)text).GetService(typeof(ITextView)) is TextDocumentView tdv && tdv.IsValid)
                {
                    var cr = tdv.Columns;
                    if (cr != null && cr.Count > 0)
                    {
                        var columnResult = cr[0];
                        var pr = columnResult.Paragraphs;
                        if (pr != null && pr.Count > 0)
                            if (pr[0] is ContainerParagraphResult cpr)
                                if (cpr.Paragraphs[0] is TextParagraphResult textParagraphResult)
                                    lr = textParagraphResult.Lines;
                    }
                }
        }

        if (lr != null && lr.Count > 0)
        {
            Point ancestorOffset = new();
            text.TransformToAncestor(element).TryTransform(ancestorOffset, out ancestorOffset);
            return lr[0].LayoutBox.Height + ancestorOffset.Y * 2d;
        }

        return element.RenderSize.Height;
    }

    private TextBlock FindText(Visual root)
    {
        // Cases where the root is itself a TextBlock
        if (root is TextBlock text)
            return text;

        if (root is ContentPresenter cp)
        {
            if (VisualTreeHelper.GetChildrenCount(cp) == 1)
            {
                var child = VisualTreeHelper.GetChild(cp, 0);

                // Cases where the child is a TextBlock
                var textBlock = child as TextBlock;
                if (textBlock == null)
                    if (child is AccessText accessText &&
                        VisualTreeHelper.GetChildrenCount(accessText) == 1)
                        // Cases where the child is an AccessText whose child is a TextBlock
                        textBlock = VisualTreeHelper.GetChild(accessText, 0) as TextBlock;

                return textBlock;
            }
        }
        else
        {
            if (root is AccessText accessText &&
                VisualTreeHelper.GetChildrenCount(accessText) == 1)
                // Cases where the root is an AccessText whose child is a TextBlock
                return VisualTreeHelper.GetChild(accessText, 0) as TextBlock;
        }

        return null;
    }

    private FlowDocumentScrollViewer FindFlowDocumentScrollViewer(Visual root)
    {
        if (root is FlowDocumentScrollViewer text)
            return text;

        if (root is ContentPresenter cp)
            if (VisualTreeHelper.GetChildrenCount(cp) == 1)
                return VisualTreeHelper.GetChild(cp, 0) as FlowDocumentScrollViewer;
        return null;
    }

    private class DoubleChildEnumerator : IEnumerator
    {
        private readonly object _child1;
        private readonly object _child2;

        private int _index = -1;

        internal DoubleChildEnumerator(object child1, object child2)
        {
            Debug.Assert(child1 != null, "First child should be non-null.");
            Debug.Assert(child2 != null, "Second child should be non-null.");

            _child1 = child1;
            _child2 = child2;
        }

        object IEnumerator.Current
        {
            get
            {
                return _index switch
                {
                    0 => _child1,
                    1 => _child2,
                    _ => null
                };
            }
        }

        bool IEnumerator.MoveNext()
        {
            _index++;
            return _index < 2;
        }

        void IEnumerator.Reset()
        {
            _index = -1;
        }
    }
}