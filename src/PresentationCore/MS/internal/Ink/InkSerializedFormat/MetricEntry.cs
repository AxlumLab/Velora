// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using System.Windows.Input;

namespace MS.Internal.Ink.InkSerializedFormat;

internal enum MetricEntryType
{
    Optional = 0,
    Must,
    Never,
    Custom
}

// This is used while comparing two Metric Collections. This defines the relationship between
// two collections when one is superset of the other and can replace the other in the global
// list of collections
internal enum SetType
{
    SubSet = 0,
    SuperSet
}

internal struct MetricEntryList
{
    public KnownTagCache.KnownTagIndex Tag;
    public StylusPointPropertyInfo PropertyMetrics;

    public MetricEntryList(KnownTagCache.KnownTagIndex tag, StylusPointPropertyInfo prop)
    {
        Tag = tag;
        PropertyMetrics = prop;
    }
}

internal class MetricEntry
{
    //Maximum buffer size required to store the largest MetricEntry
    private static readonly int MAX_METRIC_DATA_BUFF = 24;
    private static MetricEntryList[] _metricEntryOptional;

    // helpers for Ink-local property metrics for X/Y coordiantes
    public static StylusPointPropertyInfo DefaultXMetric = MetricEntry_Optional[0].PropertyMetrics;

    public static StylusPointPropertyInfo DefaultYMetric = MetricEntry_Optional[1].PropertyMetrics;

    private static readonly KnownTagCache.KnownTagIndex[] MetricEntry_Must =
    [
        (KnownTagCache.KnownTagIndex)((uint)KnownIdCache.KnownGuidBaseIndex +
                                      (uint)KnownIdCache.OriginalISFIdIndex.PitchRotation),
        (KnownTagCache.KnownTagIndex)((uint)KnownIdCache.KnownGuidBaseIndex +
                                      (uint)KnownIdCache.OriginalISFIdIndex.RollRotation),
        (KnownTagCache.KnownTagIndex)((uint)KnownIdCache.KnownGuidBaseIndex +
                                      (uint)KnownIdCache.OriginalISFIdIndex.YawRotation)
    ];

    private static readonly KnownTagCache.KnownTagIndex[] MetricEntry_Never =
    [
        (KnownTagCache.KnownTagIndex)((uint)KnownIdCache.KnownGuidBaseIndex +
                                      (uint)KnownIdCache.OriginalISFIdIndex.PacketStatus),
        (KnownTagCache.KnownTagIndex)((uint)KnownIdCache.KnownGuidBaseIndex +
                                      (uint)KnownIdCache.OriginalISFIdIndex.TimerTick),
        (KnownTagCache.KnownTagIndex)((uint)KnownIdCache.KnownGuidBaseIndex +
                                      (uint)KnownIdCache.OriginalISFIdIndex.SerialNumber)
    ];

    private static readonly StylusPointPropertyInfo DefaultPropertyMetrics =
        StylusPointPropertyInfoDefaults.DefaultValue;

    private readonly byte[]
        _data = new byte[MAX_METRIC_DATA_BUFF]; // We always allocate the max buffer needed to store the largest possible Metric Information blob


