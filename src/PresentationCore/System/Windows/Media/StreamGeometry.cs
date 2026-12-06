// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description: Implementation of the class StreamGeometry
//

using System.ComponentModel;
using System.Windows.Media.Composition;
using MS.Internal;

namespace System.Windows.Media;

[TypeConverter(typeof(GeometryConverter))]
public sealed partial class StreamGeometry : Geometry
{
    private byte[] _data;
    internal DUCE.MultiChannelResource _duceResource;

    public override Rect Bounds
    {
        get
        {
            ReadPreamble();

            if (IsEmpty()) return Rect.Empty;

            MilRectD bounds = new();

            if (!AreBoundsValid(ref bounds))
            {
                // Update the cached bounds
                bounds = PathGeometry.GetPathBoundsAsRB(
                    GetPathGeometryData(),
                    null, // pen
                    Matrix.Identity,
                    StandardFlatteningTolerance,
                    ToleranceType.Absolute,
                    false); // Do not skip non-fillable figures

                CacheBounds(ref bounds);
            }

            return bounds.AsRect;
        }
    }

    public StreamGeometryContext Open()
    {
        WritePreamble();

        return new StreamGeometryCallbackContext(this);
    }


    public void Clear()
    {
        WritePreamble();

        _data = null;
        SetDirty();
        RegisterForAsyncUpdateResource();
    }

    public override bool IsEmpty()
    {
        ReadPreamble();

        if (_data == null || _data.Length <= 0) return true;

        unsafe
        {
            Invariant.Assert(_data != null && _data.Length >= sizeof(MIL_PATHGEOMETRY));
            fixed (byte* pbPathData = _data)
            {
                var pPathGeometry = (MIL_PATHGEOMETRY*)pbPathData;

                return pPathGeometry->FigureCount <= 0;
            }
        }
    }

    private bool AreBoundsValid(ref MilRectD bounds)
    {
        if (IsEmpty()) return false;

        unsafe
        {
            Debug.Assert(_data != null && _data.Length >= sizeof(MIL_PATHGEOMETRY));
            fixed (byte* pbPathData = _data)
            {
                var pGeometry = (MIL_PATHGEOMETRY*)pbPathData;

                var areBoundsValid = (pGeometry->Flags & MilPathGeometryFlags.BoundsValid) != 0;

                if (areBoundsValid) bounds = pGeometry->Bounds;

                return areBoundsValid;
            }
        }
    }

    private void CacheBounds(ref MilRectD bounds)
    {
        unsafe
        {
            Debug.Assert(_data != null && _data.Length >= sizeof(MIL_PATHGEOMETRY));
            fixed (byte* pbPathData = _data)
            {
                var pGeometry = (MIL_PATHGEOMETRY*)pbPathData;

                pGeometry->Flags |= MilPathGeometryFlags.BoundsValid;
                pGeometry->Bounds = bounds;
            }
        }
    }

    internal void SetDirty()
    {
        if (!IsEmpty())
            unsafe
            {
                Debug.Assert(_data != null && _data.Length >= sizeof(MIL_PATHGEOMETRY));
                fixed (byte* pbPathData = _data)
                {
                    var pGeometry = (MIL_PATHGEOMETRY*)pbPathData;

                    pGeometry->Flags &= ~MilPathGeometryFlags.BoundsValid;
                }
            }
    }

    public override bool MayHaveCurves()
    {
        // IsEmpty() calls ReadPreamble()
        if (IsEmpty()) return false;

        unsafe
        {
            Invariant.Assert(_data != null && _data.Length >= sizeof(MIL_PATHGEOMETRY));
            fixed (byte* pbPathData = _data)
            {
                var pPathGeometryData = (MIL_PATHGEOMETRY*)pbPathData;
                return (pPathGeometryData->Flags & MilPathGeometryFlags.HasCurves) != 0;
            }
        }
    }


    internal bool HasHollows()
    {
        // IsEmpty() calls ReadPreamble()
        if (IsEmpty()) return false;

        unsafe
        {
            Invariant.Assert(_data != null && _data.Length >= sizeof(MIL_PATHGEOMETRY));
            fixed (byte* pbPathData = _data)
            {
                var pPathGeometryData = (MIL_PATHGEOMETRY*)pbPathData;
                return (pPathGeometryData->Flags & MilPathGeometryFlags.HasHollows) != 0;
            }
        }
    }

    internal bool HasGaps()
    {
        // IsEmpty() calls ReadPreamble()
        if (IsEmpty()) return false;

        unsafe
        {
            Invariant.Assert(_data != null && _data.Length >= sizeof(MIL_PATHGEOMETRY));
            fixed (byte* pbPathData = _data)
            {
                var pPathGeometryData = (MIL_PATHGEOMETRY*)pbPathData;
                return (pPathGeometryData->Flags & MilPathGeometryFlags.HasGaps) != 0;
            }
        }
    }

    internal void Close(byte[] _buffer)
    {
        SetDirty();
        _data = _buffer;

        RegisterForAsyncUpdateResource();
    }

    protected override void OnChanged()
    {
        SetDirty();

        base.OnChanged();
    }

    internal override PathGeometry GetAsPathGeometry()
    {
        PathStreamGeometryContext ctx = new(FillRule, Transform);
        PathGeometry.ParsePathGeometryData(GetPathGeometryData(), ctx);

        return ctx.GetPathGeometry();
    }

    internal override PathFigureCollection GetTransformedFigureCollection(Transform transform)
    {
        var thisAsPathGeometry = GetAsPathGeometry();

        if (null != thisAsPathGeometry) return thisAsPathGeometry.GetTransformedFigureCollection(transform);

        return null;
    }

