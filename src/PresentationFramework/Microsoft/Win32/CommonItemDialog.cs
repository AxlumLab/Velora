// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using MS.Internal.AppModel;
using MS.Internal.Interop;
// There are THREE definitions of HRESULT. Two in ErrorCodes, and one in wgx_render.cs.
// wgx_render.cs wins if we don't explicitly define it here.
using HRESULT = MS.Internal.Interop.HRESULT;
using MS.Win32;

namespace Microsoft.Win32;

public abstract class CommonItemDialog : CommonDialog
{
    private string _defaultDirectory; // Starting directory if no recent


    // _dialogOptions is a set of bit flags used to control the behavior
    // of the Win32 dialog box.
    private FOS _dialogOptions;

    // We store the handle of the file dialog inside our class
    // for a variety of purposes (like getting the title of the dialog
    // box when we need to show a message box with the same title bar caption)
    private IntPtr _hwndFileDialog;
    private string _initialDirectory; // Starting directory

    // This is the array that stores the item(s) the user selected in the
    // dialog box.  If Multiselect is not enabled, only the first element
    // of this array will be used.
    private string _rootDirectory; // Topmost directory

    // These private variables store data for the various public properties
    // that control the appearance of the file dialog box.
    private string _title; // Title bar of the message box

    private protected CommonItemDialog()
    {
        // Call Initialize to set defaults for fields
        // and to set defaults for some option flags.
        // Initialize() is also called from the virtual
        // Reset() function to restore defaults.
        Initialize();
    }


    //   FOS_DONTADDTORECENT
    //   Do not add the item being opened or saved to the recent documents list (SHAddToRecentDocs).
    //
    public bool AddToRecent
    {
        get => !GetOption(FOS.DONTADDTORECENT);
        set => SetOption(FOS.DONTADDTORECENT, !value);
    }

    public Guid? ClientGuid { get; set; }

    public string DefaultDirectory
    {
        get =>
            // Avoid returning a null string - return String.Empty instead.
            _defaultDirectory ?? string.Empty;
        set => _defaultDirectory = value;
    }

    //   The actual flag is FOS_NODEREFERENCELINKS (set = do not dereference, unset = deref) -
    //   while we have true = dereference and false=do not dereference.  Because we expose
    //   the opposite of the Windows flag as a property to be clearer, we need to negate
    //   the value in both the getter and the setter here.
    public bool DereferenceLinks
    {
        get => !GetOption(FOS.NODEREFERENCELINKS);
        set => SetOption(FOS.NODEREFERENCELINKS, !value);
    }

    public string InitialDirectory
    {
        get =>
            // Avoid returning a null string - return String.Empty instead.
            _initialDirectory ?? string.Empty;
        set => _initialDirectory = value;
    }

    public string RootDirectory
    {
        get =>
            // Avoid returning a null string - return String.Empty instead.
            _rootDirectory ?? string.Empty;
        set => _rootDirectory = value;
    }

    //   FOS_FORCESHOWHIDDEN
    //   Include hidden and system items.
    //
    public bool ShowHiddenItems
    {
        get => GetOption(FOS.FORCESHOWHIDDEN);
        set => SetOption(FOS.FORCESHOWHIDDEN, value);
    }

    public string Title
    {
        get =>
            // Avoid returning a null string - return String.Empty instead.
            _title ?? string.Empty;
        set => _title = value;
    }

    //   If false, the file dialog boxes will allow invalid characters in the returned file name.
    //   We are actually responsible for dealing with this flag - it determines whether all of the
    //   processing in ProcessFileNames (which includes things such as the AddExtension feature)
    //   occurs.
    public bool ValidateNames
    {
        get => !GetOption(FOS.NOVALIDATE);
        set => SetOption(FOS.NOVALIDATE, !value);
    }

    public IList<FileDialogCustomPlace> CustomPlaces { get; set; }


