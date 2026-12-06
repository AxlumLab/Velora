// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: AnnotationComponent that visualizes highlights
//

using System.Collections;
using System.IO;
using System.Windows;
using System.Windows.Annotations;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Xml;
using MS.Utility;

namespace MS.Internal.Annotations.Component;

// Highlight rendering for the Annotation highlight and sticky note anchor.
// TBD
internal class HighlightComponent : Canvas, IAnnotationComponent, IHighlightRange
{
    //resource and content names
    public const string HighlightResourceName = "Highlight";
    public const string ColorsContentName = "Colors";
    public const string BackgroundAttributeName = "Background";
    public const string ActiveBackgroundAttributeName = "ActiveBackground";

    //those properies are exposed to allow external components like StickyNote to synchronize their color
    // with Highlight colors
    public static DependencyProperty HighlightBrushProperty =
        DependencyProperty.Register("HighlightBrushProperty", typeof(Brush), typeof(HighlightComponent));

    // priority first
    private readonly bool _highlightContent = true; //highlight only the content of tables, figures and floaters
    private readonly int _priority; //used for highlights Z-order. The segment owners are ordered with highest
    private readonly XmlQualifiedName _type = TypeName;
    private bool _active; //saves the highlight state - active or not

    private IAttachedAnnotation _attachedAnnotation;


    private Color _background;

    //default color colors
    private bool _isDirty = true; //shows if the annotation is in sync with the content of the AnnotatedElement
    private TextAnchor _range; //the entire range for this highlight
    private Color _selectedBackground;

    public HighlightComponent()
    {
    }

    public HighlightComponent(int priority, bool highlightContent, XmlQualifiedName type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _priority = priority;
        _type = type;
        _highlightContent = highlightContent;
    }

    public static XmlQualifiedName TypeName { get; } =
        new("Highlight", AnnotationXmlConstants.Namespaces.BaseSchemaNamespace);

    public Color DefaultBackground { get; set; } = (Color)ColorConverter.ConvertFromString("#33FFFF00");

    public Color DefaultActiveBackground { get; set; } = (Color)ColorConverter.ConvertFromString("#339ACD32");

    public Brush HighlightBrush
    {
        set => SetValue(HighlightBrushProperty, value);
    }


    public IList AttachedAnnotations
    {
        get
        {
            ArrayList list = new();
            if (_attachedAnnotation != null) list.Add(_attachedAnnotation);
            return list;
        }
    }

    public PresentationContext PresentationContext { get; set; }

    public int ZOrder
    {
        get => -1;

        set { }
    }

    public UIElement AnnotatedElement => _attachedAnnotation != null ? _attachedAnnotation.Parent as UIElement : null;

    public bool IsDirty
    {
        get => _isDirty;

        set
        {
            _isDirty = value;
            if (value)
                InvalidateChildren();
        }
    }


    public GeneralTransform GetDesiredTransform(GeneralTransform transform)
    {
        return transform;
    }

