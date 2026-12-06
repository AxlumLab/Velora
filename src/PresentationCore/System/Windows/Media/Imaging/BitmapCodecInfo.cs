// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Text;
using MS.Internal;
using MS.Win32.PresentationCore;

namespace System.Windows.Media.Imaging;

public abstract class BitmapCodecInfo
{
    private readonly SafeMILHandle _codecInfoHandle;


    private readonly bool _isBuiltIn;

    protected BitmapCodecInfo()
    {
    }

    internal BitmapCodecInfo(SafeMILHandle codecInfoHandle)
    {
        Debug.Assert(codecInfoHandle != null);
        _isBuiltIn = true;
        _codecInfoHandle = codecInfoHandle;
    }


    public virtual Guid ContainerFormat
    {
        get
        {
            EnsureBuiltIn();


            HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.GetContainerFormat(
                _codecInfoHandle,
                out var containerFormat
            ));

            return containerFormat;
        }
    }

    public virtual string Author
    {
        get
        {
            EnsureBuiltIn();

            StringBuilder author = null;

            // Find the length of the string needed
            HRESULT.Check(UnsafeNativeMethods.WICComponentInfo.GetAuthor(
                _codecInfoHandle,
                0,
                author,
                out var length
            ));

            Debug.Assert(length >= 0);

            // get the string back
            if (length > 0)
            {
                author = new StringBuilder((int)length);

                HRESULT.Check(UnsafeNativeMethods.WICComponentInfo.GetAuthor(
                    _codecInfoHandle,
                    length,
                    author,
                    out length
                ));
            }

            if (author != null)
                return author.ToString();
            return string.Empty;
        }
    }

    public virtual Version Version
    {
        get
        {
            EnsureBuiltIn();

            StringBuilder version = null;

            // Find the length of the string needed
            HRESULT.Check(UnsafeNativeMethods.WICComponentInfo.GetVersion(
                _codecInfoHandle,
                0,
                version,
                out var length
            ));

            Debug.Assert(length >= 0);

            // get the string back
            if (length > 0)
            {
                version = new StringBuilder((int)length);

                HRESULT.Check(UnsafeNativeMethods.WICComponentInfo.GetVersion(
                    _codecInfoHandle,
                    length,
                    version,
                    out length
                ));
            }

            if (version != null)
                return new Version(version.ToString());
            return new Version();
        }
    }

    public virtual Version SpecificationVersion
    {
        get
        {
            EnsureBuiltIn();

            StringBuilder specVersion = null;

            // Find the length of the string needed
            HRESULT.Check(UnsafeNativeMethods.WICComponentInfo.GetSpecVersion(
                _codecInfoHandle,
                0,
                specVersion,
                out var length
            ));

            Debug.Assert(length >= 0);

            // get the string back
            if (length > 0)
            {
                specVersion = new StringBuilder((int)length);

                HRESULT.Check(UnsafeNativeMethods.WICComponentInfo.GetSpecVersion(
                    _codecInfoHandle,
                    length,
                    specVersion,
                    out length
                ));
            }

            if (specVersion != null)
                return new Version(specVersion.ToString());
            return new Version();
        }
    }

    public virtual string FriendlyName
    {
        get
        {
            EnsureBuiltIn();

            StringBuilder friendlyName = null;

            // Find the length of the string needed
            HRESULT.Check(UnsafeNativeMethods.WICComponentInfo.GetFriendlyName(
                _codecInfoHandle,
                0,
                friendlyName,
                out var length
            ));

            Debug.Assert(length >= 0);

            // get the string back
            if (length > 0)
            {
                friendlyName = new StringBuilder((int)length);

                HRESULT.Check(UnsafeNativeMethods.WICComponentInfo.GetFriendlyName(
                    _codecInfoHandle,
                    length,
                    friendlyName,
                    out length
                ));
            }

            if (friendlyName != null)
                return friendlyName.ToString();
            return string.Empty;
        }
    }

    public virtual string DeviceManufacturer
    {
        get
        {
            EnsureBuiltIn();

            StringBuilder deviceManufacturer = null;

            // Find the length of the string needed
            HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.GetDeviceManufacturer(
                _codecInfoHandle,
                0,
                deviceManufacturer,
                out var length
            ));

            Debug.Assert(length >= 0);

            // get the string back
            if (length > 0)
            {
                deviceManufacturer = new StringBuilder((int)length);

                HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.GetDeviceManufacturer(
                    _codecInfoHandle,
                    length,
                    deviceManufacturer,
                    out length
                ));
            }

            if (deviceManufacturer != null)
                return deviceManufacturer.ToString();
            return string.Empty;
        }
    }

    public virtual string DeviceModels
    {
        get
        {
            EnsureBuiltIn();

            StringBuilder deviceModels = null;

            // Find the length of the string needed
            HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.GetDeviceModels(
                _codecInfoHandle,
                0,
                deviceModels,
                out var length
            ));

            Debug.Assert(length >= 0);

            // get the string back
            if (length > 0)
            {
                deviceModels = new StringBuilder((int)length);

                HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.GetDeviceModels(
                    _codecInfoHandle,
                    length,
                    deviceModels,
                    out length
                ));
            }

            if (deviceModels != null)
                return deviceModels.ToString();
            return string.Empty;
        }
    }

    public virtual string MimeTypes
    {
        get
        {
            EnsureBuiltIn();

            StringBuilder mimeTypes = null;

            // Find the length of the string needed
            HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.GetMimeTypes(
                _codecInfoHandle,
                0,
                mimeTypes,
                out var length
            ));

            Debug.Assert(length >= 0);

            // get the string back
            if (length > 0)
            {
                mimeTypes = new StringBuilder((int)length);

                HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.GetMimeTypes(
                    _codecInfoHandle,
                    length,
                    mimeTypes,
                    out length
                ));
            }

            if (mimeTypes != null)
                return mimeTypes.ToString();
            return string.Empty;
        }
    }

    public virtual string FileExtensions
    {
        get
        {
            EnsureBuiltIn();

            StringBuilder fileExtensions = null;

            // Find the length of the string needed
            HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.GetFileExtensions(
                _codecInfoHandle,
                0,
                fileExtensions,
                out var length
            ));

            Debug.Assert(length >= 0);

            // get the string back
            if (length > 0)
            {
                fileExtensions = new StringBuilder((int)length);

                HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.GetFileExtensions(
                    _codecInfoHandle,
                    length,
                    fileExtensions,
                    out length
                ));
            }

            if (fileExtensions != null)
                return fileExtensions.ToString();
            return string.Empty;
        }
    }

    public virtual bool SupportsAnimation
    {
        get
        {
            EnsureBuiltIn();


            HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.DoesSupportAnimation(
                _codecInfoHandle,
                out var supportsAnimation
            ));

            return supportsAnimation;
        }
    }

    public virtual bool SupportsLossless
    {
        get
        {
            EnsureBuiltIn();


            HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.DoesSupportLossless(
                _codecInfoHandle,
                out var supportsLossless
            ));

            return supportsLossless;
        }
    }

    public virtual bool SupportsMultipleFrames
    {
        get
        {
            EnsureBuiltIn();


            HRESULT.Check(UnsafeNativeMethods.WICBitmapCodecInfo.DoesSupportMultiframe(
                _codecInfoHandle,
                out var supportsMultiFrame
            ));

            return supportsMultiFrame;
        }
    }


    private void EnsureBuiltIn()
    {
        if (!_isBuiltIn) throw new NotImplementedException();
    }
}