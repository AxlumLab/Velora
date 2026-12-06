// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//#define OLD_ISF

using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Ink;
using System.Windows.Media;

namespace MS.Internal.Ink.InkSerializedFormat;

internal static class ExtendedPropertySerializer
{
    // If the ExtendedProperty identifier matches one of the original ISF/Tablet-internal
    //      Guids that did not include embedded type information (e.g. used the OS-internal
    //      property storage API), then it is always stored as byte array and does not
    //      include type information
    private static bool UsesEmbeddedTypeInformation(Guid propGuid)
    {
        for (var i = 0; i < KnownIdCache.OriginalISFIdTable.Length; i++)
            if (propGuid.Equals(KnownIdCache.OriginalISFIdTable[i]))
                return false;

        for (var i = 0; i < KnownIdCache.TabletInternalIdTable.Length; i++)
            if (propGuid.Equals(KnownIdCache.TabletInternalIdTable[i]))
                return false;

        return true;
    }

    internal static void EncodeToStream(ExtendedProperty attribute, Stream stream)
    {
        VarEnum interopTypeInfo;
        var data = attribute.Value;
        // we need to find better way to discover which properties should be persistable
        if (attribute.Id == KnownIds.DrawingFlags)
        {
            interopTypeInfo = VarEnum.VT_I4;
        }
        else if (attribute.Id == KnownIds.StylusTip)
        {
            interopTypeInfo = VarEnum.VT_I4;
        }
        else
        {
            // Find the type of the object if it's embedded in the stream
            if (UsesEmbeddedTypeInformation(attribute.Id))
                interopTypeInfo = SerializationHelper.ConvertToVarEnum(attribute.Value.GetType(), true);
            else // Otherwise treat this as byte array
                interopTypeInfo = VarEnum.VT_ARRAY | VarEnum.VT_UI1;
        }

        EncodeAttribute(attribute.Id, data, interopTypeInfo, stream);
    }

