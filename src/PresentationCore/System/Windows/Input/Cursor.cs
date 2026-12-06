// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using MS.Win32;

namespace System.Windows.Input;

[TypeConverter(typeof(CursorConverter))]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed class Cursor : IDisposable
{
    //**** DEAD CODE - retained only for compat, if user sets quirk flag  ****
    private const int BUFFERSIZE = 4096; // the maximum size of the buffer used for loading from stream

    private readonly bool _scaleWithDpi;

    private SafeHandle _cursorHandle;

    internal Cursor(CursorType cursorType)
    {
        if (IsValidCursorType(cursorType))
            LoadCursorHelper(cursorType);
        else
            throw new ArgumentException(SR.Format(SR.InvalidCursorType, cursorType));
    }

    public Cursor(string cursorFile) : this(cursorFile, false)
    {
    }

    public Cursor(string cursorFile, bool scaleWithDpi)
    {
        _scaleWithDpi = scaleWithDpi;
        ArgumentNullException.ThrowIfNull(cursorFile);

        if (cursorFile != string.Empty &&
            (cursorFile.EndsWith(".cur", StringComparison.OrdinalIgnoreCase) ||
             cursorFile.EndsWith(".ani", StringComparison.OrdinalIgnoreCase)))
        {
            LoadFromFile(cursorFile);
            FileName = cursorFile;
        }
        else
        {
            throw new ArgumentException(SR.Format(SR.Cursor_UnsupportedFormat, cursorFile));
        }
    }

    public Cursor(Stream cursorStream) : this(cursorStream, false)
    {
    }

    public Cursor(Stream cursorStream, bool scaleWithDpi)
    {
        _scaleWithDpi = scaleWithDpi;
        ArgumentNullException.ThrowIfNull(cursorStream);
        LoadFromStream(cursorStream);
    }

    internal Cursor(SafeHandle cursorHandle)
    {
        if (!cursorHandle.IsInvalid) _cursorHandle = cursorHandle;
    }

    internal CursorType CursorType { get; private set; } = CursorType.None;

    internal SafeHandle Handle => _cursorHandle ?? NativeMethods.CursorHandle.GetInvalidCursor();


    internal string FileName { get; } = string.Empty;

    private static ReadOnlySpan<int> CursorTypes =>
    [
        0, // None
        NativeMethods.IDC_NO,
        NativeMethods.IDC_ARROW,
        NativeMethods.IDC_APPSTARTING,
        NativeMethods.IDC_CROSS,
        NativeMethods.IDC_HELP,
        NativeMethods.IDC_IBEAM,
        NativeMethods.IDC_SIZEALL,
        NativeMethods.IDC_SIZENESW,
        NativeMethods.IDC_SIZENS,
        NativeMethods.IDC_SIZENWSE,
        NativeMethods.IDC_SIZEWE,
        NativeMethods.IDC_UPARROW,
        NativeMethods.IDC_WAIT,
        NativeMethods.IDC_HAND,
        NativeMethods.IDC_ARROW + 119, // PenCursor
        NativeMethods.IDC_ARROW + 140, // ScrollNSCursor
        NativeMethods.IDC_ARROW + 141, // ScrollWECursor
        NativeMethods.IDC_ARROW + 142, // ScrollAllCursor
        NativeMethods.IDC_ARROW + 143, // ScrollNCursor
        NativeMethods.IDC_ARROW + 144, // ScrollSCursor
        NativeMethods.IDC_ARROW + 145, // ScrollWCursor
        NativeMethods.IDC_ARROW + 146, // ScrollECursor
        NativeMethods.IDC_ARROW + 147, // ScrollNWCursor
        NativeMethods.IDC_ARROW + 148, // ScrollNECursor
        NativeMethods.IDC_ARROW + 149, // ScrollSWCursor
        NativeMethods.IDC_ARROW + 150, // ScrollSECursor
        NativeMethods.IDC_ARROW + 151 // ArrowCDCursor
    ];

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    ~Cursor()
    {
        Dispose(false);
    }

    private void Dispose(bool disposing)
    {
        _cursorHandle?.Dispose();
        _cursorHandle = null;
    }

    private void LoadFromFile(string fileName)
    {
#if WPF_XPLAT
        CursorType = CursorType.Arrow;
#else
        // Load a Custom Cursor
        _cursorHandle = UnsafeNativeMethods.LoadImageCursor(IntPtr.Zero,
                                                            fileName,
                                                            NativeMethods.IMAGE_CURSOR,
                                                            0, 0,
                                                            NativeMethods.LR_DEFAULTCOLOR |
                                                            NativeMethods.LR_LOADFROMFILE |
                                                            (_scaleWithDpi? NativeMethods.LR_DEFAULTSIZE : 0x0000));

        int errorCode = Marshal.GetLastWin32Error();
        if (_cursorHandle == null || _cursorHandle.IsInvalid)
        {
            // LoadImage returns a null handle but does not set
            // the error condition when icon file is of an incorrect type (e.g., .bmp)
            //
            // LoadImage has a bug where it doesn't set the correct error code
            // when a file is given that is not an ico file.  Icon load fails
            // but win32 error code is still zero (success).  Thus, we need to
            // special case this scenario.
            //
            if (errorCode != 0)
            {
                if ((errorCode == NativeMethods.ERROR_FILE_NOT_FOUND) || (errorCode == NativeMethods.ERROR_PATH_NOT_FOUND))
                {
                    throw new Win32Exception(errorCode, SR.Format(SR.Cursor_LoadImageFailure, fileName));
                }
                else
                {
                    throw new Win32Exception(errorCode);
                }
            }
            else
            {
                throw new ArgumentException(SR.Format(SR.Cursor_LoadImageFailure, fileName));
            }
        }
#endif
    }

    private void LegacyLoadFromStream(Stream cursorStream)
    {
        //Generate a temporal file based on the memory stream.

        // GetTempFileName requires unrestricted Environment permission
        // FileIOPermission.Write permission.  However, since we don't
        // know the path of the file to be created we have to give
        // unrestricted permission here.
        // GetTempFileName documentation does not mention that it throws
        // any exception. However, if it does, CLR reverts the assert.

        var filePath = Path.GetTempFileName();
        try
        {
            using (BinaryReader reader = new(cursorStream))
            {
                using FileStream fileStream = new(filePath, FileMode.Open, FileAccess.Write, FileShare.None);
                // Read the bytes from the stream, up to BUFFERSIZE
                var cursorData = reader.ReadBytes(BUFFERSIZE);
                int dataSize;

                // If the buffer is filled up, then write those bytes out and read more bytes up to BUFFERSIZE
                for (dataSize = cursorData.Length;
                     dataSize >= BUFFERSIZE;
                     dataSize = reader.Read(cursorData, 0, BUFFERSIZE))
                    fileStream.Write(cursorData, 0, BUFFERSIZE);

                // Write any remaining bytes
                fileStream.Write(cursorData, 0, dataSize);
            }

            // This method is called with File Write permission still asserted.
            // However, this method just reads this file into an icon.
            _cursorHandle = UnsafeNativeMethods.LoadImageCursor(IntPtr.Zero,
                filePath,
                NativeMethods.IMAGE_CURSOR,
                0, 0,
                NativeMethods.LR_DEFAULTCOLOR |
                NativeMethods.LR_LOADFROMFILE |
                (_scaleWithDpi ? NativeMethods.LR_DEFAULTSIZE : 0x0000));
            if (_cursorHandle == null || _cursorHandle.IsInvalid) throw new ArgumentException(SR.Cursor_InvalidStream);
        }
        finally
        {
            try
            {
                File.Delete(filePath);
            }
            catch (IOException)
            {
                //  We may not be able to delete the file if it's being used by some other process (e.g. Anti-virus check).
                // There's nothing we can do in that case, so just eat the exception and leave the file behind
            }
        }
    }
    //**** end of DEAD CODE ****//

    private void LoadFromStream(Stream cursorStream)
    {
#if WPF_XPLAT
        CursorType = CursorType.Arrow;
#else
        if (MS.Internal.CoreAppContextSwitches.AllowExternalProcessToBlockAccessToTemporaryFiles)
        {
            LegacyLoadFromStream(cursorStream);
            return;
        }

        string filePath = null;

        try
        {
            // Generate a temporary file based on the memory stream.
            using (FileStream fileStream = FileHelper.CreateAndOpenTemporaryFile(out filePath))
            {
                cursorStream.CopyTo(fileStream);
            }

            // create a cursor from the temp file
            _cursorHandle = UnsafeNativeMethods.LoadImageCursor(IntPtr.Zero,
                                                                filePath,
                                                                NativeMethods.IMAGE_CURSOR,
                                                                0, 0,
                                                                NativeMethods.LR_DEFAULTCOLOR |
                                                                NativeMethods.LR_LOADFROMFILE |
                                                                (_scaleWithDpi? NativeMethods.LR_DEFAULTSIZE : 0x0000));
            if (_cursorHandle == null || _cursorHandle.IsInvalid)
            {
                 throw new ArgumentException(SR.Cursor_InvalidStream);
            }
        }
        finally
        {
            FileHelper.DeleteTemporaryFile(filePath);
        }
#endif
    }

    private void LoadCursorHelper(CursorType cursorType)
    {
#if !WPF_XPLAT
        if (cursorType != CursorType.None)
        {
            // Load a Standard Cursor
            _cursorHandle =
 SafeNativeMethods.LoadCursor(new HandleRef(this,IntPtr.Zero), (IntPtr)(CursorTypes[(int)cursorType]));
        }
#endif
        CursorType = cursorType;
    }

    public override string ToString()
    {
        if (FileName != string.Empty)
            return FileName;
        // Get the string representation fo the cursor type enumeration.
        return Enum.GetName(CursorType);
    }

    private bool IsValidCursorType(CursorType cursorType)
    {
        return (int)cursorType is >= (int)CursorType.None and <= (int)CursorType.ArrowCD;
    }
}