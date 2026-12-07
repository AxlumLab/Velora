// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
// Exposes the basic operations that can be performed on documents. (Open,
// EnableEdit, Save)

using System;
using System.Collections.Generic;
using System.IO;

namespace MS.Internal.Documents.Application
{
    internal sealed class DocumentManager
    : ChainOfResponsiblity<IDocumentController, Document>
{
    #region Constructors
    //--------------------------------------------------------------------------
    // Constructors
    //--------------------------------------------------------------------------

    internal DocumentManager(params IDocumentController[] controllers)
        : base(controllers) { }
    #endregion Constructors

    #region Internal Methods
    //--------------------------------------------------------------------------
    // Internal Methods
    //--------------------------------------------------------------------------

    internal static DocumentManager CreateDefault()
    {
        if (_singleton == null)
        {
            _controllers.Add(new HostedController());
            _controllers.Add(new PackageController());
            _controllers.Add(new RightsController());
            _controllers.Add(new FileController());

            _singleton = new DocumentManager(
                _controllers.ToArray());

            Trace.SafeWrite(Trace.File, "DocumentManager singleton created.");
        }

        return _singleton;
    }

    internal static PackageDocument CreateDefaultDocument(
        Uri source, CriticalFileToken fileToken)
    {
        // because we have a fileToken we might be able to save
        _canSave = true;

            PackageDocument doc = new PackageDocument(
                new RightsDocument(
                new FileDocument(fileToken)))
            {
                Uri = source
            };

            return doc;
    }

    internal static PackageDocument CreateDefaultDocument(
        Uri source, Stream stream)
    {
            PackageDocument doc = new PackageDocument(
                new RightsDocument(
                new FileDocument(stream)))
            {
                Uri = source
            };

            return doc;
    }

    internal static void CleanUp()
    {
        foreach (IDocumentController controller in _controllers)
        {
            IDisposable disposable = controller as IDisposable;

            disposable?.Dispose();
        }
    }

    internal void EnableEdit(Document document)
    {
        if (document == null)
        {
            document = _current;
        }

        if (!_isEditEnabled)
        {
            _isEditEnabled = OrderByLeastDependent(DispatchEnableEdit, document);
        }
    }

    internal bool Open(Document document)
    {
        ThrowIfNull(document);

        _current = document;
        // since we just loaded the document, it is now unmodified from the saved version
        _isModified = false;
        return OrderByLeastDependent(DispatchOpen, document);
    }

    internal bool SaveAs(Document document)
    {
        if (document == null)
        {
            document = _current;
        }

        bool result = OrderByLeastDependent(DispatchSaveAsPreperation, document);

        if (result)
        {
            result = OrderByMostDependent(DispatchSaveCommit, document);
        }

        if (result)
        {
            // since we just saved the document, it is now unmodified from the saved version
            _isModified = false;
            result = OrderByLeastDependent(DispatchRebind, document);
        }

        return result;
    }

    internal bool Save(Document document)
    {
        if (document == null)
        {
            document = _current;
        }

        bool result = OrderByLeastDependent(DispatchSavePreperation, document);

        if (result)
        {
            result = OrderByMostDependent(DispatchSaveCommit, document);
        }

        // We always Rebind even if the Commit failed -- if we fail we still
        // need to Rebind the original document.
        OrderByLeastDependent(DispatchRebind, document);
        // since we just saved the document, it is now unmodified from the saved version
        _isModified = false;

        return result;
    }

    internal static void OnModify(Object sender, EventArgs args)
    {
        _isModified = true;
    }

    internal bool Reload(Document document)
    {
        if (document == null)
        {
            document = _current;
        }

        // Set IsReloadNeeded to force reloading the document
        document.IsReloadNeeded = true;

        // Dispatch a rebind operation, which will cause a reload
        return OrderByLeastDependent(DispatchRebind, document);
    }

    #endregion Internal Methods

    #region Internal Properties
    //--------------------------------------------------------------------------
    // Internal Properties
    //--------------------------------------------------------------------------

    internal bool CanSave
    {
        get
        {
            return _canSave;
        }
        set
        {
            _canSave = value;
        }
    }

    internal bool IsModified
    {
        get
        {
            PackageDocument doc = _current as PackageDocument;
            // If we don't have a PackageDocument (for example, if we are viewing
            // a read-only file), then only our internal flag is used.
            if (doc == null || doc.Package == null)
            {
                return _isModified;
            }
            else
            {
                return doc.Package.IsDirty || _isModified;
            }
        }
    }

    #endregion Internal Properties

    #region Private Methods
    //--------------------------------------------------------------------------
    // Private Methods
    //--------------------------------------------------------------------------

    private static bool DispatchEnableEdit
        (IDocumentController controller, Document document)
    {
        if ((document.Dependency != null) && (document.Dependency.Workspace == null))
        {
            Trace.SafeWrite(
                Trace.File,
                "Skipping EnableEdit for {0} because dependent Stream is null.",
                controller);
            return true;
        }
        return controller.EnableEdit(document);
    }

    private static bool DispatchOpen
        (IDocumentController controller, Document document)
    {
        if ((document.Dependency != null) && (document.Dependency.Source == null))
        {
            Trace.SafeWrite(
                Trace.File,
                "Skipping Open for {0} because dependent Stream is null.",
                controller);
            return true;
        }
        return controller.Open(document);
    }

    private static bool DispatchRebind
    (IDocumentController controller, Document document)
    {
        if ((document.Dependency != null) && (document.Dependency.Source == null))
        {
            Trace.SafeWrite(
                Trace.File,
                "Skipping Rebind for {0} because dependent Stream is null.",
                controller);
            return true;
        }
        return controller.Rebind(document);
    }

    private static bool DispatchSaveAsPreperation
        (IDocumentController controller, Document document)
    {
        if ((document.Dependency != null) && (document.Dependency.Destination == null))
        {
            Trace.SafeWrite(
                Trace.File,
                "Skipping SaveAsPreperation for {0} because dependent Stream is null.",
                controller);
            return true;
        }
        return controller.SaveAsPreperation(document);
    }

    private static bool DispatchSaveCommit
        (IDocumentController controller, Document document)
    {
        if ((document.Dependency != null) && (document.Dependency.Destination == null))
        {
            Trace.SafeWrite(
                Trace.File,
                "Skipping SaveCommit for {0} because dependent Stream is null.",
                controller);
            return true;
        }
        return controller.SaveCommit(document);
    }

    private static bool DispatchSavePreperation
        (IDocumentController controller, Document document)
    {
        if ((document.Dependency != null) && (document.Dependency.Destination == null))
        {
            Trace.SafeWrite(
                Trace.File,
                "Skipping SavePreperation for {0} because dependent Stream is null.",
                controller);
            return true;
        }
        return controller.SavePreperation(document);
    }

    private bool OrderByMostDependent(DispatchDelegate action, Document document)
    {
        return ChainOfDependencies<Document>.OrderByMostDependent(
            document,
            delegate(Document member)
            {
                return this.Dispatch(delegate(
                    IDocumentController controller,
                    Document subject)
                {
                    return action(controller, subject);
                },
                member);
            });
    }

    private bool OrderByLeastDependent(DispatchDelegate action, Document document)
    {
        return ChainOfDependencies<Document>.OrderByLeastDependent(
            document,
            delegate(Document member)
            {
                return this.Dispatch(delegate(
                    IDocumentController controller,
                    Document subject)
                {
                    return action(controller, subject);
                },
                member);
            });
    }

    private static void ThrowIfNull(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
    }
    #endregion Private Methods

    #region Private Delegates
    //--------------------------------------------------------------------------
    // Private Delegates
    //--------------------------------------------------------------------------

    private delegate bool DispatchDelegate(
        IDocumentController controller, Document document);
    #endregion Private Delegates

    #region Private Fields
    //--------------------------------------------------------------------------
    // Private Fields
    //--------------------------------------------------------------------------

    // Fields below simply prevents undesired user experience, they do not
    // impact security constraints nor are they used as protection

    private static Document _current;
    private static DocumentManager _singleton;
    private static bool _canSave;
    private static bool _isEditEnabled;
    private static bool _isModified;
    private static List<IDocumentController> _controllers =
        new List<IDocumentController>();
    #endregion Private Fields
}
}
