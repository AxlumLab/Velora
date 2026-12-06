// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.IO;
using MS.Internal;

namespace System.Windows.Media;

public sealed partial class SolidColorBrush : Brush
{
    public SolidColorBrush()
    {
    }

    public SolidColorBrush(Color color)
    {
        Color = color;
    }

    internal static bool SerializeOn(BinaryWriter writer, string stringValue)
    {
        // ********* VERY IMPORTANT NOTE *****************
        // If this method is changed, then XamlBrushSerilaizer.SerializeOn() needs
        // to be correspondingly changed as well. That code is linked into PBT.dll
        // and duplicates the code below to avoid pulling in SCB & base classes as well.
        // ********* VERY IMPORTANT NOTE *****************

        ArgumentNullException.ThrowIfNull(writer);

        var knownColor = KnownColors.ColorStringToKnownColor(stringValue);
#if !PBTCOMPILER
        // ***************** NOTE *****************
        // This section under #if !PBTCOMPILER is not needed in XamlBrushSerializer.cs
        // because XamlBrushSerializer.SerializeOn() is only compiled when PBTCOMPILER is set. 
        // If this code were tried to be compiled in XamlBrushSerializer.cs, it wouldn't compile
        // becuase of missing definition of s_knownSolidColorBrushStringCache. 
        // This code is added in XamlBrushSerializer.cs nevertheless for maintaining consistency in the codebase
        // between XamlBrushSerializer.SerializeOn() and SolidColorBrush.SerializeOn().
        // ***************** NOTE *****************
        lock (s_knownSolidColorBrushStringCache)
        {
            if (s_knownSolidColorBrushStringCache.ContainsValue(stringValue))
                knownColor = KnownColors.ArgbStringToKnownColor(stringValue);
        }
#endif
        if (knownColor != KnownColor.UnknownColor)
        {
            // Serialize values of the type "Red", "Blue" and other names
            writer.Write((byte)SerializationBrushType.KnownSolidColor);
            writer.Write((uint)knownColor);
            return true;
        }

        // Serialize values of the type "#F00", "#0000FF" and other hex color values.
        // We don't have a good way to check if this is valid without running the 
        // converter at this point, so just store the string if it has at least a
        // minimum length of 4.
        stringValue = stringValue.Trim();
        if (stringValue.Length > 3)
        {
            writer.Write((byte)SerializationBrushType.OtherColor);
            writer.Write(stringValue);
            return true;
        }

        return false;
    }

    public static object DeserializeFrom(BinaryReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        return DeserializeFrom(reader, null);
    }

    internal static object DeserializeFrom(BinaryReader reader, ITypeDescriptorContext context)
    {
        var brushType = (SerializationBrushType)reader.ReadByte();

        if (brushType == SerializationBrushType.KnownSolidColor)
        {
            var knownColorUint = reader.ReadUInt32();
            var scp = KnownColors.SolidColorBrushFromUint(knownColorUint);
#if !PBTCOMPILER
            lock (s_knownSolidColorBrushStringCache)
            {
                if (!s_knownSolidColorBrushStringCache.ContainsKey(scp))
                {
                    var strColor = scp.Color.ConvertToString(null, Markup.TypeConverterHelper.InvariantEnglishUS);
                    s_knownSolidColorBrushStringCache[scp] = strColor;
                }
            }
#endif
            return scp;
        }

        if (brushType == SerializationBrushType.OtherColor)
        {
            var colorValue = reader.ReadString();
            BrushConverter converter = new();
            return converter.ConvertFromInvariantString(context, colorValue);
        }

        throw new Exception(SR.BrushUnknownBamlType);
    }


    internal override bool CanSerializeToString()
    {
        if (HasAnimatedProperties
            || HasAnyExpression()
            || !Transform.IsIdentity
            || !DoubleUtil.AreClose(Opacity, c_Opacity))
            return false;

        return true;
    }