    internal static void EncodeAttribute(Guid guid, object value, VarEnum type, Stream stream)
    {
        // Presharp gives a warning when local IDisposable variables are not closed
        // in this case, we can't call Dispose since it will also close the underlying stream
        // which still needs to be written to
        BinaryWriter bw = new(stream);

        // if this guid used the legacy internal attribute persistence APIs,
        //      then it doesn't include embedded type information (it's always a byte array)
        if (UsesEmbeddedTypeInformation(guid))
        {
            // StylusTip is being serialized as a ushort, is this ok? 
            var datatype = (ushort)type;
            bw.Write(datatype);
        }

        // We know the type of the object. We must serialize it accordingly.
        switch (type)
        {
            case VarEnum.VT_ARRAY | VarEnum.VT_I1: //8208
            {
                var data = (char[])value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_UI1: //8209
            {
                var data = (byte[])value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_I2: //8194
            {
                var data = (short[])value;
                for (var i = 0; i < data.Length; i++)
                    bw.Write(data[i]);
                break;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_UI2: //8210
            {
                var data = (ushort[])value;
                for (var i = 0; i < data.Length; i++)
                    bw.Write(data[i]);
                break;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_I4: //8195
            {
                var data = (int[])value;
                for (var i = 0; i < data.Length; i++)
                    bw.Write(data[i]);
                break;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_UI4: //8211
            {
                var data = (uint[])value;
                for (var i = 0; i < data.Length; i++)
                    bw.Write(data[i]);
                break;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_I8: //8212
            {
                var data = (long[])value;
                for (var i = 0; i < data.Length; i++)
                    bw.Write(data[i]);
                break;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_UI8: //8213
            {
                var data = (ulong[])value;
                for (var i = 0; i < data.Length; i++)
                    bw.Write(data[i]);
                break;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_R4: //8196
            {
                var data = (float[])value;
                for (var i = 0; i < data.Length; i++)
                    bw.Write(data[i]);
                break;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_R8: //8197
            {
                var data = (double[])value;
                for (var i = 0; i < data.Length; i++)
                    bw.Write(data[i]);
                break;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_DATE: //8199
            {
                var data = (DateTime[])value;
                for (var i = 0; i < data.Length; i++)
                    bw.Write(data[i].ToOADate());
                break;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_BOOL: //8203
            {
                var data = (bool[])value;
                for (var i = 0; i < data.Length; i++)
                    if (data[i])
                    {
                        //true is two consecutive all bits on bytes
                        bw.Write((byte)0xFF);
                        bw.Write((byte)0xFF);
                    }
                    else
                    {
                        //false is two consecutive all bits off
                        bw.Write((byte)0);
                        bw.Write((byte)0);
                    }

                break;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_DECIMAL: //8206
            {
                var data = (decimal[])value;
                for (var i = 0; i < data.Length; i++)
                    bw.Write(data[i]);
                break;
            }
            case VarEnum.VT_I1: //16
            {
                var data = (char)value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_UI1: //17
            {
                var data = (byte)value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_I2: //2
            {
                var data = (short)value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_UI2: //18
            {
                var data = (ushort)value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_I4: //3
            {
                var data = (int)value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_UI4: //19
            {
                var data = (uint)value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_I8: //20
            {
                var data = (long)value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_UI8: //21
            {
                var data = (ulong)value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_R4: //4
            {
                var data = (float)value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_R8: //5
            {
                var data = (double)value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_DATE: //7
            {
                var data = (DateTime)value;
                bw.Write(data.ToOADate());
                break;
            }
            case VarEnum.VT_BOOL: //11
            {
                var data = (bool)value;
                if (data)
                {
                    //true is two consecutive all bits on bytes
                    bw.Write((byte)0xFF);
                    bw.Write((byte)0xFF);
                }
                else
                {
                    //false is two consecutive all bits off bytes
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                }

                break;
            }
            case VarEnum.VT_DECIMAL: //14
            {
                var data = (decimal)value;
                bw.Write(data);
                break;
            }
            case VarEnum.VT_BSTR: //8
            {
                var data = (string)value;
                bw.Write(Encoding.Unicode.GetBytes(data));
                break;
            }
            default:
            {
                throw new InvalidOperationException(SR.InvalidEpInIsf);
            }
        }
    }
#if OLD_ISF
#else
#endif
    internal static uint EncodeAsISF(Guid id, byte[] data, Stream strm, GuidList guidList, byte compressionAlgorithm,
        bool fTag)
    {
        uint cbWrite = 0;
        var cbSize = GuidList.GetDataSizeIfKnownGuid(id);
        Debug.Assert(strm != null);

        if (fTag)
        {
            var uTag = (uint)guidList.FindTag(id, true);

            cbWrite += SerializationHelper.Encode(strm, uTag);
        }

        // If cbSize is 0, it is either a custom property or a known property with 0
        // size. In either case, we need to write the size of the individual object
        if (0 == cbSize)
        {
            // Now we need to write the actual data for the property
            cbSize = (uint)data.Length;

            var compresseddata = Compressor.CompressPropertyData(data, compressionAlgorithm);

#if OLD_ISF
            byte nAlgo = compressionAlgorithm;
            uint cbOut = 0;

            Compressor.CompressPropertyData(data, ref nAlgo, ref cbOut, null);

            // Allocate a buffer big enough to hold the compressed data
            byte[] compresseddata2 = new byte[cbOut];

            // NativeCompressor the data
            Compressor.CompressPropertyData(data, ref nAlgo, ref cbOut, compresseddata2);

            if (compresseddata.Length != compresseddata2.Length)
            {
                throw new InvalidOperationException("MAGIC EXCEPTION: Property bytes length when compressed didn't match with new compression");
            }
            for (int i = 0; i < compresseddata.Length; i++)
            {
                if (compresseddata[i] != compresseddata2[i])
                {
                    throw new InvalidOperationException("MAGIC EXCEPTION: Property data didn't match with new property compression at index " + i.ToString());
                }
            }
#endif

            // write the encoded compressed size minus the algo byte
            cbWrite += SerializationHelper.Encode(strm, (uint)(compresseddata.Length - 1));

            // Write the raw data
            strm.Write(compresseddata, 0, compresseddata.Length);
            cbWrite += (uint)compresseddata.Length;
        }
        else
        {
            //
            // note that we used to write the nocompression byte, but that
            // was incorrect.  We must not write it because loaders do not 
            // expect it for known guids
            //
            // write the algo byte
            //strm.WriteByte(Compressor.NoCompression);
            //cbWrite++;

            // write the raw data without compression
            strm.Write(data, 0, data.Length);
            cbWrite += (uint)data.Length;
        }

        return cbWrite;
    }
#if OLD_ISF
#else
#endif
    internal static uint DecodeAsISF(Stream stream, uint cbSize, GuidList guidList, KnownTagCache.KnownTagIndex tag,
        ref Guid guid, out object data)
    {
        uint cb, cbRead = 0;
        var cbTotal = cbSize;

        if (0 == cbSize) throw new InvalidOperationException(SR.EmptyDataToLoad);

        if (0 == tag) // no tag is passed, it must be embedded in the data
        {
            cb = SerializationHelper.Decode(stream, out var uiTag);
            tag = (KnownTagCache.KnownTagIndex)uiTag;
            if (cb > cbTotal)
                throw new ArgumentException(SR.InvalidSizeSpecified, nameof(cbSize));

            cbTotal -= cb;
            cbRead += cb;
            Debug.Assert(guid == Guid.Empty);
            guid = guidList.FindGuid(tag);
        }

        if (guid == Guid.Empty)
            throw new ArgumentException(
                StrokeCollectionSerializer.ISFDebugMessage(
                    "Custom Attribute tag embedded in ISF stream does not match guid table"), nameof(tag));

        // Try and find the size
        var size = GuidList.GetDataSizeIfKnownGuid(guid);

        if (size > cbTotal)
            throw new ArgumentException(SR.InvalidSizeSpecified, nameof(cbSize));

        // if the size is 0
        if (0 == size)
        {
            // Size must be embedded in the stream. Find out the compressed data size
            cb = SerializationHelper.Decode(stream, out size);

            var cbInsize = size + 1;

            cbRead += cb;
            cbTotal -= cb;
            if (cbInsize > cbTotal)
                throw new ArgumentException();

            var bytes = new byte[cbInsize];

            var bytesRead = (uint)stream.Read(bytes, 0, (int)cbInsize);
            if (cbInsize != bytesRead)
                throw new ArgumentException(
                    StrokeCollectionSerializer.ISFDebugMessage("Read different size from stream then expected"),
                    nameof(cbSize));

            cbRead += cbInsize;
            cbTotal -= cbInsize;

            //Find out the Decompressed buffer size
            using MemoryStream decompressedStream = new(Compressor.DecompressPropertyData(bytes));
            // Add the property
            data = DecodeAttribute(guid, decompressedStream);
        }
        else
        {
            // For known size data, we just read the data directly from the stream
            var bytes = new byte[size];

            var bytesRead = (uint)stream.Read(bytes, 0, (int)size);
            if (size != bytesRead)
                throw new ArgumentException(
                    StrokeCollectionSerializer.ISFDebugMessage("Read different size from stream then expected"),
                    nameof(cbSize));

            using (MemoryStream subStream = new(bytes))
            {
                data = DecodeAttribute(guid, subStream);
            }

            cbTotal -= size;
            cbRead += size;
        }

        return cbRead;
    }

    internal static object DecodeAttribute(Guid guid, Stream stream)
    {
        return DecodeAttribute(guid, stream, out var type);
    }

    internal static object DecodeAttribute(Guid guid, Stream memStream, out VarEnum type)
    {
        // First determine the object type
        using BinaryReader br = new(memStream);
        //
        // if usesEmbeddedTypeInfo is true, we do not 
        // read the variant type from the ISF stream.  Instead, 
        // we assume it to be a byte[]
        //
        var usesEmbeddedTypeInfo = UsesEmbeddedTypeInformation(guid);

        // if the Id has embedded type information then retrieve it from the stream
        if (usesEmbeddedTypeInfo)
            // We must read the data type from the stream
            type = (VarEnum)br.ReadUInt16();
        else
            // The data is stored as byte array
            type = VarEnum.VT_ARRAY | VarEnum.VT_UI1;
        switch (type)
        {
            case VarEnum.VT_ARRAY | VarEnum.VT_I1:
                return br.ReadChars((int)(memStream.Length - 2));
            case VarEnum.VT_ARRAY | VarEnum.VT_UI1:
            {
                //
                // note: for (VarEnum.VT_ARRAY | VarEnum.VT_UI1),
                // we might be reading data that didn't have the 
                // type embedded in the ISF stream, in which case
                // we must not assume we've already read two bytes
                //
                var previouslyReadBytes = 2;
                if (!usesEmbeddedTypeInfo) previouslyReadBytes = 0;
                return br.ReadBytes((int)(memStream.Length - previouslyReadBytes));
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_I2:
            {
                var count = (int)(memStream.Length - 2) / 2; // 2 is the size of one element
                var val = new short[count];
                for (var i = 0; i < count; i++)
                    val[i] = br.ReadInt16();
                return val;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_UI2:
            {
                var count = (int)(memStream.Length - 2) / 2; // 2 is the size of one element
                var val = new ushort[count];
                for (var i = 0; i < count; i++)
                    val[i] = br.ReadUInt16();
                return val;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_I4:
            {
                var count = (int)(memStream.Length - 2) / 4; // 2 is the size of one element
                var val = new int[count];
                for (var i = 0; i < count; i++)
                    val[i] = br.ReadInt32();
                return val;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_UI4:
            {
                var count = (int)(memStream.Length - 2) / 4; // size of one element
                var val = new uint[count];
                for (var i = 0; i < count; i++)
                    val[i] = br.ReadUInt32();
                return val;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_I8:
            {
                var count = (int)(memStream.Length - 2) / Native.BitsPerByte; // size of one element
                var val = new long[count];
                for (var i = 0; i < count; i++)
                    val[i] = br.ReadInt64();
                return val;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_UI8:
            {
                var count = (int)(memStream.Length - 2) / Native.BitsPerByte; // size of one element
                var val = new ulong[count];
                for (var i = 0; i < count; i++)
                    val[i] = br.ReadUInt64();
                return val;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_R4:
            {
                var count = (int)(memStream.Length - 2) / 4; // size of one element
                var val = new float[count];
                for (var i = 0; i < count; i++)
                    val[i] = br.ReadSingle();
                return val;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_R8:
            {
                var count = (int)(memStream.Length - 2) / Native.BitsPerByte; // size of one element
                var val = new double[count];
                for (var i = 0; i < count; i++)
                    val[i] = br.ReadDouble();
                return val;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_DATE:
            {
                var count = (int)(memStream.Length - 2) / Native.BitsPerByte; // size of one element
                var val = new DateTime[count];
                for (var i = 0; i < count; i++) val[i] = DateTime.FromOADate(br.ReadDouble());
                return val;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_BOOL:
            {
                var count = (int)(memStream.Length - 2); // size of one element
                var val = new bool[count];
                for (var i = 0; i < count; i++)
                    val[i] = br.ReadBoolean();
                return val;
            }
            case VarEnum.VT_ARRAY | VarEnum.VT_DECIMAL:
            {
                var count = (int)((memStream.Length - 2) / Native.SizeOfDecimal); // size of one element
                var val = new decimal[count];
                for (var i = 0; i < count; i++)
                    val[i] = br.ReadDecimal();
                return val;
            }
            case VarEnum.VT_I1:
                return br.ReadChar();
            case VarEnum.VT_UI1:
                return br.ReadByte();
            case VarEnum.VT_I2:
                return br.ReadInt16();
            case VarEnum.VT_UI2:
                return br.ReadUInt16();
            case VarEnum.VT_I4:
                return br.ReadInt32();
            case VarEnum.VT_UI4:
                return br.ReadUInt32();
            case VarEnum.VT_I8:
                return br.ReadInt64();
            case VarEnum.VT_UI8:
                return br.ReadUInt64();
            case VarEnum.VT_R4:
                return br.ReadSingle();
            case VarEnum.VT_R8:
                return br.ReadDouble();
            case VarEnum.VT_DATE:
                return DateTime.FromOADate(br.ReadDouble());
            case VarEnum.VT_BOOL:
                return br.ReadBoolean();
            case VarEnum.VT_DECIMAL:
                return br.ReadDecimal();
            case VarEnum.VT_BSTR:
            {
                var bytestring = br.ReadBytes((int)memStream.Length);
                return Encoding.Unicode.GetString(bytestring);
            }
            default:
            {
                throw new InvalidOperationException(SR.InvalidEpInIsf);
            }
        }
    }
#if OLD_ISF
#else
#endif
    internal static uint EncodeAsISF(ExtendedPropertyCollection attributes, Stream stream, GuidList guidList,
        byte compressionAlgorithm, bool fTag)
    {
        uint cbWrite = 0;

        for (var i = 0; i < attributes.Count; i++)
        {
            var prop = attributes[i];

            using MemoryStream localStream = new(10); //reasonable default
            EncodeToStream(prop, localStream);

            var data = localStream.ToArray();

            cbWrite += EncodeAsISF(prop.Id, data, stream, guidList, compressionAlgorithm, fTag);
        }

        return cbWrite;
    }

    internal static Guid[] GetUnknownGuids(ExtendedPropertyCollection attributes, out int count)
    {
        var guids = new Guid[attributes.Count];
        count = 0;
        for (var x = 0; x < attributes.Count; x++)
        {
            var attribute = attributes[x];
            if (0 == GuidList.FindKnownTag(attribute.Id)) guids[count++] = attribute.Id;
        }

        return guids;
    }

    internal static void Validate(Guid id, object value)
    {
        if (id == Guid.Empty) throw new ArgumentException(SR.InvalidGuid);

        if (id == KnownIds.Color)
        {
            if (value is not Color)
                throw new ArgumentException(SR.Format(SR.InvalidValueType, typeof(Color)), nameof(value));
        }
        // int attributes
        else if (id == KnownIds.CurveFittingError)
        {
            if (!(value.GetType() == typeof(int)))
                throw new ArgumentException(SR.Format(SR.InvalidValueType, typeof(int)), nameof(value));
        }
        else if (id == KnownIds.DrawingFlags)
        {
            // ignore validation of flags
            if (value.GetType() != typeof(DrawingFlags))
                throw new ArgumentException(SR.Format(SR.InvalidValueType, typeof(DrawingFlags)), nameof(value));
        }
        else if (id == KnownIds.StylusTip)
        {
            var valueType = value.GetType();
            var fStylusTipType = valueType == typeof(StylusTip);
            var fIntType = valueType == typeof(int);

            if (!fStylusTipType && !fIntType)
                throw new ArgumentException(SR.Format(SR.InvalidValueType1, typeof(StylusTip), typeof(int)),
                    nameof(value));

            if (!StylusTipHelper.IsDefined((StylusTip)value))
                throw new ArgumentException(SR.Format(SR.InvalidValueOfType, value, typeof(StylusTip)), nameof(value));
        }
        else if (id == KnownIds.StylusTipTransform)
        {
            //
            // StylusTipTransform gets serialized as a String, but at runtime is a Matrix
            //
            var t = value.GetType();
            if (t != typeof(string) && t != typeof(Matrix))
                throw new ArgumentException(SR.Format(SR.InvalidValueType1, typeof(string), typeof(Matrix)),
                    nameof(value));

            if (t == typeof(Matrix))
            {
                var matrix = (Matrix)value;
                if (!matrix.HasInverse) throw new ArgumentException(SR.MatrixNotInvertible, nameof(value));
                if (MatrixHelper.ContainsNaN(matrix))
                    throw new ArgumentException(SR.InvalidMatrixContainsNaN, nameof(value));
                if (MatrixHelper.ContainsInfinity(matrix))
                    throw new ArgumentException(SR.InvalidMatrixContainsInfinity, nameof(value));
            }
        }
        else if (id == KnownIds.IsHighlighter)
        {
            if (value.GetType() != typeof(bool))
                throw new ArgumentException(SR.Format(SR.InvalidValueType, typeof(bool)), nameof(value));
        }
        else if (id == KnownIds.StylusHeight || id == KnownIds.StylusWidth)
        {
            if (value.GetType() != typeof(double))
                throw new ArgumentException(SR.Format(SR.InvalidValueType, typeof(double)), nameof(value));

            var dVal = (double)value;

            if (id == KnownIds.StylusHeight)
            {
                if (double.IsNaN(dVal) || dVal < DrawingAttributes.MinHeight || dVal > DrawingAttributes.MaxHeight)
                    throw new ArgumentOutOfRangeException(nameof(value), SR.InvalidDrawingAttributesHeight);
            }
            else
            {
                if (double.IsNaN(dVal) || dVal < DrawingAttributes.MinWidth || dVal > DrawingAttributes.MaxWidth)
                    throw new ArgumentOutOfRangeException(nameof(value), SR.InvalidDrawingAttributesWidth);
            }
        }
        else if (id == KnownIds.Transparency)
        {
            if (value.GetType() != typeof(byte))
                throw new ArgumentException(SR.Format(SR.InvalidValueType, typeof(byte)), nameof(value));

            var dVal = (double)value;
        }
        else
        {
            if (!UsesEmbeddedTypeInformation(id))
            {
                // if this guid used the legacy internal attribute persistence APIs,
                //      then it doesn't include embedded type information (it's always a byte array)
                if (value.GetType() != typeof(byte[]))
                    throw new ArgumentException(SR.Format(SR.InvalidValueType, typeof(byte[])), nameof(value));
            }
            else
            {
                // if there is any unsupported type, this call will throw.
                var varEnum = SerializationHelper.ConvertToVarEnum(value.GetType(), true);

                switch (varEnum)
                {
                    case VarEnum.VT_ARRAY | VarEnum.VT_I1: //8208
                    case VarEnum.VT_I1: //16
                    case VarEnum.VT_ARRAY | VarEnum.VT_DATE: //8199
                    case VarEnum.VT_DATE: //7
                    {
                        //we have a char or char[], datetime or datetime[], 
                        //we need to write them to a Stream using a BinaryWriter
                        //to see if an exception is thrown so that the exception 
                        //happens now, and not at serialization time...
                        using MemoryStream stream = new(32); //reasonable default
                        using BinaryWriter writer = new(stream);
                        try
                        {
                            switch (varEnum)
                            {
                                case VarEnum.VT_ARRAY | VarEnum.VT_I1: //8208
                                {
                                    writer.Write((char[])value);
                                    break;
                                }
                                case VarEnum.VT_I1: //16
                                {
                                    writer.Write((char)value);
                                    break;
                                }
                                case VarEnum.VT_ARRAY | VarEnum.VT_DATE: //8199
                                {
                                    var data = (DateTime[])value;
                                    for (var i = 0; i < data.Length; i++)
                                        writer.Write(data[i].ToOADate());
                                    break;
                                }
                                case VarEnum.VT_DATE: //7
                                {
                                    var data = (DateTime)value;
                                    writer.Write(data.ToOADate());
                                    break;
                                }
                                default:
                                {
                                    Debug.Fail("Missing case statement!");
                                    break;
                                }
                            }
                        }
                        catch (ArgumentException ex)
                        {
                            //catches bad char & char[]
                            throw new ArgumentException(SR.InvalidDataInISF, ex);
                        }
                        catch (OverflowException ex)
                        {
                            //catches bad DateTime
                            throw new ArgumentException(SR.InvalidDataInISF, ex);
                        }

                        break;
                    }
                    //do nothing in the default case...
                }
            }
        }
    }
}