    internal override bool CanSerializeToString()
    {
        var transform = Transform;

        return (transform == null || transform.IsIdentity) &&
               !HasHollows() && !HasGaps();
    }

    internal override string ConvertToString(string format, IFormatProvider provider)
    {
        // Consider serializing Data more efficiently.

        return GetAsPathGeometry().ConvertToString(format, provider);
    }

    private void InvalidateResourceFigures(object sender, EventArgs args)
    {
        // This is necessary to invalidate the cached bounds.
        SetDirty();
        RegisterForAsyncUpdateResource();
    }

    internal override PathGeometryData GetPathGeometryData()
    {
        if (IsEmpty()) return GetEmptyPathGeometryData();

        PathGeometryData data = new()
        {
            FillRule = FillRule,
            Matrix = CompositionResourceManager.TransformToMilMatrix3x2D(Transform),
            SerializedData = _data
        };

        return data;
    }

    internal override void TransformPropertyChangedHook(DependencyPropertyChangedEventArgs e)
    {
        SetDirty();
    }


    private unsafe int GetFigureSize(byte* pbPathData)
    {
        var pPathGeometryData = (MIL_PATHGEOMETRY*)pbPathData;
        return pPathGeometryData == null ? 0 : (int)pPathGeometryData->Size;
    }

    internal override void UpdateResource(DUCE.Channel channel, bool skipOnChannelCheck)
    {
        // If we're told we can skip the channel check, then we must be on channel
        Debug.Assert(!skipOnChannelCheck || _duceResource.IsOnChannel(channel));

        if (skipOnChannelCheck || _duceResource.IsOnChannel(channel))
            checked
            {
                var vTransform = Transform;

                // Obtain handles for properties that implement DUCE.IResource
                DUCE.ResourceHandle hTransform;
                if (vTransform == null ||
                    ReferenceEquals(vTransform, Transform.Identity)
                   )
                    hTransform = DUCE.ResourceHandle.Null;
                else
                    hTransform = ((DUCE.IResource)vTransform).GetHandle(channel);

                DUCE.MILCMD_PATHGEOMETRY data;
                data.Type = MILCMD.MilCmdPathGeometry;
                data.Handle = _duceResource.GetHandle(channel);
                data.hTransform = hTransform;
                data.FillRule = FillRule;

                var pathDataToMarshal = _data ?? GetEmptyPathGeometryData().SerializedData;

                unsafe
                {
                    fixed (byte* pbPathData = pathDataToMarshal)
                    {
                        data.FiguresSize = (uint)GetFigureSize(pbPathData);

                        channel.BeginCommand(
                            (byte*)&data,
                            sizeof(DUCE.MILCMD_PATHGEOMETRY),
                            (int)data.FiguresSize
                        );

                        channel.AppendCommandData(pbPathData, (int)data.FiguresSize);
                    }

                    channel.EndCommand();
                }
            }

        base.UpdateResource(channel, skipOnChannelCheck);
    }

    internal override DUCE.ResourceHandle AddRefOnChannelCore(DUCE.Channel channel)
    {
        if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_PATHGEOMETRY))
        {
            var vTransform = Transform;

            if (vTransform != null) ((DUCE.IResource)vTransform).AddRefOnChannel(channel);

            UpdateResource(channel, true /* We already know that we're on channel */);
        }

        return _duceResource.GetHandle(channel);
    }

    internal override void ReleaseOnChannelCore(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        if (_duceResource.ReleaseOnChannel(channel))
        {
            var vTransform = Transform;
            if (vTransform != null) ((DUCE.IResource)vTransform).ReleaseOnChannel(channel);
        }
    }

    internal override DUCE.ResourceHandle GetHandleCore(DUCE.Channel channel)
    {
        // Note that we are in a lock here already.
        return _duceResource.GetHandle(channel);
    }

    internal override int GetChannelCountCore()
    {
        return _duceResource.GetChannelCount();
    }

    internal override DUCE.Channel GetChannelCore(int index)
    {
        return _duceResource.GetChannel(index);
    }

    protected override void CloneCore(Freezable source)
    {
        base.CloneCore(source);

        var sourceStream = (StreamGeometry)source;

        if (sourceStream._data != null && sourceStream._data.Length > 0)
        {
            _data = new byte[sourceStream._data.Length];
            sourceStream._data.CopyTo(_data, 0);
        }
    }

    protected override void CloneCurrentValueCore(Freezable source)
    {
        base.CloneCurrentValueCore(source);

        var sourceStream = (StreamGeometry)source;

        if (sourceStream._data != null && sourceStream._data.Length > 0)
        {
            _data = new byte[sourceStream._data.Length];
            sourceStream._data.CopyTo(_data, 0);
        }
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        base.GetAsFrozenCore(source);

        var sourceStream = (StreamGeometry)source;

        if (sourceStream._data != null && sourceStream._data.Length > 0)
        {
            _data = new byte[sourceStream._data.Length];
            sourceStream._data.CopyTo(_data, 0);
        }
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        base.GetCurrentValueAsFrozenCore(source);

        var sourceStream = (StreamGeometry)source;

        if (sourceStream._data != null && sourceStream._data.Length > 0)
        {
            _data = new byte[sourceStream._data.Length];
            sourceStream._data.CopyTo(_data, 0);
        }
    }
}

internal class StreamGeometryCallbackContext : ByteStreamGeometryContext
{
    private readonly StreamGeometry _owner;

    internal StreamGeometryCallbackContext(StreamGeometry owner)
    {
        _owner = owner;
    }

    protected override void CloseCore(byte[] data)
    {
        _owner.Close(data);
    }
}