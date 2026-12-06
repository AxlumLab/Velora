// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using System.Windows;
using MS.Internal.AppModel;
using MS.Internal.Interop;

//
// 
// Description:
//              SaveFileDialog is a sealed class derived from FileDialog that
//              implements File Save dialog-specific functions.  It contains
//              additional properties relevant only to save dialogs.
//
// 


namespace Microsoft.Win32;

public sealed class SaveFileDialog : FileDialog
{
    //   We add a constructor for our SaveFileDialog since we have
    //   additional initialization tasks to do in addition to the
    //   ones that FileDialog's constructor takes care of.
    public SaveFileDialog()
    {
        Initialize();
    }


    //   If the user specifies a file that does not exist, this flag causes our code
    //   to prompt the user for permission to create the file. If the user chooses 
    //   to create the file, the dialog box closes and the function returns the 
    //   specified name; otherwise, the dialog box remains open.
    //
    //   We use our own prompt, so not using FOS_CREATEPROMPT (which is for open dialogs only).
    // 
    public bool CreatePrompt { get; set; }

    public bool CreateTestFile
    {
        get => !GetOption(FOS.NOTESTFILECREATE);
        set => SetOption(FOS.NOTESTFILECREATE, !value);
    }

    //   Causes our code to generate a message box if the selected file already 
    //   exists. The user must confirm whether to overwrite the file.
    //  
    //   We use our own prompt, so not using FOS_OVERWRITEPROMPT (for backward compatibility).
    //
    public bool OverwritePrompt { get; set; }


    public Stream OpenFile()
    {
        // Extract the first filename from the ItemNames list.
        var filename = CriticalItemName;

        // If we got an empty or null filename, throw an exception to
        // tell the user we don't have any files to open.
        if (string.IsNullOrEmpty(filename)) throw new InvalidOperationException(SR.FileNameMustNotBeNull);

        // Create a new FileStream from the file and return it.
        return new FileStream(filename, FileMode.Create, FileAccess.ReadWrite);
    }

    //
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


    internal override bool PromptUserIfAppropriate(string fileName)
    {
        // First, call the FileDialog implementation of PromptUserIfAppropriate
        // so any processing that happens there can occur.  If it returns false,
        // we'll stop processing (to avoid showing more than one message box 
        // before returning control to the user) and return false as well.
        if (!base.PromptUserIfAppropriate(fileName)) return false;

        var fExist = File.Exists(fileName);

        // If the file does not exist, check if CreatePrompt is
        // set.  If so, display the appropriate message box and act
        // on the user's choice.
        // Note that File.Exists requires a full path as a parameter.
        if (CreatePrompt && !fExist)
            if (!PromptFileCreate(fileName))
                return false;

        // If the file already exists, check if OverwritePrompt is
        // set.  If so, display the appropriate message box and act
        // on the user's choice.
        // Note that File.Exists requires a full path as a parameter.
        if (OverwritePrompt && fExist)
            if (!PromptFileOverwrite(fileName))
                return false;

        // Since all dialog boxes we showed resulted in a positive outcome,
        // returning true allows the file dialog box to close.
        return true;
    }

    private protected override IFileDialog CreateDialog()
    {
#if WPF_XPLAT
        throw new PlatformNotSupportedException();
#else
        return (IFileDialog)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(CLSID.FileSaveDialog)));
#endif
    }


    //  Provides the actual implementation of initialization tasks.
    //  Initialize() is called from both the constructor and the
    //  public Reset() function to set default values for member
    //  variables and for the options bitmask.
    //
    //  We only perform SaveFileDialog() specific reset tasks here;
    //  it's the calling code's responsibility to ensure that the
    //  base is initialized first.
    private void Initialize()
    {
        // Causes the Save As dialog box to generate a message box if 
        // the selected file already exists. The user must confirm 
        // whether to overwrite the file.  Default is true.
        OverwritePrompt = true;
    }

    private bool PromptFileCreate(string fileName)
    {
        return MessageBoxWithFocusRestore(SR.Format(SR.FileDialogCreatePrompt, fileName),
            MessageBoxButton.YesNo, MessageBoxImage.Warning);
    }

    private bool PromptFileOverwrite(string fileName)
    {
        return MessageBoxWithFocusRestore(SR.Format(SR.FileDialogOverwritePrompt, fileName),
            MessageBoxButton.YesNo, MessageBoxImage.Warning);
    }
}