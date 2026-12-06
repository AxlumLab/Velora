// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//              FileDialog is an abstract class derived from CommonItemDialog
//              that implements shared functionality common to both File
//              Open and File Save common dialogs.
//              Creation of the specific IFileOpenDialog and IFileSaveDialog are
//              deferred to the derived classes.
//

using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using MS.Internal;
using MS.Internal.AppModel;
using MS.Internal.Interop;

namespace Microsoft.Win32;

public abstract class FileDialog : CommonItemDialog
{
    private string _defaultExtension; // Extension appended first if AddExtension

    // is enabled
    private string _filter; // The file extension filters that display

    // in the "Files of Type" box in the dialog

    private protected FileDialog()
    {
        // Call Initialize to set defaults for fields
        // and to set defaults for some option flags.
        // Initialize() is also called from the virtual
        // Reset() function to restore defaults.
        Initialize();
    }


    public string SafeFileName
    {
        get
        {
            // Use the FileName property to avoid directly accessing
            // the _itemNames field, then call Path.GetFileName
            // to do the actual work of stripping out the file name
            // from the path.
            var safeFN = Path.GetFileName(CriticalItemName);

            // Check to make sure Path.GetFileName does not return null.
            // If it does, set safeFN to String.Empty instead to accomodate
            // programmers that fail to check for null when reading strings.
            safeFN ??= string.Empty;

            return safeFN;
        }
    }

    public string[] SafeFileNames
    {
        get
        {
            // Retrieve the existing filenames into an array, then make
            // another array of the same length to hold the safe version.
            var unsafeFileNames = CloneItemNames();
            var safeFileNames = new string[unsafeFileNames.Length];

            for (var i = 0; i < unsafeFileNames.Length; i++)
            {
                // Call Path.GetFileName to retrieve only the filename
                // component of the current full path.
                safeFileNames[i] = Path.GetFileName(unsafeFileNames[i]);

                // Check to make sure Path.GetFileName does not return null.
                // If it does, set this filename to String.Empty instead to accomodate
                // programmers that fail to check for null when reading strings.
                if (safeFileNames[i] == null) safeFileNames[i] = string.Empty;
            }

            return safeFileNames;
        }
    }

