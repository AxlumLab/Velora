// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
//
// Description: This file contains the implementation of RenderData.
//              A RenderData is the backing store for a Drawing or the contents
//              of a Visual.  It contains a data stream which is a byte array
//              containing renderdata instructions and an array of dependent resource.
//
//

using System.Buffers;
using System.Runtime.InteropServices;
using System.Windows.Media.Animation;
using System.Windows.Media.Composition;
using MS.Internal;
using MS.Utility;

namespace System.Windows.Media;

internal partial class RenderData : Freezable, DUCE.IResource, IDrawingContent
{
    // The buffer into which the renderdata is written
    private byte[] _buffer;

    // The offset of the beginning of the next record
    // We ensure that the types in our instruction structs are correctly aligned wrt. their
    // size for read/write access, assuming that the instruction struct sits at an 8-byte
    // boundary.  Thus _curOffset must always be at an 8-byte boundary to begin writing
    // an instruction.

    private FrugalStructList<object> _dependentResources;

    // DUCE resource
    private DUCE.MultiChannelResource _duceResource;

    internal RenderData()
    {
        // RenderData is a transient object that does not want to participate
        // as the InheritanceContext of any of its dependents.  (It can be
        // the Freezable context.)
        CanBeInheritanceContext = false;
    }


    internal int BitmapEffectStackDepth { get; set; }

    public int DataSize { get; private set; }


    public Rect GetContentBounds(BoundsDrawingContextWalker ctx)
    {
        Debug.Assert(ctx != null);

        DrawingContextWalk(ctx);
        return ctx.Bounds;
    }

    public void WalkContent(DrawingContextWalker walker)
    {
        DrawingContextWalk(walker);
    }

    public bool HitTestPoint(Point point)
    {
        HitTestDrawingContextWalker ctx = new HitTestWithPointDrawingContextWalker(point);

        DrawingContextWalk(ctx);

        return ctx.IsHit;
    }

    public IntersectionDetail HitTestGeometry(PathGeometry geometry)
    {
        HitTestDrawingContextWalker ctx =
            new HitTestWithGeometryDrawingContextWalker(geometry);

        DrawingContextWalk(ctx);

        return ctx.IntersectionDetail;
    }

    public void PropagateChangedHandler(EventHandler handler, bool adding)
    {
        Debug.Assert(!IsFrozen);

        if (adding)
            Changed += handler;
        else
            Changed -= handler;

        for (int i = 0, count = _dependentResources.Count; i < count; i++)
            if (_dependentResources[i] is Freezable freezableResource)
            {
                // Ideally, we would call OFPC(null, freezable) in AddDependentResource
                // but RenderData never removes resources so nothing would ever remove
                // the context pointer. Fortunately, content calls PropagateChangedHandler
                // when it cares and when it stops caring about its resources. Thus, we'll
                // do all context hookup here.
                if (adding)
                    OnFreezablePropertyChanged(null, freezableResource);
                else
                    OnFreezablePropertyChanged(freezableResource, null);
            }
            else
            {
                // If it's not a Freezable it may be an AnimationClockResource, which we
                // also need to handle.
                if (_dependentResources[i] is AnimationClockResource clockResource)
                {
                    // if it is a clock, it better not be a Freezable too or we'll
                    // end up firing the handler twice
                    Debug.Assert(_dependentResources[i] as Freezable == null);

                    clockResource.PropagateChangedHandlersCore(handler, adding);
                }
            }
    }


    DUCE.ResourceHandle DUCE.IResource.AddRefOnChannel(DUCE.Channel channel)
    {
        using (CompositionEngineLock.Acquire())
        {
            // AddRef'ing or Releasing the renderdata itself doesn't propgate through the dependents,
            // unless our ref goes from or to 0.  This is why we have this if statement guarding
            // the inner loop.
            if (_duceResource.CreateOrAddRefOnChannel(this, channel, DUCE.ResourceType.TYPE_RENDERDATA))
            {
                // First we AddRefOnChannel each of the dependent resources,
                // then we update our own.
                for (var i = 0; i < _dependentResources.Count; i++)
                {
                    var resource = _dependentResources[i] as DUCE.IResource;

                    resource?.AddRefOnChannel(channel);
                }

                UpdateResource(channel);
            }

            return _duceResource.GetHandle(channel);
        }
    }

    void DUCE.IResource.ReleaseOnChannel(DUCE.Channel channel)
    {
        using (CompositionEngineLock.Acquire())
        {
            Debug.Assert(_duceResource.IsOnChannel(channel));

            // AddRef'ing or Releasing the renderdata itself doesn't propgate through the dependents,
            // unless our ref goes from or to 0.  This is why we have this if statement guarding
            // the inner loop.
            if (_duceResource.ReleaseOnChannel(channel))
                for (var i = 0; i < _dependentResources.Count; i++)
                {
                    var resource = _dependentResources[i] as DUCE.IResource;

                    resource?.ReleaseOnChannel(channel);
                }
        }
    }

    DUCE.ResourceHandle DUCE.IResource.GetHandle(DUCE.Channel channel)
    {
        DUCE.ResourceHandle handle;

        // Reconsider the need for this lock when removing the MultiChannelResource.
        using (CompositionEngineLock.Acquire())
        {
            // This method is a short cut and must only be called while the ref count
            // of this resource on this channel is non-zero.  Thus we assert that this
            // resource is already on this channel.
            Debug.Assert(_duceResource.IsOnChannel(channel));

            handle = _duceResource.GetHandle(channel);
        }

        return handle;
    }

    int DUCE.IResource.GetChannelCount()
    {
        return _duceResource.GetChannelCount();
    }