    internal override string ConvertToString(string format, IFormatProvider provider)
    {
        var strBrush = Color.ConvertToString(format, provider);

#if !PBTCOMPILER
        // We maintain a cache of strings representing well-known SolidColorBrush objects corresponding to 
        // each of the KnownColors. This cache is primarily intended to be passed to the localizer which 
        // maintains SolidColorBrush values as a string. When the localizer passes
        // this string back to SolidColorBrush.SerializeOn(), we'd know which ones to 
        // serialize as SerializationBrushType.KnownSolidColor vs. which ones to write as 
        // SerializationBrushType.OtherColor. 
        // 
        // The BamlReader.GetPropertyCustomRecordId() calls ConvertToString() with format=null && 
        // provider = System.Windows.Markup.TypeConverterHelper.InvariantEnglishUS, so we use that
        // to decide which string objects to cache.  
        if (format == null && provider == Markup.TypeConverterHelper.InvariantEnglishUS &&
            KnownColors.IsKnownSolidColorBrush(this))
            lock (s_knownSolidColorBrushStringCache)
            {
                if (s_knownSolidColorBrushStringCache.TryGetValue(this, out var strCachedBrush))
                    strBrush = strCachedBrush;
                else
                    s_knownSolidColorBrushStringCache[this] = strBrush;
            }
#endif
        return strBrush;
    }


    // This enum is used to identify brush types for deserialization in the 
    // ConvertCustomBinaryToObject method.  If we support more types of brushes,
    // then we may have to expose this publically and add more enum values.
    internal enum SerializationBrushType : byte
    {
        Unknown = 0,
        KnownSolidColor = 1,
        OtherColor = 2
    }


#if !PBTCOMPILER
    // A simple Two-way Dictionary implementation - only a few useful methods are
    // defined. This class is used to maintain a cache of well-known SolidColorBrush 
    // string values, and allow for fast lookup of those string values by reference. 
    internal class TwoWayDictionary<TKey, TValue>
    {
        // We define the reverse dictionary this way using a List because
        // the forward dictionary would have unique keys but potentially
        // repeating values for different keys. 
        private readonly Dictionary<TKey, TValue> fwdDictionary;
        private readonly Dictionary<TValue, List<TKey>> revDictionary;

        public TwoWayDictionary() : this(null, null)
        {
            // Forward to TwoWayDictionary(IEqualityComparer<TKey>, IEqualityComparer<TValue>)
        }

        public TwoWayDictionary(IEqualityComparer<TKey> keyComparer) : this(keyComparer, null)
        {
            // Forward to TwoWayDictionary(IEqualityComparer<TKey>, IEqualityComparer<TValue>)
        }

        public TwoWayDictionary(IEqualityComparer<TValue> valueComparer) : this(null, valueComparer)
        {
            // Forward to TwoWayDictionary(IEqualityComparer<TKey>, IEqualityComparer<TValue>)
        }

        public TwoWayDictionary(IEqualityComparer<TKey> keyComparer, IEqualityComparer<TValue> valueComparer)
        {
            fwdDictionary = new Dictionary<TKey, TValue>(keyComparer);
            revDictionary = new Dictionary<TValue, List<TKey>>(valueComparer);
        }

        public TValue this[TKey key]
        {
            get => fwdDictionary[key];

            set
            {
                fwdDictionary[key] = value;

                if (!revDictionary.TryGetValue(value, out var keys))
                {
                    keys = new List<TKey>();
                    revDictionary[value] = keys;
                }

                keys.Add(key);
            }
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            return fwdDictionary.TryGetValue(key, out value);
        }

        public bool TryGetKeys(TValue value, out List<TKey> keys)
        {
            return revDictionary.TryGetValue(value, out keys);
        }

        public bool ContainsValue(TValue value)
        {
            return revDictionary.ContainsKey(value);
        }

        public bool ContainsKey(TKey key)
        {
            return fwdDictionary.ContainsKey(key);
        }

        public Dictionary<TKey, TValue>.Enumerator GetEnumerator()
        {
            return fwdDictionary.GetEnumerator();
        }
    }

    private static readonly TwoWayDictionary<SolidColorBrush, string> s_knownSolidColorBrushStringCache =
        new(keyComparer: ReferenceEqualityComparer.Instance);
#endif
}