    //   If multiple files are selected, we only return the first filename.
    private protected string CriticalItemName
    {
        get
        {
            if (MutableItemNames?.Length > 0) return MutableItemNames[0];

            return string.Empty;
        }
    }

    private protected string[] MutableItemNames { get; set; }


    //   When showing message boxes onscreen, we want them to have the
    //   same title bar as the file open or save dialog itself.  We can't
    //   just use the Title property, because if it's null the operating
    //   system substitutes a standard localized title.
    //
    //   The solution is this private property, which returns the title of the
    //   file dialog (using the stored handle of the dialog _hwndFileDialog to
    //   call GetWindowText).
    //
    //   It is designed to only be called by MessageBoxWithFocusRestore.
    private string DialogCaption
    {
        get
        {
            if (!UnsafeNativeMethods.IsWindow(new HandleRef(this, _hwndFileDialog))) return string.Empty;

            // Determine the length of the text we want to retrieve...
            int textLen = UnsafeNativeMethods.GetWindowTextLength(new HandleRef(this, _hwndFileDialog));
            // then make a StringBuilder...
            StringBuilder sb = new(textLen + 1);
            // and call GetWindowText to fill it up...
            UnsafeNativeMethods.GetWindowText(new HandleRef(this, _hwndFileDialog),
                sb /*target string*/,
                sb.Capacity /* max # of chars to copy before truncation occurs */
            );
            // then return the results.
            return sb.ToString();
        }
    }


    public override void Reset()
    {
        Initialize();
    }

    //   We overload ToString() so that we can provide a useful representation of
    //   this object for users' debugging purposes.
    public override string ToString()
    {
        return $"{base.ToString()}: Title: {Title}";
    }


    protected virtual void OnItemOk(CancelEventArgs e)
    {
    }

    //  Because this class, CommonItemDialog, is the parent class for OpenFileDialog
    //  SaveFileDialog and OpenFolderDialog, this function will perform the common setup tasks
    //  shared between the dialogs.
    //
    protected override bool RunDialog(IntPtr hwndOwner)
    {
#if WPF_XPLAT
        return false;
#else
        IFileDialog dialog = CreateDialog();

        PrepareDialog(dialog);

        using (VistaDialogEvents events = new VistaDialogEvents(dialog, HandleItemOk))
        {
            return dialog.Show(hwndOwner).Succeeded;
        }
#endif
    }


    internal bool GetOption(FOS option)
    {
        return (_dialogOptions & option) != 0;
    }

    internal void SetOption(FOS option, bool value)
    {
        if (value)
            // if value is true, bitwise OR the option with _dialogOptions
            _dialogOptions |= option;
        else
            // if value is false, AND the bitwise complement of the
            // option with _dialogOptions
            _dialogOptions &= ~option;
    }

    internal bool MessageBoxWithFocusRestore(string message,
        MessageBoxButton buttons,
        MessageBoxImage image)
    {
        var ret = false;

        // Get the window that currently has focus and temporarily cache a handle to it
        IntPtr focusHandle = UnsafeNativeMethods.GetFocus();

        try
        {
            // Show the message box and compare the return value to MessageBoxResult.Yes to get the
            // actual return value.
            ret = MessageBox.Show(message, DialogCaption, buttons, image, MessageBoxResult.OK /*default button is OK*/,
                      0)
                  ==
                  MessageBoxResult.Yes;
        }
        finally
        {
            // Return focus to the window that had focus before we showed the messagebox.
            // SetFocus can handle improper hwnd values, including null.
            UnsafeNativeMethods.SetFocus(new HandleRef(this, focusHandle));
        }

        return ret;
    }


    private protected abstract IFileDialog CreateDialog();

