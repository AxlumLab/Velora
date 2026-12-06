// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using MS.Internal;

namespace System.Windows.Media;

public class ImageSourceConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        if (sourceType == typeof(string) || sourceType == typeof(Stream) || sourceType == typeof(Uri) ||
            sourceType == typeof(byte[])) return true;

        return base.CanConvertFrom(context, sourceType);
    }

    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType == typeof(string))
        {
            // When invoked by the serialization engine we can convert to string only for some instances
            if (context != null && context.Instance != null)
            {
                if (context.Instance is not ImageSource)
                    throw new ArgumentException(SR.Format(SR.General_Expected_Type, "ImageSource"), nameof(context));

                var value = (ImageSource)context.Instance;

                return value.CanSerializeToString();
            }

            return true;
        }

        return base.CanConvertTo(context, destinationType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        try
        {
            if (value == null) throw GetConvertFromException(value);

            if ((value is string && !string.IsNullOrEmpty((string)value)) || value is Uri)
            {
                var uriHolder = TypeConverterHelper.GetUriFromUriContext(context, value);
                return BitmapFrame.CreateFromUriOrStream(
                    uriHolder.BaseUri,
                    uriHolder.OriginalUri,
                    null,
                    BitmapCreateOptions.None,
                    BitmapCacheOption.Default,
                    null
                );
            }

            if (value is byte[] bytes)
            {
                if (bytes != null)
                {
                    Stream memStream = null;

                    //
                    // this might be a magical OLE thing, try that first.
                    //
                    memStream = GetBitmapStream(bytes);

                    //
                    // guess not.  Try plain memory.
                    //
                    memStream ??= new MemoryStream(bytes);

                    return BitmapFrame.Create(
                        memStream,
                        BitmapCreateOptions.None,
                        BitmapCacheOption.Default
                    );
                }
            }
            else if (value is Stream stream)
            {
                return BitmapFrame.Create(
                    stream,
                    BitmapCreateOptions.None,
                    BitmapCacheOption.Default
                );
            }

            return base.ConvertFrom(context, culture, value);
        }
        catch (Exception e)
        {
            if (!CriticalExceptions.IsCriticalException(e))
            {
                if (context == null && CoreAppContextSwitches.OverrideExceptionWithNullReferenceException)
                    throw new NullReferenceException();

                if (context?.GetService(typeof(IProvideValueTarget)) is IProvideValueTarget ipvt)
                    // We only want to call IPPF.SetValue if the target can handle it.
                    // We need to check for non DP scenarios (This is currently an internal interface used
                    //             only by Image so it's okay for now)
                    if (ipvt.TargetObject is IProvidePropertyFallback ippf &&
                        ipvt.TargetProperty is DependencyProperty dp && ippf.CanProvidePropertyFallback(dp.Name))
                        return ippf.ProvidePropertyFallback(dp.Name, e);
            }

            // We want to rethrow the exception in the case we can't handle it.
            throw;
        }
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value,
        Type destinationType)
    {
        if (destinationType != null && value is ImageSource)
        {
            var instance = (ImageSource)value;

            if (destinationType == typeof(string))
            {
                // When invoked by the serialization engine we can convert to string only for some instances
                if (context != null && context.Instance != null)
                    if (!instance.CanSerializeToString())
                        throw new NotSupportedException(SR.Converter_ConvertToNotSupported);

                // Delegate to the formatting/culture-aware ConvertToString method.
                return instance.ConvertToString(null, culture);
            }
        }

        // Pass unhandled cases to base class (which will throw exceptions for null value or destinationType.)
        return base.ConvertTo(context, culture, value, destinationType);
    }

    private unsafe Stream GetBitmapStream(byte[] rawData)
    {
        Debug.Assert(rawData != null, "rawData is null.");
        fixed (byte* pByte = rawData)
        {
            var addr = (IntPtr)pByte;

            if (addr == IntPtr.Zero) return null;

            //
            // This will be pHeader.signature, but we try to
            // do this first so we avoid building the structure when we shouldn't
            //
            if (Marshal.ReadInt16(addr) != 0x1c15) return null;

            //
            // The data is one of these OBJECTHEADER dudes.  It's an encoded format that Access uses to push images
            // into the DB.  It's not particularly documented, here is a KB:
            //
            // http://support.microsoft.com/default.aspx?scid=KB;EN-US;Q175261
            //
            var pHeader = Marshal.PtrToStructure<OBJECTHEADER>(addr);

            //
            // "PBrush" should be the 6 chars after position 12 as well.
            //
            var strPBrush = Encoding.ASCII.GetString(rawData, pHeader.headersize + 12, 6);

            if (strPBrush != "PBrush") return null;

            // OK, now we can safely trust that we've got a bitmap.
            var searchArray = Encoding.ASCII.GetBytes("BM");

            //
            // Search for "BMP" in the data which is the start of our bitmap data...
            //
            // 18 is from (12+6) above.
            //
            for (var i = pHeader.headersize + 18; i < pHeader.headersize + 510; i++)
                if (searchArray[0] == pByte[i] &&
                    searchArray[1] == pByte[i + 1])
                    //
                    // found the bitmap data.
                    //
                    return new MemoryStream(rawData, i, rawData.Length - i);
        }

        return null;
    }

    //
    // For pulling encoded IPictures out of Access Databases
    //
    [StructLayout(LayoutKind.Sequential)]
    private struct OBJECTHEADER
    {
        public short signature; // this looks like it's always 0x1c15
        public short headersize; // how big all this goo ends up being.  after this is the actual object data.
        public short objectType; // we don't care about anything else...they don't seem to be meaningful anyway.
        public short nameLen;
        public short classLen;
        public short nameOffset;
        public short classOffset;
        public short width;
        public short height;
        public IntPtr pInfo;
    }
}