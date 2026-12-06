// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     Map of annotation instances handed out by a particular store.
//     Used to guarantee only one instance of an annotation is ever
//     produced.  Also register for notifications on the instances
//     and passes change notifications on to the store.
//
//     Spec: CAF Storage Spec.doc
//

using System.Windows.Annotations;

namespace MS.Internal.Annotations.Storage;

internal class StoreAnnotationsMap
{
    private readonly AnnotationResourceChangedEventHandler _anchorChanged;

    // The delegates to be notified for Annotation changes
    private readonly AnnotationAuthorChangedEventHandler _authorChanged;
    private readonly AnnotationResourceChangedEventHandler _cargoChanged;


    // a dictionary that holds an annotation id to an annotation instance
    private readonly Dictionary<Guid, CachedAnnotation> _currentAnnotations = new();


    internal StoreAnnotationsMap(AnnotationAuthorChangedEventHandler authorChanged,
        AnnotationResourceChangedEventHandler anchorChanged, AnnotationResourceChangedEventHandler cargoChanged)
    {
        Debug.Assert(authorChanged != null && anchorChanged != null && cargoChanged != null,
            "Author and Anchor and Cargo must not be null");

        _authorChanged = authorChanged;
        _anchorChanged = anchorChanged;
        _cargoChanged = cargoChanged;
    }


    public void AddAnnotation(Annotation annotation, bool dirty)
    {
        Debug.Assert(FindAnnotation(annotation.Id) == null, "annotation  not found");
        annotation.AuthorChanged += OnAuthorChanged;
        annotation.AnchorChanged += OnAnchorChanged;
        annotation.CargoChanged += OnCargoChanged;
        _currentAnnotations.Add(annotation.Id, new CachedAnnotation(annotation, dirty));
    }

    public void RemoveAnnotation(Guid id)
    {
        if (_currentAnnotations.TryGetValue(id, out var existingCachedAnnot))
        {
            existingCachedAnnot.Annotation.AuthorChanged -= OnAuthorChanged;
            existingCachedAnnot.Annotation.AnchorChanged -= OnAnchorChanged;
            existingCachedAnnot.Annotation.CargoChanged -= OnCargoChanged;
            _currentAnnotations.Remove(id);
        }
    }

    public Dictionary<Guid, Annotation> FindAnnotations(ContentLocator anchorLocator)
    {
        ArgumentNullException.ThrowIfNull(anchorLocator);

        Dictionary<Guid, Annotation> annotations = new();

        // In the future, this probably has to be done in a way more effecient than linear search 
        // the plan of record is to start with this and improve later
        // the map is already solving a perf bottleneck for tablet
        var annotationsEnumerator = _currentAnnotations.Values.GetEnumerator();

        while (annotationsEnumerator.MoveNext())
        {
            var annotation = annotationsEnumerator.Current.Annotation;
            var matchesQuery = false;

            foreach (var resource in annotation.Anchors)
            {
                foreach (var locator in resource.ContentLocators)
                {
                    var ContentLocator = locator as ContentLocator;
                    if (ContentLocator != null)
                    {
                        if (ContentLocator.StartsWith(anchorLocator)) matchesQuery = true;
                    }
                    else
                    {
                        var ContentLocatorGroup = locator as ContentLocatorGroup;
                        if (ContentLocatorGroup != null)
                            foreach (var list in ContentLocatorGroup.Locators)
                                if (list.StartsWith(anchorLocator))
                                {
                                    matchesQuery = true;
                                    break;
                                }
                    }

                    if (matchesQuery)
                    {
                        annotations.Add(annotation.Id, annotation);
                        break;
                    }
                }

                if (matchesQuery)
                    break;
            }
        }

        return annotations;
    }

    public Dictionary<Guid, Annotation> FindAnnotations()
    {
        Dictionary<Guid, Annotation> annotations = new();
        foreach (var annotKV in _currentAnnotations) annotations.Add(annotKV.Key, annotKV.Value.Annotation);
        return annotations;
    }

    public Annotation FindAnnotation(Guid id)
    {
        if (_currentAnnotations.TryGetValue(id, out var cachedAnnotation)) return cachedAnnotation.Annotation;

        return null;
    }

    public List<Annotation> FindDirtyAnnotations()
    {
        List<Annotation> annotations = new();
        foreach (var annotKV in _currentAnnotations)
            if (annotKV.Value.Dirty)
                annotations.Add(annotKV.Value.Annotation);

        return annotations;
    }

    public void ValidateDirtyAnnotations()
    {
        foreach (var annotKV in _currentAnnotations)
            if (annotKV.Value.Dirty)
                annotKV.Value.Dirty = false;
    }


    private void OnAnchorChanged(object sender, AnnotationResourceChangedEventArgs args)
    {
        _currentAnnotations[args.Annotation.Id].Dirty = true;
        _anchorChanged(sender, args);
    }

    private void OnCargoChanged(object sender, AnnotationResourceChangedEventArgs args)
    {
        _currentAnnotations[args.Annotation.Id].Dirty = true;
        _cargoChanged(sender, args);
    }

    private void OnAuthorChanged(object sender, AnnotationAuthorChangedEventArgs args)
    {
        _currentAnnotations[args.Annotation.Id].Dirty = true;
        _authorChanged(sender, args);
    }


    private class CachedAnnotation
    {
        public CachedAnnotation(Annotation annotation, bool dirty)
        {
            Annotation = annotation;
            Dirty = dirty;
        }

        public Annotation Annotation { get; set; }

        public bool Dirty { get; set; }
    }
}