    //   If multiple files are selected, we only return the first filename.
    public string FileName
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
                // UNDONE : This broke the save file dialog.
                //string temp = Path.GetFullPath(value); // ensure filename is valid...
                MutableItemNames = [value];
        }
    }

    public string[] FileNames => CloneItemNames();

    //   The behavior governed by this property depends
    //   on whether CheckFileExists is set and whether the
    //   filter contains a valid extension to use.  For
    //   details, see the ProcessFileNames function.
    public bool AddExtension { get; set; }

    //   FOS_FILEMUSTEXIST is only used for Open dialog
    //   boxes, according to MSDN.  It implies
    //   FOS_PATHMUSTEXIST and "cannot be used" with a
    //   Save As dialog box...  in practice, it seems
    //   to be ignored when used with Save As boxes
    public bool CheckFileExists
    {
        get => GetOption(FOS.FILEMUSTEXIST);
        set => SetOption(FOS.FILEMUSTEXIST, value);
    }


    public bool CheckPathExists
    {
        get => GetOption(FOS.PATHMUSTEXIST);
        set => SetOption(FOS.PATHMUSTEXIST, value);
    }

    public string DefaultExt
    {
        get =>
            // For string properties, it's important to not return null, as an empty
            // string tends to make more sense to beginning developers.
            _defaultExtension ?? string.Empty;

        set
        {
            if (value != null)
            {
                if (value.StartsWith('.')) // Allow calling code to provide extensions like ".ext" -
                    value = value[1..]; // but strip out the period to leave only "ext"
                else if (value.Length == 0) // Normalize empty strings to null.
                    value = null;
            }

            _defaultExtension = value;
        }
    }

    //   The filter string also controls how the AddExtension feature behaves.  For
    //   details, see the ProcessFileNames method.
    public string Filter
    {
        get =>
            // For string properties, it's important to not return null, as an empty
            // string tends to make more sense to beginning developers.
            _filter ?? string.Empty;

        set
        {
            if (!string.Equals(value, _filter,
                    StringComparison.Ordinal)) // different filter than what we have stored already
            {
                var updatedFilter = value;

                if (!string.IsNullOrEmpty(updatedFilter))
                {
                    // Require the number of segments of the filter string to be even -
                    // in other words, there must only be matched pairs of description and
                    // file extensions.
                    //
                    // This implicitly requires there to be at least one vertical bar in
                    // the filter string - or else formatsCount will be 1, resulting in an
                    // ArgumentException.
                    var formatsCount = updatedFilter.AsSpan().Count('|');

                    if (formatsCount % 2 == 0) throw new ArgumentException(SR.FileDialogInvalidFilter);
                }
                else
                {
                    // catch cases like null or "" where the filter string is not invalid but
                    // also not substantive.  We set value to null so that the assignment
                    // below picks up null as the new value of _filter.
                    updatedFilter = null;
                }

                _filter = updatedFilter;
            }
        }
    }

    //   Using 1 as the index of the first filter entry is counterintuitive for C#/C++
    //   developers, but is a side effect of a Win32 feature that allows you to add a template
    //   filter string that is filled in when the user selects a file for future uses of the dialog.
    //   We don't support that feature, so only values >1 are valid.
    //
    //   For details, see MSDN docs for OPENFILENAME Structure, nFilterIndex
    public int FilterIndex { get; set; }

    public bool RestoreDirectory
    {
        get => GetOption(FOS.NOCHANGEDIR);
        set => SetOption(FOS.NOCHANGEDIR, value);
    }


    public override void Reset()
    {
        base.Reset();
        Initialize();
    }

    //   We overload ToString() so that we can provide a useful representation of
    //   this object for users' debugging purposes.
    public override string ToString()
    {
        return $"{base.ToString()}, FileName: {FileName}";
    }


    public event CancelEventHandler FileOk;


    protected override void OnItemOk(CancelEventArgs e)
    {
        FileOk?.Invoke(this, e);
    }


    internal virtual bool PromptUserIfAppropriate(string fileName)
    {
        var fileExists = true;

        // The only option we deal with in this implementation of
        // PromptUserIfAppropriate is FOS_FILEMUSTEXIST.
        if (GetOption(FOS.FILEMUSTEXIST))
        {
            try
            {
                // File.Exists requires a full path, so we call GetFullPath on
                // the filename before checking if it exists.
                var tempPath = Path.GetFullPath(fileName);
                fileExists = File.Exists(tempPath);
            }
            // FileIOPermission constructor will throw on invalid paths.
            catch (PathTooLongException)
            {
                fileExists = false;
            }

            if (!fileExists)
                // file does not exist, we can't continue
                // and must display an error
                // Display the message box
                PromptFileNotFound(fileName);
        }

        return fileExists;
    }


    private protected override void PrepareDialog(IFileDialog dialog)
    {
        base.PrepareDialog(dialog);

        dialog.SetDefaultExtension(DefaultExt);

        var filterItems = GetFilterItems(Filter);
        if (filterItems.Length > 0)
        {
            dialog.SetFileTypes((uint)filterItems.Length, filterItems);
            dialog.SetFileTypeIndex(unchecked((uint)FilterIndex));
        }
    }

    private protected override bool TryHandleItemOk(IFileDialog dialog, out object restoreState)
    {
        restoreState = FilterIndex;
        var filterIndexTemp = dialog.GetFileTypeIndex();
        FilterIndex = unchecked((int)filterIndexTemp);
        return ProcessFileNames();
    }

    private protected override void RevertItemOk(object state)
    {
        FilterIndex = (int)state;
    }


    //  Provides the actual implementation of initialization tasks.
    //  Initialize() is called from both the constructor and the
    //  public Reset() function to set default values for member
    //  variables and for the options bitmask.
    private void Initialize()
    {
        // - Specifies that we should add the default extension automatically if the
        //   user does not enter it in themselves in ProcessFileNames.  (See that function for
        //   details.)
        AddExtension = true;

        //
        // Initialize additional properties
        //
        _defaultExtension = null;
        _filter = null;
        FilterIndex = 1; // The index of the first filter entry is 1, not 0.
        // 0 is reserved for the custom filter functionality
        // provided by Windows, which we do not expose to the user.
    }

    private bool ProcessFileNames()
    {
        // Only process the filenames if FOS_NOVALIDATE is not set.
        if (!GetOption(FOS.NOVALIDATE))
        {
            // Call the FilterExtensions private property to get
            // a list of valid extensions from the filter(s).
            // The first extension from FilterExtensions is the
            // default extension.
            var extensions = GetFilterExtensions();

            // For each filename:
            //      -  Process AddExtension
            //      -  Call PromptUserIfAppropriate to display necessary dialog boxes.
            for (var i = 0; i < MutableItemNames.Length; i++)
            {
                var fileName = MutableItemNames[i];

                // If AddExtension is enabled and we do not already have an extension:
                if (AddExtension && !Path.HasExtension(fileName))
                {
                    // Loop through all extensions, starting with the default extension
                    foreach (var extension in extensions)
                    {
                        // Assert for a valid extension
                        Invariant.Assert(!extension.StartsWith('.'),
                            "FileDialog.GetFilterExtensions should not return things starting with '.'");

                        var currentExtension = Path.GetExtension(fileName);

                        // Assert to make sure Path.GetExtension behaves as we think it should, returning
                        // "" if the string is empty and something beginnign with . otherwise.
                        Invariant.Assert(currentExtension.Length == 0 || currentExtension.StartsWith('.'),
                            "Path.GetExtension should return something that starts with '.'");

                        // Because we check Path.HasExtension above, files should
                        // theoretically not have extensions at this stage - but
                        // we'll go ahead and remove an existing extension if it
                        // somehow slipped through.
                        //
                        // Strip out any extension that may be remaining and place the rest
                        // of the filename in s.

                        string newFilename;
                        if (extension.AsSpan().ContainsAny('*', '?'))
                            // we don't want to append the extension if it contains wild cards
                            newFilename = fileName[..^currentExtension.Length];
                        else
                            newFilename =
                                $"{fileName.AsSpan(0, fileName.Length - currentExtension.Length)}.{extension}";

                        // If FOS_FILEMUSTEXIST is not set, or if it is set but the filename we generated
                        // does in fact exist, we update fileName and stop trying new extensions.
                        if (!GetOption(FOS.FILEMUSTEXIST) || File.Exists(newFilename))
                        {
                            fileName = newFilename;
                            break;
                        }
                    }

                    // Store this filename back in the _itemNames array.
                    MutableItemNames[i] = fileName;
                }

                // Call PromptUserIfAppropriate to show necessary dialog boxes.
                if (!PromptUserIfAppropriate(fileName))
                    // We don't want to display a bunch of message boxes
                    // if one has already determined we need to return to
                    // the file dialog, so we will return false to short
                    // circuit additional processing.
                    return false;
            }
        }

        return true;
    }

    private void PromptFileNotFound(string fileName)
    {
        MessageBoxWithFocusRestore(SR.Format(SR.FileDialogFileNotFound, fileName),
            MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private static COMDLG_FILTERSPEC[] GetFilterItems(string filter)
    {
        // Expecting pipe delimited filter string pairs.
        // First is the label, second is semi-colon delimited list of extensions.
        COMDLG_FILTERSPEC[] extensions = null;

        if (!string.IsNullOrEmpty(filter))
        {
            var tokens = filter.Split('|');
            if (tokens.Length % 2 == 0)
            {
                extensions = new COMDLG_FILTERSPEC[tokens.Length / 2];
                for (var i = 0; i < extensions.Length; i++)
                    extensions[i] = new COMDLG_FILTERSPEC(tokens[i * 2], tokens[i * 2 + 1]);
            }
        }

        return extensions ?? [];
    }


    private ReadOnlySpan<string> GetFilterExtensions()
    {
        var filter = _filter;
        List<string> extensions = new();

        // Always make the default extension the first in the list,
        // because other functions process files in order accepting the first
        // valid extension they find.  It's a little strange if DefaultExt
        // is not in the filters list, but I guess it's legal.
        if (_defaultExtension != null) extensions.Add(_defaultExtension);

        // If we have filters, extract the extensions from the currently selected
        // filter and add them to the extensions list.
        if (filter != null)
        {
            // Filter strings are '|' delimited, so we split on them
            var tokens = filter.Split('|', StringSplitOptions.RemoveEmptyEntries);

            // Calculate the index of the token containing extension(s) selected
            // by the FilterIndex property.  Remember FilterIndex is one based.
            // Multiply by 2 because each filter consists of 2 strings.
            // Now subtract one to get to the filter component.
            //
            // example:  Text|*.txt|Pictures|*.jpg|Web Pages|*.htm
            // tokens[]:   0    1       2      3      4        5
            // FilterIndex = 2 selects Pictures;  (2*2)-1 = 3 points to *.jpg in tokens
            //
            var indexOfExtension = FilterIndex * 2 - 1;

            // Check to be sure our filter index is not out of bounds (that is,
            // greater than the number of filters we actually have).
            // We multiply by 2 here because each filter consists of two strings,
            // description and extensions, both separated by | characters.. so
            // tokens.length is actually twice the number of filters we have.
            if (indexOfExtension >= tokens.Length) throw new InvalidOperationException(SR.FileDialogInvalidFilterIndex);

            // If our filter index is valid (0 is reserved by Windows for custom
            // filter functionality we don't expose, so filters must be 1 or greater)
            if (FilterIndex > 0)
            {
                // Find our filter in the tokens list, then split it on the
                // ';' character (which is the filter extension delimiter)
                var exts = tokens[indexOfExtension].AsSpan();

                foreach (var ext in exts.Split(';'))
                {
                    // Filter extensions should be in the form *.txt or .txt,
                    // so we strip out everything before and including the '.'
                    // before adding the extension to our list.
                    // If the extension has no '.', we just ignore it as invalid.
                    var i = exts[ext].LastIndexOf('.');

                    if (i >= 0)
                        // start the slice one beyond the location of the '.'
                        // (i) and continue to the end of the string
                        extensions.Add(exts[ext][(i + 1)..].ToString());
                }
            }
        }

        return CollectionsMarshal.AsSpan(extensions);
    }
    // filter (a default filter index before
    // the dialog is called, and the filter
    // the user selected afterwards.)  This
    // index is 1-based, not 0-based.
}