    public static MetricEntryList[] MetricEntry_Optional
    {
        get
        {
            _metricEntryOptional ??=
            [
                new MetricEntryList(KnownIdCache.KnownGuidBaseIndex + (uint)KnownIdCache.OriginalISFIdIndex.X,
                    StylusPointPropertyInfoDefaults.X),
                new MetricEntryList(KnownIdCache.KnownGuidBaseIndex + (uint)KnownIdCache.OriginalISFIdIndex.Y,
                    StylusPointPropertyInfoDefaults.Y),
                new MetricEntryList(KnownIdCache.KnownGuidBaseIndex + (uint)KnownIdCache.OriginalISFIdIndex.Z,
                    StylusPointPropertyInfoDefaults.Z),
                new MetricEntryList(
                    KnownIdCache.KnownGuidBaseIndex + (uint)KnownIdCache.OriginalISFIdIndex.NormalPressure,
                    StylusPointPropertyInfoDefaults.NormalPressure),
                new MetricEntryList(
                    KnownIdCache.KnownGuidBaseIndex + (uint)KnownIdCache.OriginalISFIdIndex.TangentPressure,
                    StylusPointPropertyInfoDefaults.TangentPressure),
                new MetricEntryList(
                    KnownIdCache.KnownGuidBaseIndex + (uint)KnownIdCache.OriginalISFIdIndex.ButtonPressure,
                    StylusPointPropertyInfoDefaults.ButtonPressure),
                new MetricEntryList(
                    KnownIdCache.KnownGuidBaseIndex + (uint)KnownIdCache.OriginalISFIdIndex.XTiltOrientation,
                    StylusPointPropertyInfoDefaults.XTiltOrientation),
                new MetricEntryList(
                    KnownIdCache.KnownGuidBaseIndex + (uint)KnownIdCache.OriginalISFIdIndex.YTiltOrientation,
                    StylusPointPropertyInfoDefaults.YTiltOrientation),
                new MetricEntryList(
                    KnownIdCache.KnownGuidBaseIndex + (uint)KnownIdCache.OriginalISFIdIndex.AzimuthOrientation,
                    StylusPointPropertyInfoDefaults.AzimuthOrientation),
                new MetricEntryList(
                    KnownIdCache.KnownGuidBaseIndex + (uint)KnownIdCache.OriginalISFIdIndex.AltitudeOrientation,
                    StylusPointPropertyInfoDefaults.AltitudeOrientation),
                new MetricEntryList(
                    KnownIdCache.KnownGuidBaseIndex + (uint)KnownIdCache.OriginalISFIdIndex.TwistOrientation,
                    StylusPointPropertyInfoDefaults.TwistOrientation)
            ];
            return _metricEntryOptional;
        }
    }

    public KnownTagCache.KnownTagIndex Tag { get; set; } = 0;

    public uint Size { get; private set; }

    public byte[] Data
    {
        get => _data;
        set
        {
            var data = value;
            if (data.Length > MAX_METRIC_DATA_BUFF)
                Size = (uint)MAX_METRIC_DATA_BUFF;
            else
                Size = (uint)data.Length;
            for (var i = 0; i < (int)Size; i++)
                _data[i] = data[i];
        }
    }

    public MetricEntry Next { get; set; }

    public bool Compare(MetricEntry metricEntry)
    {
        if (Tag != metricEntry.Tag)
            return false;
        if (Size != metricEntry.Size)
            return false;
        for (var i = 0; i < Size; i++)
            if (Data[i] != metricEntry.Data[i])
                return false;
        return true;
    }

    public void Add(MetricEntry next)
    {
        if (null == Next)
        {
            Next = next;
            return;
        }

        var prev = Next;
        while (null != prev.Next) prev = prev.Next;
        prev.Next = next;
    }

    public void Initialize(StylusPointPropertyInfo originalInfo, StylusPointPropertyInfo defaultInfo)
    {
        Size = 0;
        using MemoryStream strm = new(_data);
        if (!DoubleUtil.AreClose(originalInfo.Resolution, defaultInfo.Resolution))
        {
            // First min value
            Size += SerializationHelper.SignEncode(strm, originalInfo.Minimum);
            // Max value
            Size += SerializationHelper.SignEncode(strm, originalInfo.Maximum);
            // Units
            Size += SerializationHelper.Encode(strm, (uint)originalInfo.Unit);
            // resolution
            using BinaryWriter bw = new(strm);
            bw.Write(originalInfo.Resolution);
            Size += 4; // sizeof(float)
        }
        else if (originalInfo.Unit != defaultInfo.Unit)
        {
            // First min value
            Size += SerializationHelper.SignEncode(strm, originalInfo.Minimum);
            // Max value
            Size += SerializationHelper.SignEncode(strm, originalInfo.Maximum);
            // Units
            Size += SerializationHelper.Encode(strm, (uint)originalInfo.Unit);
        }
        else if (originalInfo.Maximum != defaultInfo.Maximum)
        {
            // First min value
            Size += SerializationHelper.SignEncode(strm, originalInfo.Minimum);
            // Max value
            Size += SerializationHelper.SignEncode(strm, originalInfo.Maximum);
        }
        else if (originalInfo.Minimum != defaultInfo.Minimum)
        {
            Size += SerializationHelper.SignEncode(strm, originalInfo.Minimum);
        }
    }