    private protected virtual void PrepareDialog(IFileDialog dialog)
    {
        if (ClientGuid is Guid guid) dialog.SetClientGuid(ref guid);

        if (!string.IsNullOrEmpty(DefaultDirectory))
        {
            IShellItem defaultDirectory = ShellUtil.GetShellItemForPath(DefaultDirectory);
            if (defaultDirectory != null) dialog.SetDefaultFolder(defaultDirectory);
        }

        if (!string.IsNullOrEmpty(InitialDirectory))
        {
            IShellItem initialDirectory = ShellUtil.GetShellItemForPath(InitialDirectory);
            if (initialDirectory != null)
            {
                // Setting both of these so the dialog doesn't display errors when a remembered folder is missing.
                if (string.IsNullOrEmpty(DefaultDirectory)) dialog.SetDefaultFolder(initialDirectory);
                dialog.SetFolder(initialDirectory);
            }
        }

        if (!string.IsNullOrEmpty(RootDirectory))
        {
            IShellItem rootDirectory = ShellUtil.GetShellItemForPath(RootDirectory);
            if (rootDirectory != null && dialog is IFileDialog2 dialog2) dialog2.SetNavigationRoot(rootDirectory);
        }

        dialog.SetTitle(Title);
        dialog.SetFileName(CriticalItemName);

        var options = _dialogOptions;
        dialog.SetOptions(options);

        var places = CustomPlaces;
        if (places != null && places.Count != 0)
            foreach (var customPlace in places)
            {
                var shellItem = ResolveCustomPlace(customPlace);
                if (shellItem != null)
                    try
                    {
                        dialog.AddPlace(shellItem, FDAP.BOTTOM);
                    }
                    catch (ArgumentException)
                    {
                        // The dialog doesn't allow some ShellItems to be set as Places (like device ports).
                        // Silently swallow errors here.
                    }
            }
    }

    // The FileOk event expects all properties to be set, but if the event is cancelled, they need to be reverted.
    // This method is called inside a try block, and inheritors can store any data to be reverted in the revertState.
    private protected virtual bool TryHandleItemOk(IFileDialog dialog, out object revertState)
    {
        revertState = null;
        return true;
    }

    // This method is called inside a finally block when OK event was cancelled.
    // Inheritors should revert properties to the state before the dialog was shown, so that it can be shown again.
    private protected virtual void RevertItemOk(object state)
    {
    }

    private protected string[] CloneItemNames()
    {
        if (MutableItemNames == null) return [];

        return (string[])MutableItemNames.Clone();
    }


    //  Provides the actual implementation of initialization tasks.
    //  Initialize() is called from both the constructor and the
    //  public Reset() function to set default values for member
    //  variables and for the options bitmask.
    private void Initialize()
    {
        //
        // Initialize Options Flags
        //
        _dialogOptions = 0; // _dialogOptions is an int containing a set of
        // bit flags used to initialize the dialog box.
        // Within our code, we only use GetOption and SetOption
        // (change from Windows Forms, which sometimes directly
        // modified _dialogOptions).  As such, we initialize to 0
        // here and then call SetOption to get _dialogOptions
        // into the default state.

        //
        // Set some default options
        //
        // - Specifies that the user can type only valid paths and file names. If this flag is
        //   used and the user types an invalid path and file name in the File Name entry field,
        //   we will display a warning in a message box.
        SetOption(FOS.PATHMUSTEXIST, true);

        // - Force no mini mode for the SaveFileDialog.
        SetOption(FOS.DEFAULTNOMINIMODE, true);

        // Only accept physically backed locations.
        SetOption(FOS.FORCEFILESYSTEM, true);

        //
        // Initialize additional properties
        //
        MutableItemNames = null;
        _title = null;
        _initialDirectory = null;
        _defaultDirectory = null;
        _rootDirectory = null;

        // Set this to an empty list so callers can simply add to it.  They can also replace it wholesale.
        CustomPlaces = new List<FileDialogCustomPlace>();
        ClientGuid = null;
    }

