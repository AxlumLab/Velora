// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      AnnotationComponentManager
//

using System.Windows;
using System.Windows.Annotations;
using System.Windows.Documents;

namespace MS.Internal.Annotations.Component;

internal class AnnotationComponentManager : DependencyObject
{
    private readonly Dictionary<IAttachedAnnotation, IList<IAnnotationComponent>> _attachedAnnotations = new();

    internal AnnotationComponentManager(AnnotationService service)
    {
        // Only register if a service was passed in. If no service was passed in, we will not receive events.
        // This means a client will be calling us directly.
        service?.AttachedAnnotationChanged += AttachedAnnotationUpdateEventHandler;
    }


    internal void AddAttachedAnnotation(IAttachedAnnotation attachedAnnotation, bool reorder)
    {
        Debug.Assert(attachedAnnotation != null, "AttachedAnnotation should not be null");

        var component = FindComponent(attachedAnnotation);
        if (component == null) return;
        AddComponent(attachedAnnotation, component, reorder);
    }

    internal void RemoveAttachedAnnotation(IAttachedAnnotation attachedAnnotation, bool reorder)
    {
        Debug.Assert(attachedAnnotation != null, "AttachedAnnotation should not be null");

        if (!_attachedAnnotations.ContainsKey(attachedAnnotation))
            // note, this is not always a bug, since an annotation might have resolved, but no annotation component found
            // the tree traversal bug we have currently results in this failing even if annotation components were found, because
            // in certain cases annotationService.AttachedAnnotations returns wrong list.
            return;

        var currentList = _attachedAnnotations[attachedAnnotation];

        _attachedAnnotations.Remove(attachedAnnotation); // clean up the map
        foreach (var component in currentList)
        {
            component.RemoveAttachedAnnotation(attachedAnnotation); // let the annotation component know
            if (component.AttachedAnnotations.Count == 0)
                // if it has no more attached annotations, remove it
                component.PresentationContext?.RemoveFromHost(component, reorder);
        }
    }


    private void AttachedAnnotationUpdateEventHandler(object sender, AttachedAnnotationChangedEventArgs e)
    {
        switch (e.Action)
        {
            case AttachedAnnotationAction.Added:
                AddAttachedAnnotation(e.AttachedAnnotation, true);
                break;

            case AttachedAnnotationAction.Deleted:
                RemoveAttachedAnnotation(e.AttachedAnnotation, true);
                break;

            case AttachedAnnotationAction.Loaded:
                AddAttachedAnnotation(e.AttachedAnnotation, false);
                break;

            case AttachedAnnotationAction.Unloaded:
                RemoveAttachedAnnotation(e.AttachedAnnotation, false);
                break;

            case AttachedAnnotationAction.AnchorModified:
                ModifyAttachedAnnotation(e.AttachedAnnotation, e.PreviousAttachedAnchor, e.PreviousAttachmentLevel);
                break;
        }
    }

    private IAnnotationComponent FindComponent(IAttachedAnnotation attachedAnnotation)
    {
        Debug.Assert(attachedAnnotation != null, "AttachedAnnotation should not be null");

        var annotatedElement = attachedAnnotation.Parent as UIElement; // casted from DependencyObject
        Debug.Assert(annotatedElement != null, "the annotatedElement should inherit from UIElement");

        var chooser = AnnotationService.GetChooser(annotatedElement);

        // should we return a list instead?
        var component = chooser.ChooseAnnotationComponent(attachedAnnotation);

        return component;
    }

    private void AddComponent(IAttachedAnnotation attachedAnnotation, IAnnotationComponent component, bool reorder)
    {
        var annotatedElement = attachedAnnotation.Parent as UIElement; // casted from DependencyObject
        Debug.Assert(annotatedElement != null, "the annotatedElement should inherit from UIElement");

        // if annotation component is already in presentation context, nothing else to do
        if (component.PresentationContext != null) return;

        // otherwise host in the appropriate adorner layer
        var layer = AdornerLayer.GetAdornerLayer(annotatedElement); // note, GetAdornerLayer requires UIElement
        if (layer == null)
        {
            if (PresentationSource.FromVisual(annotatedElement) == null)
                // The annotated element is no longer part of the application tree.
                // This probably means we are out of sync - trying to add an annotation
                // for an element that has already gone away.  Bug # 1580288 tracks
                // the need to figure this out.
                return;

            throw new InvalidOperationException(SR.Format(SR.NoPresentationContextForGivenElement, annotatedElement));
        }

        // add to the attachedAnnotations
        AddToAttachedAnnotations(attachedAnnotation, component);

        // let the annotation component know about the attached annotation
        // call add before adding to adorner layer so the component can be initialized
        component.AddAttachedAnnotation(
            attachedAnnotation); // this might cause recursion in modify if annotation component adds to annotation

        AdornerPresentationContext.HostComponent(layer, component, annotatedElement, reorder);
    }

    private void ModifyAttachedAnnotation(IAttachedAnnotation attachedAnnotation, object previousAttachedAnchor,
        AttachmentLevel previousAttachmentLevel)
    {
        Debug.Assert(attachedAnnotation != null, "attachedAnnotation should not be null");
        Debug.Assert(previousAttachedAnchor != null, "previousAttachedAnchor should not be null");

        // if there was no component found for this attached annotation
        // then we treat the modify case as an add 
        if (!_attachedAnnotations.ContainsKey(attachedAnnotation))
        {
            // this is not necessarily a bug, it can be that the old attached annotation does not have an
            // associated annotation component.
            AddAttachedAnnotation(attachedAnnotation, true);
            return;
        }

        // we have a previous component for this attached annotation
        // we find the chooser for the new attached annotation
        // and ask it to choose a component
        // 1- if it returned null then we just remove the attached annotation
        // 2- if it returned a different component, then we treat it as a remove/add
        // 3- if it returned the same component then we call ModifyAttachedAnnotation on the component
        var newComponent = FindComponent(attachedAnnotation);
        if (newComponent == null)
        {
            RemoveAttachedAnnotation(attachedAnnotation, true);
        }
        else
        {
            var currentList = _attachedAnnotations[attachedAnnotation]; //save the current list

            // if we found the new component in any of the list of components we already have for this
            // attached annotation
            if (currentList.Contains(newComponent))
            {
                // ask the components to handle the anchor modification event
                foreach (var component in currentList)
                {
                    component.ModifyAttachedAnnotation(attachedAnnotation, previousAttachedAnchor,
                        previousAttachmentLevel); // let the annotation component know
                    if (component.AttachedAnnotations.Count == 0)
                        // if component decides it can not handle it, remove it
                        component.PresentationContext.RemoveFromHost(component, true);
                }
            }
            else
            {
                // remove all components
                RemoveAttachedAnnotation(attachedAnnotation, true);

                // add the new component
                AddComponent(attachedAnnotation, newComponent, true);
            }
        }
    }

    private void AddToAttachedAnnotations(IAttachedAnnotation attachedAnnotation, IAnnotationComponent component)
    {
        Debug.Assert(attachedAnnotation != null, "attachedAnnotation should not be null");
        Debug.Assert(component != null, "component should not be null");


        if (!_attachedAnnotations.TryGetValue(attachedAnnotation, out var currentList))
        {
            currentList = new List<IAnnotationComponent>();
            _attachedAnnotations[attachedAnnotation] = currentList;
        }

        currentList.Add(component);
    }
}