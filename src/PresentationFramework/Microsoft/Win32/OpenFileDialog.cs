// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using MS.Internal.AppModel;
using MS.Internal.Interop;
using System;
using SR = System.Windows.SR;

//
// 
// Description:
//              OpenFileDialog is a sealed class derived from FileDialog that
//              implements File Open dialog-specific functions.  It contains
//              additional properties relevant only to open dialogs.
//


namespace Microsoft.Win32;

public sealed class OpenFileDialog : FileDialog
{
    //   We add a constructor for our OpenFileDialog since we have
    //   additional initialization tasks to do in addition to the
    //   ones that FileDialog's constructor takes care of.
    public OpenFileDialog()
    {
        Initialize();
    }


    //   FOS_FORCEPREVIEWPANEON
    //   Indicates to the Open dialog box that the preview pane should always be displayed.
    //
    public bool ForcePreviewPane
    {
        get => GetOption(FOS.FORCEPREVIEWPANEON);
        set => SetOption(FOS.FORCEPREVIEWPANEON, value);
    }

    //   FOS_ALLOWMULTISELECT
    //   Enables the user to select multiple items in the open dialog. 
    // 
    public bool Multiselect
    {
        get => GetOption(FOS.ALLOWMULTISELECT);
        set => SetOption(FOS.ALLOWMULTISELECT, value);
    }

    //  ShowReadOnly currently not supported #6346
    public bool ReadOnlyChecked { get; set; }

    //  ShowReadOnly currently not supported #6346
    public bool ShowReadOnly { get; set; }


    public Stream OpenFile()
    {
        var filename = CriticalItemName;

        // If we got an empty or null filename, throw an exception to
        // tell the user we don't have any files to open.
        if (string.IsNullOrEmpty(filename)) throw new InvalidOperationException(SR.FileNameMustNotBeNull);

        return new FileStream(filename, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    public Stream[] OpenFiles()
    {
        // Cache ItemNames to avoid perf issues as per
        // FxCop #CA1817
        var cachedFileNames = CloneItemNames();

        // Create an array to hold the streams that is exactly
        // as long as FileNames.
        var streams = new Stream[cachedFileNames.Length];

        // For each element in FileNames:
        for (var i = 0; i < cachedFileNames.Length; i++)
        {
            // Verify that the filename at this index in the FileNames
            // array is not null or empty.
            var filename = cachedFileNames[i];

            if (string.IsNullOrEmpty(filename)) throw new InvalidOperationException(SR.FileNameMustNotBeNull);

            // Open the file and add it to the list of streams.
            streams[i] = new FileStream(filename, FileMode.Open, FileAccess.Read, FileShare.Read);
        }

        // Return the array of open streams.
        return streams;
    }

    //   We override the FileDialog implementation to set a default
    //   for FOS_FILEMUSTEXIST in addition to the other option flags
    //   defined in FileDialog.
    public override void Reset()
    {
        // it is VERY important that the base.reset() call remain here
        // and be located at the top of this function.
        // Since most of the initialization for this class is actually
        // done in the FileDialog class, we must call that implementation
        // before we can finish with the Initialize() call specific to our
        // derived class.
        base.Reset();

        Initialize();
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
    //  We only perform OpenFileDialog() specific reset tasks here;
    //  it's the calling code's responsibility to ensure that the
    //  base is initialized first.
    //
    private void Initialize()
    {
        // FOS_FILEMUSTEXIST
        // Specifies that the user can type only names of existing files
        // in the File Name entry field. If this flag is specified and 
        // the user enters an invalid name, we display a warning in a 
        // message box.   Implies FOS_PATHMUSTEXIST.
        SetOption(FOS.FILEMUSTEXIST, true);
    }
}