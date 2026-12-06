// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      AnnotationMap contains the implementation of the map
//      map between annotation id and attached annotations used by the service
//

namespace MS.Internal.Annotations;

internal class AnnotationMap
{
    // a readonly empty list - cached for performance reasons
    private static readonly List<IAttachedAnnotation> _emptyList = new(0);

    // hash table to hold annotation id to AttachedAnnotations list
    private readonly Dictionary<Guid, List<IAttachedAnnotation>> _annotationIdToAttachedAnnotations = new();

    internal bool IsEmpty => _annotationIdToAttachedAnnotations.Count == 0;

    internal void AddAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        if (!_annotationIdToAttachedAnnotations.TryGetValue(attachedAnnotation.Annotation.Id, out var list))
        {
            list = new List<IAttachedAnnotation>(1);
            _annotationIdToAttachedAnnotations.Add(attachedAnnotation.Annotation.Id, list);
        }

        list.Add(attachedAnnotation);
    }

    internal void RemoveAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        if (_annotationIdToAttachedAnnotations.TryGetValue(attachedAnnotation.Annotation.Id, out var list))
        {
            list.Remove(attachedAnnotation);
            if (list.Count == 0) _annotationIdToAttachedAnnotations.Remove(attachedAnnotation.Annotation.Id);
        }
    }

    internal List<IAttachedAnnotation> GetAttachedAnnotations(Guid annotationId)
    {
        if (!_annotationIdToAttachedAnnotations.TryGetValue(annotationId, out var list))
            // return empty list if annotation id not found
            return _emptyList;

        Debug.Assert(list != null, $"there should be an attached annotation list for the annotationId: {annotationId}");
        return list;
    }

    internal List<IAttachedAnnotation> GetAllAttachedAnnotations()
    {
        List<IAttachedAnnotation> result = new(_annotationIdToAttachedAnnotations.Keys.Count);

        foreach (var annId in _annotationIdToAttachedAnnotations.Keys)
        {
            var list = _annotationIdToAttachedAnnotations[annId];

            result.AddRange(list);
        }

        if (result.Count == 0) return _emptyList;

        return result;
    }
}