    public MetricEntryType CreateMetricEntry(StylusPointPropertyInfo propertyInfo, KnownTagCache.KnownTagIndex tag)
    {
        // First create the default Metric entry based on the property and type of metric entry and then use that to initialize the
        // metric entry data.
        Tag = tag;

        if (IsValidMetricEntry(propertyInfo, Tag, out var type, out var index))
            switch (type)
            {
                case MetricEntryType.Optional:
                {
                    Initialize(propertyInfo, MetricEntry_Optional[index].PropertyMetrics);
                    break;
                }
                case MetricEntryType.Must:
                case MetricEntryType.Custom:
                    Initialize(propertyInfo, DefaultPropertyMetrics);
                    break;
                default:
                    throw new ArgumentException(StrokeCollectionSerializer.ISFDebugMessage(
                        "MetricEntryType was persisted with Never flag which should never happen"));
            }

        return type;
    }


    private static bool IsValidMetricEntry(StylusPointPropertyInfo propertyInfo, KnownTagCache.KnownTagIndex tag,
        out MetricEntryType metricEntryType, out uint index)
    {
        index = 0;
        // If this is a custom property, check if all the Metric values are null or not. If they are then this is not a 
        // valid metric entry
        if (tag >= (KnownTagCache.KnownTagIndex)KnownIdCache.CustomGuidBaseIndex)
        {
            metricEntryType = MetricEntryType.Custom;
            if (int.MinValue == propertyInfo.Minimum &&
                int.MaxValue == propertyInfo.Maximum &&
                StylusPointPropertyUnit.None == propertyInfo.Unit &&
                DoubleUtil.AreClose(1.0, propertyInfo.Resolution))
                return false;
            return true;
        }

        int ul;
        // First find the property in the gaMetricEntry_Never. If it belongs to this list,
        // we will never write the metric table for this prop. So return FALSE;
        for (ul = 0; ul < MetricEntry_Never.Length; ul++)
            if (MetricEntry_Never[ul] == tag)
            {
                metricEntryType = MetricEntryType.Never;
                return false;
            }

        // Then search the property in the gaMetricEntry_Must list. If it belongs to this list,
        // we must always write the metric table for this prop. So return TRUE;
        for (ul = 0; ul < MetricEntry_Must.Length; ul++)
            if (MetricEntry_Must[ul] == tag)
            {
                metricEntryType = MetricEntryType.Must;
                if (propertyInfo.Minimum == DefaultPropertyMetrics.Minimum &&
                    propertyInfo.Maximum == DefaultPropertyMetrics.Maximum &&
                    propertyInfo.Unit == DefaultPropertyMetrics.Unit &&
                    DoubleUtil.AreClose(propertyInfo.Resolution, DefaultPropertyMetrics.Resolution))
                    return false;
                return true;
            }

        // Now seach it in the gaMetricEntry_Optional list. If it is there, check the metric values
        // agianst the default values and if there is any non default value, return TRUE;
        for (ul = 0; ul < MetricEntry_Optional.Length; ul++)
            if (MetricEntry_Optional[ul].Tag == tag)
            {
                metricEntryType = MetricEntryType.Optional;
                if (propertyInfo.Minimum == MetricEntry_Optional[ul].PropertyMetrics.Minimum &&
                    propertyInfo.Maximum == MetricEntry_Optional[ul].PropertyMetrics.Maximum &&
                    propertyInfo.Unit == MetricEntry_Optional[ul].PropertyMetrics.Unit &&
                    DoubleUtil.AreClose(propertyInfo.Resolution, MetricEntry_Optional[ul].PropertyMetrics.Resolution))
                    return false;
                index = (uint)ul;
                return true;
            }

        // it is not found in any of the list. Force to write all metric entries for the property.
        metricEntryType = MetricEntryType.Must;
        return true;
    }
}

