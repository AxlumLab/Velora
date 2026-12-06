// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//     The AnnotationStore abstract class provides the basic API for
//     storing and retrieving annotations.  
//     Spec: CAF%20Storage%20Spec.doc
//

namespace System.Windows.Annotations.Storage;

public abstract class AnnotationStore : IDisposable
{
    // Tracks the state of this store - closed or not


    public abstract bool AutoFlush { get; set; }


    protected object SyncRoot { get; } = new();

    protected bool IsDisposed { get; private set; }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    ~AnnotationStore()
    {
        Dispose(false);
    }


    public abstract void AddAnnotation(Annotation newAnnotation);

    public abstract Annotation DeleteAnnotation(Guid annotationId);

    public abstract IList<Annotation> GetAnnotations(ContentLocator anchorLocator);

    public abstract IList<Annotation> GetAnnotations();

    public abstract Annotation GetAnnotation(Guid annotationId);

    public abstract void Flush();


    public event StoreContentChangedEventHandler StoreContentChanged;

    public event AnnotationAuthorChangedEventHandler AuthorChanged;

    public event AnnotationResourceChangedEventHandler AnchorChanged;

    public event AnnotationResourceChangedEventHandler CargoChanged;


    protected virtual void Dispose(bool disposing)
    {
        lock (SyncRoot)
        {
            if (!IsDisposed)
            {
                if (disposing)
                {
                    // Do nothing here - subclasses will override this 
                    // method and dispose of things as appropriate
                }

                IsDisposed = true;
            }
        }
    }

    protected virtual void OnAuthorChanged(AnnotationAuthorChangedEventArgs args)
    {
        AnnotationAuthorChangedEventHandler authorChanged = null;

        // Ignore null authors added to an annotation
        if (args.Author == null)
            return;

        lock (SyncRoot)
        {
            authorChanged = AuthorChanged;
        }

        if (AutoFlush) Flush();

        if (authorChanged != null) authorChanged(this, args);
    }

    protected virtual void OnAnchorChanged(AnnotationResourceChangedEventArgs args)
    {
        AnnotationResourceChangedEventHandler anchorChanged = null;

        // Ignore null resources added to an annotation
        if (args.Resource == null)
            return;

        lock (SyncRoot)
        {
            anchorChanged = AnchorChanged;
        }

        if (AutoFlush) Flush();

        if (anchorChanged != null) anchorChanged(this, args);
    }

    protected virtual void OnCargoChanged(AnnotationResourceChangedEventArgs args)
    {
        AnnotationResourceChangedEventHandler cargoChanged = null;

        // Ignore null resources added to an annotation
        if (args.Resource == null)
            return;

        lock (SyncRoot)
        {
            cargoChanged = CargoChanged;
        }

        if (AutoFlush) Flush();

        if (cargoChanged != null) cargoChanged(this, args);
    }

    protected virtual void OnStoreContentChanged(StoreContentChangedEventArgs e)
    {
        StoreContentChangedEventHandler storeContentChanged = null;

        lock (SyncRoot)
        {
            storeContentChanged = StoreContentChanged;
        }

        if (AutoFlush) Flush();

        if (storeContentChanged != null) storeContentChanged(this, e);
    }
}