    DUCE.Channel DUCE.IResource.GetChannel(int index)
    {
        return _duceResource.GetChannel(index);
    }

    void DUCE.IResource.RemoveChildFromParent(DUCE.IResource parent, DUCE.Channel channel)
    {
        throw new NotImplementedException();
    }

    DUCE.ResourceHandle DUCE.IResource.Get3DHandle(DUCE.Channel channel)
    {
        throw new NotImplementedException();
    }

    public unsafe void WriteDataRecord(MILCMD id,
        byte* pbRecord,
        int cbRecordSize)
    {
        Debug.Assert(cbRecordSize >= 0);

        // The records must always be padded to be QWORD aligned.
        Debug.Assert(DataSize % 8 == 0);
        Debug.Assert(cbRecordSize % 8 == 0);
        Debug.Assert(sizeof(RecordHeader) % 8 == 0);

        int totalSize, newOffset;
        checked
        {
            totalSize = cbRecordSize + sizeof(RecordHeader);
            newOffset = DataSize + totalSize;
        }

        // Do we need to increase the buffer size?
        // Yes, if there's no buffer or if the buffer is too small.
        if (_buffer == null || newOffset > _buffer.Length) EnsureBuffer(newOffset);

        // At this point, _buffer must be non-null and
        // _buffer.Length must be >= newOffset
        Debug.Assert(_buffer != null && _buffer.Length >= newOffset);

        // Also, because pinning a 0-length buffer fails, we assert this too.
        Debug.Assert(_buffer.Length > 0);

        RecordHeader header;

        header.Size = totalSize;
        header.Id = id;

        Marshal.Copy((IntPtr)(&header), _buffer, DataSize, sizeof(RecordHeader));
        Marshal.Copy((IntPtr)pbRecord, _buffer, DataSize + sizeof(RecordHeader), cbRecordSize);

        DataSize += totalSize;
    }

    protected override Freezable CreateInstanceCore()
    {
        return new RenderData();
    }

    // We don't need to call ReadPreamble() because this is an internal class.
    // Plus, the extra VerifyAccess() calls might be an issue.
    //
    // We don't need to call WritePreamble() because this cannot be frozen
    // (FreezeCore always returns false)
    //
    // We don't need to call WritePostscript() because we only care if children
    // below us change.
    //
    // About the calls to Invariant.Assert(false)... we're only implementing
    // Freezable to hook up parent pointers from the children Freezables
    // to the RenderData. RenderData should never be cloned or frozen and
    // the class is internal so we'll just put in some Asserts to make sure
    // we don't do it in the future.

    protected override void CloneCore(Freezable source)
    {
        Invariant.Assert(false);
    }

    protected override void CloneCurrentValueCore(Freezable source)
    {
        Invariant.Assert(false);
    }

    protected override bool FreezeCore(bool isChecking)
    {
        return false;
    }

    protected override void GetAsFrozenCore(Freezable source)
    {
        Invariant.Assert(false);
    }

    protected override void GetCurrentValueAsFrozenCore(Freezable source)
    {
        Invariant.Assert(false);
    }


    internal void BeginTopLevelBitmapEffect(int stackDepth)
    {
        BitmapEffectStackDepth = stackDepth;
    }

    internal void EndTopLevelBitmapEffect()
    {
        BitmapEffectStackDepth = 0;
    }

    public uint AddDependentResource(object o)
    {
        // Append the resource to the internal array.
        if (o == null) return 0;

        return (uint)(_dependentResources.Add(o) + 1);
    }


    private void UpdateResource(DUCE.Channel channel)
    {
        Debug.Assert(_duceResource.IsOnChannel(channel));

        MarshalToDUCE(channel);
    }


    private void EnsureBuffer(int cbRequiredSize)
    {
        Debug.Assert(cbRequiredSize >= 0);

        // If we don't have a buffer, this is easy: we simply allocate a new one of the appropriate size.
        if (_buffer == null)
        {
            _buffer = ArrayPool<byte>.Shared.Rent(cbRequiredSize);
        }
        else
        {
            // For efficiency, we shouldn't have been called if there's already enough room
            Debug.Assert(_buffer.Length < cbRequiredSize);

            // The new size will be 1.5 x the previous size, or the min size required (whichever is larger)
            // We perform the 1.5x math by taking 2x of the length and subtracting 0.5x the length because
            // the 2x and 0.5x can be figured via shifts.  This is ~2x faster than performing the floating
            // point math.
            var newSize = Math.Max((_buffer.Length << 1) - (_buffer.Length >> 1), cbRequiredSize);

            // This is a double-check against the math above - if newSize isn't at least cbRequiredSize,
            // this growth function is broken.
            Debug.Assert(newSize >= cbRequiredSize);

            var newBuffer = ArrayPool<byte>.Shared.Rent(newSize);

            unsafe
            {
                fixed (byte* pBuffer = _buffer)
                fixed (byte* pNewBuffer = newBuffer)
                {
                    Buffer.MemoryCopy(pBuffer, pNewBuffer, _buffer.Length, _buffer.Length);
                }
            }

            var oldBuffer = _buffer;
            _buffer = newBuffer;
            ArrayPool<byte>.Shared.Return(oldBuffer);
        }
    }

    private object DependentLookup(uint index)
    {
        Debug.Assert(index <= int.MaxValue);

        if (index == 0) return null;

        Debug.Assert(_dependentResources.Count >= index);

        return _dependentResources[(int)index - 1];
    }

    internal struct RecordHeader
    {
        public int Size;
        public MILCMD Id;
    }

    private enum PushType
    {
        BitmapEffect,
        Other
    }
}