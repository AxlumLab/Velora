// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description:
//              OpenFolderDialog is a sealed class derived from CommonItemDialog that
//              implements folder picking-specific functions.  It contains
//              additional properties relevant only to folder open dialog.
//

using System.ComponentModel;
using System.IO;
using MS.Internal.AppModel;
using MS.Internal.Interop;

namespace Microsoft.Win32;

public sealed class OpenFolderDialog : CommonItemDialog
{
    //   We add a constructor for our OpenFolderDialog since we have
    //   additional initialization tasks to do in addition to the
    //   ones that CommonItemDialog's constructor takes care of.
    public OpenFolderDialog()
    {
        Initialize();
    }


    public string SafeFolderName
    {
        get
        {
            // Use the ItemName property to avoid directly accessing
            // the _itemNames field, then call Path.GetFileName
            // to do the actual work of stripping out the folder name
            // from the path.
            var safeFN = Path.GetFileName(CriticalItemName);

            // Check to make sure Path.GetFileName does not return null.
            // If it does, set safeFN to String.Empty instead to accomodate
            // programmers that fail to check for null when reading strings.
            safeFN ??= string.Empty;

            return safeFN;
        }
    }

    public string[] SafeFolderNames
    {
        get
        {
            // Retrieve the existing folder names into an array, then make
            // another array of the same length to hold the safe version.
            var unsafeFolderNames = CloneItemNames();
            var safeFolderNames = new string[unsafeFolderNames.Length];

            for (var i = 0; i < unsafeFolderNames.Length; i++)
            {
                // Call Path.GetFileName to retrieve only the filename
                // component of the current full path.
                safeFolderNames[i] = Path.GetFileName(unsafeFolderNames[i]);

                // Check to make sure Path.GetFileName does not return null.
                // If it does, set this filename to String.Empty instead to accomodate
                // programmers that fail to check for null when reading strings.
                if (safeFolderNames[i] == null) safeFolderNames[i] = string.Empty;
            }

            return safeFolderNames;
        }
    }

    //   If multiple folders are selected, we only return the first folder name.
    public string FolderName
    {
        get => CriticalItemName;
        set
        {
            // Allow users to set a filename to stored in _itemNames.
            // If null is passed in, we clear the entire list.
            // If we get a string, we clear the entire list and make a new one-element
            // array with the new string.
            if (value == null)
                MutableItemNames = null;
            else
                // UNDONE : ChrisAn:  This broke the save file dialog.
                //string temp = Path.GetFullPath(value); // ensure filename is valid...
                MutableItemNames = [value];
        }
    }

    public string[] FolderNames => CloneItemNames();

    //   FOS_ALLOWMULTISELECT
    //   Enables the user to select multiple items in the open dialog. 
    // 
    public bool Multiselect
    {
        get => GetOption(FOS.ALLOWMULTISELECT);
        set => SetOption(FOS.ALLOWMULTISELECT, value);
    }


    //   We override the CommonItemDialog implementation to set
    //   FOS_PICKFOLDERS in addition to the other option flags
    //   defined in CommonItemDialog.
    public override void Reset()
    {
        base.Reset();
        Initialize();
    }

    //   We overload ToString() so that we can provide a useful representation of
    //   this object for users' debugging purposes.
    public override string ToString()
    {
        return $"{base.ToString()}, FolderName: {FolderName}";
    }


    public event CancelEventHandler FolderOk;


    protected override void OnItemOk(CancelEventArgs e)
    {
        FolderOk?.Invoke(this, e);
    }


    private protected override IFileDialog CreateDialog()
    {
#if WPF_XPLAT
        throw new PlatformNotSupportedException();
#else
        return (IFileDialog)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(CLSID.FileOpenDialog)));
#endif
    }


    //  Provides the actual implementation of initialization tasks.
    //  Initialize() is called from both the constructor and the
    //  public Reset() function to set default values for member
    //  variables and for the options bitmask.
    //
    //  We only perform OpenFolderDialog() specific reset tasks here;
    //  it's the calling code's responsibility to ensure that the
    //  base is initialized first.
    private void Initialize()
    {
        // FOS_FILEMUSTEXIST
        // Folder must exist. Otherwise, the folder name remaining in
        // text box might be returned as a nested folder. This flag is
        // now enforced by FOS_PICKFOLDERS in the native API.
        SetOption(FOS.FILEMUSTEXIST, true);

        // FOS_PICKFOLDERS
        // This is a folder selecting dialog.
        SetOption(FOS.PICKFOLDERS, true);
    }
}