    private bool HandleItemOk(IFileDialog dialog)
    {
        // When this callback occurs, the HWND is visible and we need to
        // grab it because it is used for various things like looking up the
        // DialogCaption.
        UnsafeNativeMethods.IOleWindow oleWindow = (UnsafeNativeMethods.IOleWindow)dialog;
        oleWindow.GetWindow(out _hwndFileDialog);

        var saveItemNames = MutableItemNames;
        object saveState = null;
        var ok = false;

        try
        {
            var shellItems = ResolveResults(dialog);
            MutableItemNames = GetParsingNames(shellItems);

            if (TryHandleItemOk(dialog, out saveState))
            {
                var cancelArgs = new CancelEventArgs();
                OnItemOk(cancelArgs);
                ok = !cancelArgs.Cancel;
            }
        }
        finally
        {
            if (!ok)
            {
                RevertItemOk(saveState);
                MutableItemNames = saveItemNames;
            }
        }

        return ok;
    }

    private static string[] GetParsingNames(IShellItem[] items)
    {
        if (items == null) return null;

        var names = new string[items.Length];
        for (var i = 0; i < items.Length; i++) names[i] = items[i].GetDisplayName(SIGDN.DESKTOPABSOLUTEPARSING);
        return names;
    }

    private static IShellItem[] ResolveResults(IFileDialog dialog)
    {
        // covers both file and folder dialogs
        if (dialog is IFileOpenDialog openDialog)
        {
            var results = openDialog.GetResults();
            var count = results.GetCount();

            var items = new IShellItem[count];
            for (uint i = 0; i < count; ++i) items[i] = results.GetItemAt(i);

            return items;
        }

        var item = dialog.GetResult();
        return [item];
    }

    private static IShellItem ResolveCustomPlace(FileDialogCustomPlace customPlace)
    {
        // Use the KnownFolder Guid if it exists.  Otherwise use the Path.
        return ShellUtil.GetShellItemForPath(ShellUtil.GetPathForKnownFolder(customPlace.KnownFolder) ??
                                             customPlace.Path);
    }


    private protected sealed class VistaDialogEvents : IFileDialogEvents, IDisposable
    {
        public delegate bool OnOkCallback(IFileDialog dialog);

        private readonly IFileDialog _dialog;
        private readonly uint _eventCookie;

        private readonly OnOkCallback _okCallback;

        public VistaDialogEvents(IFileDialog dialog, OnOkCallback okCallback)
        {
            _dialog = dialog;
            _eventCookie = dialog.Advise(this);
            _okCallback = okCallback;
        }

        void IDisposable.Dispose()
        {
            _dialog.Unadvise(_eventCookie);
        }

        HRESULT IFileDialogEvents.OnFileOk(IFileDialog pfd)
        {
            return _okCallback(pfd) ? HRESULT.S_OK : HRESULT.S_FALSE;
        }

        HRESULT IFileDialogEvents.OnFolderChanging(IFileDialog pfd, IShellItem psiFolder)
        {
            return HRESULT.E_NOTIMPL;
        }

        HRESULT IFileDialogEvents.OnFolderChange(IFileDialog pfd)
        {
            return HRESULT.S_OK;
        }

        HRESULT IFileDialogEvents.OnSelectionChange(IFileDialog pfd)
        {
            return HRESULT.S_OK;
        }

        HRESULT IFileDialogEvents.OnShareViolation(IFileDialog pfd, IShellItem psi, out FDESVR pResponse)
        {
            pResponse = FDESVR.DEFAULT;
            return HRESULT.S_OK;
        }

        HRESULT IFileDialogEvents.OnTypeChange(IFileDialog pfd)
        {
            return HRESULT.S_OK;
        }

        HRESULT IFileDialogEvents.OnOverwrite(IFileDialog pfd, IShellItem psi, out FDEOR pResponse)
        {
            pResponse = FDEOR.DEFAULT;
            return HRESULT.S_OK;
        }
    }
}