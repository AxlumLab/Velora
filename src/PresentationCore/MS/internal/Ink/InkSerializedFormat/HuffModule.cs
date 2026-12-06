// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace MS.Internal.Ink.InkSerializedFormat;

internal class HuffModule
{
    private readonly HuffCodec[] _defaultHuffCodecs = new HuffCodec[AlgoModule.DefaultBAACount];

    //unused
    //private List<CodeLookup>    _lookupList = new List<CodeLookup>();
    private readonly List<HuffCodec> _huffCodecs = new();

    private DeltaDelta _defaultDtxf;

    private DeltaDelta DefaultDeltaDelta
    {
        get
        {
            _defaultDtxf ??= new DeltaDelta();
            return _defaultDtxf;
        }
    }

    internal HuffCodec GetDefCodec(uint index)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, AlgoModule.DefaultBAACount);

        var huffCodec = _defaultHuffCodecs[index];
        if (huffCodec == null)
        {
            huffCodec = new HuffCodec(index);
            _defaultHuffCodecs[index] = huffCodec;
        }

        return huffCodec;
    }

    internal HuffCodec FindCodec(byte algoData)
    {
        var codec = (byte)(algoData & 0x1f);
        //unused
        //if ((0x20 & algoData) != 0)
        //{
        //    int iLookup = (algoData & 0x1f);
        //    if ((iLookup > 0) && (iLookup <= _lookupList.Count))
        //    {
        //        codec = _lookupList[iLookup - 1].Byte;
        //    }
        //}

        if (codec < AlgoModule.DefaultBAACount) return GetDefCodec(codec);

        if (codec >= _huffCodecs.Count + AlgoModule.DefaultBAACount)
            throw new ArgumentException(StrokeCollectionSerializer.ISFDebugMessage("invalid codec computed"));
        return _huffCodecs[codec - AlgoModule.DefaultBAACount];
    }

    internal DataXform FindDtXf(byte algoData)
    {
        //unused
        //if ((0x20 & algoData) != 0)
        //{
        //    int lookupIndex = (int)(algoData & 0x1f);
        //    if ((lookupIndex > 0) && (lookupIndex < _lookupList.Count))
        //    {
        //        return _lookupList[lookupIndex].DeltaDelta;
        //    }
        //}
        return DefaultDeltaDelta;
    }

    //unused
    //private class CodeLookup
    //{
    //    internal CodeLookup(DeltaDelta dd, byte b)
    //    {
    //        if (dd == null) { throw new ArgumentNullException(); }
    //        DeltaDelta = dd;
    //        Byte = b;
    //    }
    //    internal DeltaDelta DeltaDelta;
    //    internal Byte Byte;
    //}
}