    public void AddAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        if (_attachedAnnotation != null) throw new ArgumentException(SR.MoreThanOneAttachedAnnotation);

        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.AddAttachedHighlightBegin);

        //check input data and retrieve the TextContainer
        var textContainer = CheckInputData(attachedAnnotation);

        var textAnchor = attachedAnnotation.AttachedAnchor as TextAnchor;

        //Get highlight Colors from the cargo. For undefined Colors the default values are used
        GetColors(attachedAnnotation.Annotation, out _background, out _selectedBackground);
        _range = textAnchor;

        Invariant.Assert(textContainer.Highlights != null, "textContainer.Highlights is null");

        //get or create AnnotationHighlightLayer in the textContainer
        if (textContainer.Highlights.GetLayer(typeof(HighlightComponent)) is not AnnotationHighlightLayer
            highlightLayer)
        {
            highlightLayer = new AnnotationHighlightLayer();
            textContainer.Highlights.AddLayer(highlightLayer);
        }

        //save the attached annotation
        _attachedAnnotation = attachedAnnotation;

        //register for cargo changes
        _attachedAnnotation.Annotation.CargoChanged += OnAnnotationUpdated;

        //add this highlight range
        highlightLayer.AddRange(this);
        HighlightBrush = new SolidColorBrush(_background);
        IsHitTestVisible = false;

        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.AddAttachedHighlightEnd);
    }

    public void RemoveAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);

        if (attachedAnnotation != _attachedAnnotation)
            throw new ArgumentException(SR.InvalidAttachedAnnotation, nameof(attachedAnnotation));

        Invariant.Assert(_range != null, "null highlight range");

        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.RemoveAttachedHighlightBegin);

        //check input data and retrieve the TextContainer
        var textContainer = CheckInputData(attachedAnnotation);

        Invariant.Assert(textContainer.Highlights != null, "textContainer.Highlights is null");

        //get AnnotationHighlightLayer in the textContainer
        var highlightLayer = textContainer.Highlights.GetLayer(typeof(HighlightComponent)) as AnnotationHighlightLayer;
        Invariant.Assert(highlightLayer != null, "AnnotationHighlightLayer is not initialized");

        //unregister of cargo changes
        _attachedAnnotation.Annotation.CargoChanged -= OnAnnotationUpdated;

        highlightLayer.RemoveRange(this);

        //highlight is removed - remove the attached annotation and the data
        _attachedAnnotation = null;

        //fire trace event
        EventTrace.EasyTraceEvent(EventTrace.Keyword.KeywordAnnotation, EventTrace.Event.RemoveAttachedHighlightEnd);
    }

    public void ModifyAttachedAnnotation(IAttachedAnnotation attachedAnnotation, object previousAttachedAnchor,
        AttachmentLevel previousAttachmentLevel)
    {
        throw new NotSupportedException(SR.NotSupported);
    }


    void IHighlightRange.AddChild(Shape child)
    {
        Children.Add(child);
    }


    void IHighlightRange.RemoveChild(Shape child)
    {
        Children.Remove(child);
    }


    Color IHighlightRange.Background => _background;

    Color IHighlightRange.SelectedBackground => _selectedBackground;

    TextAnchor IHighlightRange.Range => _range;

    int IHighlightRange.Priority => _priority;

    bool IHighlightRange.HighlightContent => _highlightContent;

    public void Activate(bool active)
    {
        //return if the state is unchanged
        if (_active == active)
            return;

        //get the highlight layer
        if (_attachedAnnotation == null) throw new InvalidOperationException(SR.NoAttachedAnnotationToModify);

        var textAnchor = _attachedAnnotation.AttachedAnchor as TextAnchor;
        Invariant.Assert(textAnchor != null, "AttachedAnchor is not a text anchor");

        //this should be in a fixed or flow textcontainer
        var textContainer = textAnchor.Start.TextContainer;
        Invariant.Assert(textContainer != null, "TextAnchor does not belong to a TextContainer");

        //get AnnotationHighlightLayer in the textContainer
        var highlightLayer = textContainer.Highlights.GetLayer(typeof(HighlightComponent)) as AnnotationHighlightLayer;
        Invariant.Assert(highlightLayer != null, "AnnotationHighlightLayer is not initialized");

        highlightLayer.ActivateRange(this, active);
        _active = active;

        if (active)
            HighlightBrush = new SolidColorBrush(_selectedBackground);
        else
            HighlightBrush = new SolidColorBrush(_background);
    }


    internal bool IsSelected(ITextRange selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        Invariant.Assert(_attachedAnnotation != null, "No _attachedAnnotation");

        // For activation based on the selection state, we need to use anchors that
        // span virtualized content (i.e., content that isn't visible).  For that we
        // grab the 'fullly resolved' anchors instead of the anchors used by the
        // framework for all other purposes.
        //Debug.Assert(fullAnchor != null, "null TextAnchor");
        if (_attachedAnnotation.FullyAttachedAnchor is not TextAnchor fullAnchor)
            return false;

        return fullAnchor.IsOverlapping(selection.TextSegments);
    }

    internal static void GetCargoColors(Annotation annot, ref Color? backgroundColor, ref Color? activeBackgroundColor)
    {
        Invariant.Assert(annot != null, "annotation is null");

        ICollection<AnnotationResource> cargos = annot.Cargos;

        if (cargos != null)
            foreach (var cargo in cargos)
                if (cargo.Name == HighlightResourceName)
                {
                    ICollection contents = cargo.Contents;
                    foreach (XmlElement content in contents)
                        if (content.LocalName == ColorsContentName &&
                            content.NamespaceURI == AnnotationXmlConstants.Namespaces.BaseSchemaNamespace)
                        {
                            if (content.Attributes[BackgroundAttributeName] != null)
                                backgroundColor = GetColor(content.Attributes[BackgroundAttributeName].Value);
                            if (content.Attributes[ActiveBackgroundAttributeName] != null)
                                activeBackgroundColor =
                                    GetColor(content.Attributes[ActiveBackgroundAttributeName].Value);
                        }
                }
    }


    private ITextContainer CheckInputData(IAttachedAnnotation attachedAnnotation)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);

        if (attachedAnnotation.AttachedAnchor is not TextAnchor textAnchor)
            throw new ArgumentException(SR.InvalidAttachedAnchor, nameof(attachedAnnotation));

        //this should be in a fixed or flow textcontainer
        var textContainer = textAnchor.Start.TextContainer;

        Invariant.Assert(textContainer != null, "TextAnchor does not belong to a TextContainer");

        if (attachedAnnotation.Annotation == null)
            throw new ArgumentException(SR.AnnotationIsNull, nameof(attachedAnnotation));

        //check annotation type
        if (!_type.Equals(attachedAnnotation.Annotation.AnnotationType))
            throw new ArgumentException(
                SR.Format(SR.NotHighlightAnnotationType, attachedAnnotation.Annotation.AnnotationType.ToString()),
                nameof(attachedAnnotation));

        return textContainer;
    }

    private static Color GetColor(string color)
    {
        return (Color)ColorConverter.ConvertFromString(color);
    }

    private void GetColors(Annotation annot, out Color backgroundColor, out Color activeBackgroundColor)
    {
        Color? tempBackgroundColor = DefaultBackground;
        Color? tempActiveBackgroundColor = DefaultActiveBackground;
        GetCargoColors(annot, ref tempBackgroundColor, ref tempActiveBackgroundColor);
        backgroundColor = (Color)tempBackgroundColor;
        activeBackgroundColor = (Color)tempActiveBackgroundColor;
    }

    private void OnAnnotationUpdated(object sender, AnnotationResourceChangedEventArgs args)
    {
        Invariant.Assert(_attachedAnnotation != null && _attachedAnnotation.Annotation == args.Annotation,
            "_attachedAnnotation is different than the input one");
        Invariant.Assert(_range != null, "The highlight range is null");

        //get text container
        var textAnchor = _attachedAnnotation.AttachedAnchor as TextAnchor;
        Invariant.Assert(textAnchor != null, "wrong anchor type of the saved attached annotation");

        //this should be in a fixed or flow textcontainer
        var textContainer = textAnchor.Start.TextContainer;

        Invariant.Assert(textContainer != null, "TextAnchor does not belong to a TextContainer");


        //Get highlight Colors from the cargo and update the highlight layer
        GetColors(args.Annotation, out var background, out var activeBackground);

        if (!_background.Equals(background) ||
            !_selectedBackground.Equals(activeBackground))
        {
            //modify the highlight
            Invariant.Assert(textContainer.Highlights != null, "textContainer.Highlights is null");

            //get AnnotationHighlightLayer in the textContainer
            if (textContainer.Highlights.GetLayer(typeof(HighlightComponent)) is not AnnotationHighlightLayer
                highlightLayer) throw new InvalidDataException(SR.MissingAnnotationHighlightLayer);

            //change the colors and invalidate
            _background = background;
            _selectedBackground = activeBackground;
            highlightLayer.ModifiedRange(this);
        }
    }

    private void InvalidateChildren()
    {
        // Invalidating the measure on all the children (which are Shapes)
        // causes them to recalculate their desired geometry
        foreach (Visual child in Children)
        {
            var uiChild = child as Shape;
            Invariant.Assert(uiChild != null, "HighlightComponent has non-Shape children.");
            uiChild.InvalidateMeasure();
        }

        //reset the Dirty flag
        IsDirty = false;
    }
}