internal class MetricBlock
{
    private MetricEntry _Entry;
    private uint _size;

    public uint MetricEntryCount { get; private set; }

    // Returns the size required to serialize this instance
    public uint Size => _size + SerializationHelper.VarSize(_size);

    public MetricEntry GetMetricEntryList()
    {
        return _Entry;
    }

    public void AddMetricEntry(MetricEntry newEntry)
    {
        if (null == newEntry)
            throw new ArgumentException(StrokeCollectionSerializer.ISFDebugMessage("MetricEntry cannot be null"));
        if (null == _Entry)
            _Entry = newEntry;
        else
            _Entry.Add(newEntry); // tack on at the end
        MetricEntryCount++;
        _size += newEntry.Size + SerializationHelper.VarSize(newEntry.Size) +
                 SerializationHelper.VarSize((uint)newEntry.Tag);
    }

    public MetricEntryType AddMetricEntry(StylusPointPropertyInfo property, KnownTagCache.KnownTagIndex tag)
    {
        // Create a new metric entry based on the packet information passed.
        MetricEntry entry = new();
        var type = entry.CreateMetricEntry(property, tag);

        // Don't add this entry to the global list if size is 0, means default metric values!
        if (0 == entry.Size) return type;

        var start = _Entry;
        if (null == start)
        {
            _Entry = entry;
        }
        else // tack on data at the end, want to keep x,y at the beginning
        {
            while (start.Next != null) start = start.Next;
            start.Next = entry;
        }

        MetricEntryCount++;
        _size += entry.Size + SerializationHelper.VarSize(entry.Size) + SerializationHelper.VarSize((uint)_Entry.Tag);
        return type;
    }

    public uint Pack(Stream strm)
    {
        // Write the size of the Block at the begining of the buffer.
        // But first check the validity of the buffer & its size
        uint cbWrite = 0;
        // First write the size of the block
        cbWrite = SerializationHelper.Encode(strm, _size);

        // Now write each entry for the block
        var entry = _Entry;
        while (null != entry)
        {
            cbWrite += SerializationHelper.Encode(strm, (uint)entry.Tag);
            cbWrite += SerializationHelper.Encode(strm, entry.Size);
            strm.Write(entry.Data, 0, (int)entry.Size);
            cbWrite += entry.Size;
            entry = entry.Next;
        }

        return cbWrite;
    }
    //
    //

    public bool CompareMetricBlock(MetricBlock metricColl, ref SetType setType)
    {
        if (null == metricColl)
            return false;

        // if both have null entry, implies default metric Block for both of them 
        // and it already exists in the list. Return TRUE
        // If only one of the blocks is empty, return FALSE - they cannot be merged 
        // because the other block may have customized GUID_X or GUID_Y.

        if (null == GetMetricEntryList())
            return metricColl.GetMetricEntryList() == null;

        if (null == metricColl.GetMetricEntryList())
            return false;

        // Else compare the entries

        var fTagFound = false;
        var cbLhs = MetricEntryCount; // No of entries in this block
        var cbRhs = metricColl.MetricEntryCount; // No of entries in the block to be compared

        MetricEntry outside, inside;
        if (metricColl.MetricEntryCount <= MetricEntryCount)
        {
            outside = metricColl.GetMetricEntryList();
            inside = GetMetricEntryList();
        }
        else
        {
            inside = metricColl.GetMetricEntryList();
            outside = GetMetricEntryList();
            setType = SetType.SuperSet;
        }

        // For each entry in metricColl, search for the same in this Block. 
        // If it is found, continue with the next entry of smaller Block. 
        while (null != outside)
        {
            fTagFound = false;
            // Always start at the begining of the larger block
            var temp = inside;
            while (null != temp)
            {
                if (outside.Compare(temp))
                {
                    fTagFound = true;
                    break;
                }

                temp = temp.Next;
            }

            if (!fTagFound)
                return false;

            // Found the entry; Continue with the next entry in the outside block
            outside = outside.Next;
        }

        return true;
    }
}