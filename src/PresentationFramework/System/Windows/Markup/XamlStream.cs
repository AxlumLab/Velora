// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
* Purpose:  Contains the Reader/Writer stream implementation for
*           Doing async parsing on a separate thread.
*
\***************************************************************************/

using System.Collections;
using System.IO;
using System.Threading;

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

internal class ReadWriteStreamManager
{
#if PBTCOMPILER
    // The compiler only needs the class definition, and none of the implementation.
    private ReadWriteStreamManager()
#else
    internal ReadWriteStreamManager()
#endif
    {
        ReaderFirstBufferPosition = 0;
        WriterFirstBufferPosition = 0;
        ReaderBufferArrayList = new ArrayList();
        WriterBufferArrayList = new ArrayList();

        WriterStream = new WriterStream(this);
        ReaderStream = new ReaderStream(this);

        _bufferLock = new ReaderWriterLock();
    }


    internal void Write(byte[] buffer, int offset, int count)
    {
#if DEBUG
        Debug.Assert(!WriteComplete, "Write called after close");
#endif
        Debug.Assert(null != buffer, "Null buffer past to the Writer");

        // if nothing to write then just return.
        if (0 == count) return;

        var writeBuffer = GetBufferFromFilePosition(
            WritePosition, false /*writer*/,
            out var bufferOffset, out var bufferIndex);

        Debug.Assert(null != writeBuffer, "Null writeBuffer returned");

        // see how many bits fit into this buffer.
        var availableBytesInBuffer = BufferSize - bufferOffset;
        var leftOverBytes = 0;
        var bufferWriteCount = 0;

        // check if ther is enough room in the write buffer to meet the
        // request or if there will be leftOverBytes.
        if (count > availableBytesInBuffer)
        {
            bufferWriteCount = availableBytesInBuffer;
            leftOverBytes = count - availableBytesInBuffer;
        }
        else
        {
            leftOverBytes = 0;
            bufferWriteCount = count;
        }

        Debug.Assert(0 < bufferWriteCount, "Not writing any bytes to the buffer");

        // now loop through writing out all or the number of bits that can fit in the buffer.
        for (var loopCount = 0; loopCount < bufferWriteCount; loopCount++)
        {
            Debug.Assert(bufferOffset < BufferSize, "Trying to Read past bufer");

            writeBuffer[bufferOffset++] = buffer[offset++];
        }

        // update the writePosition
        WritePosition += bufferWriteCount;

        // check if need to update length of the file that the writer sees.
        if (WritePosition > WriteLength) WriteLength = WritePosition;

        // if we have any leftOver Bytes call Write Again.
        if (leftOverBytes > 0) Write(buffer, offset, leftOverBytes);
    }

    internal long WriterSeek(long offset, SeekOrigin loc)
    {
        WritePosition = loc switch
        {
            SeekOrigin.Begin => (int)offset,
            SeekOrigin.Current => (int)(WritePosition + offset),
            SeekOrigin.End => throw new NotSupportedException(SR.ParserWriterNoSeekEnd),
            _ => throw new ArgumentException(SR.ParserWriterUnknownOrigin)
        };
        if (!(WritePosition <= WriteLength)
            ||
            !(WritePosition >= ReadLength))
            throw new ArgumentOutOfRangeException(nameof(offset));

        return WritePosition;
    }


    internal void UpdateReaderLength(long position)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(position, ReadLength);
#if DEBUG
        Debug.Assert(!WriteComplete, "UpdateReaderLength called after close");
#endif

        ReadLength = position;

        ArgumentOutOfRangeException.ThrowIfGreaterThan(position, WriteLength);

        // safe for them to check and remove unused buffers.
        CheckIfCanRemoveFromArrayList(position, WriterBufferArrayList,
            ref _writerFirstBufferPosition);
    }

    internal void WriterClose()
    {
#if DEBUG
        WriteComplete = true;
#endif
    }


    internal int Read(byte[] buffer, int offset, int count)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, ReadLength - ReadPosition);

        var readBuffer = GetBufferFromFilePosition(
            ReadPosition, true /*reader*/,
            out var bufferOffset, out var bufferIndex);


        Debug.Assert(bufferOffset < BufferSize, "Calculated bufferOffset is greater than buffer");

        // see how many bytes we can read from this buffer.
        var availableBytesInBuffer = BufferSize - bufferOffset;
        var leftOverBytes = 0;
        var bufferReadCount = 0;

        // check if ther is enough room in the write buffer to meet the
        // request or if there will be leftOverBytes.
        if (count > availableBytesInBuffer)
        {
            bufferReadCount = availableBytesInBuffer;
            leftOverBytes = count - availableBytesInBuffer;
        }
        else
        {
            leftOverBytes = 0;
            bufferReadCount = count;
        }

        Debug.Assert(0 < bufferReadCount, "Not reading any bytes to the buffer");

        for (var loopCount = 0; loopCount < bufferReadCount; loopCount++)
        {
            // make sure not going over the buffer.
            Debug.Assert(bufferOffset < BufferSize, "Trying ot read past buffer");
            buffer[offset++] = readBuffer[bufferOffset++];
        }

        // update the read position
        ReadPosition += bufferReadCount;


        if (leftOverBytes > 0) Read(buffer, offset, leftOverBytes);

        return count;
    }


    internal int ReadByte()
    {
        var buffer = new byte[1];

        // uses Read to validate if reading past the end of the file.
        Read(buffer, 0, 1);
        return buffer[0];
    }

    internal long ReaderSeek(long offset, SeekOrigin loc)
    {
        ReadPosition = loc switch
        {
            SeekOrigin.Begin => (int)offset,
            SeekOrigin.Current => (int)(ReadPosition + offset),
            SeekOrigin.End => throw new NotSupportedException(SR.ParserWriterNoSeekEnd),
            _ => throw new ArgumentException(SR.ParserWriterUnknownOrigin)
        };

        // validate if at a good readPosition.
        if (!(ReadPosition >= ReaderFirstBufferPosition)
            ||
            !(ReadPosition < ReadLength))
            throw new ArgumentOutOfRangeException(nameof(offset));

        return ReadPosition;
    }

    internal void ReaderDoneWithFileUpToPosition(long position)
    {
        // call CheckIfCanRemove to update the readers BufferPositions
        // and do any cleanup.
        CheckIfCanRemoveFromArrayList(position, ReaderBufferArrayList,
            ref _readerFirstBufferPosition);
    }


    private byte[] GetBufferFromFilePosition(long position, bool reader,
        out int bufferOffset, out int bufferIndex)
    {
        byte[] buffer = null;

        // get bufferArray and firstBuffer position based
        // on if being called by the reader or the writer.
        ArrayList bufferArray; // arraylist of buffers
        long firstBufferPosition; // absolute file position of first buffer in the arrayList


        // Ensure that while buffer and buffer position are stable while calculating
        // buffer offsets and retrieving the buffer.  The tokenizer thread can call
        // CheckIfCanRemoveFromArrayList, which uses this same lock when modifying the
        // writer buffer.
        _bufferLock.AcquireWriterLock(-1);

        if (reader)
        {
            bufferArray = ReaderBufferArrayList;
            firstBufferPosition = ReaderFirstBufferPosition;
        }
        else
        {
            bufferArray = WriterBufferArrayList;
            firstBufferPosition = WriterFirstBufferPosition;
        }

        // calc get the bufferIndex
        bufferIndex = (int)((position - firstBufferPosition) / BufferSize);

        // calc the byte offset in the buffer for the position
        bufferOffset =
            (int)(position - firstBufferPosition - bufferIndex * BufferSize);

        Debug.Assert(bufferOffset < BufferSize, "Calculated bufferOffset is greater than buffer");

        // check if we need to allocate a new buffer.
        if (bufferArray.Count <= bufferIndex)
        {
            Debug.Assert(bufferArray.Count == bufferIndex, "Need to allocate more than one buffer");
            Debug.Assert(!reader, "Allocating a buffer on Read");

            buffer = new byte[BufferSize];

            // add to both the reader and writer ArrayLists.
            ReaderBufferArrayList.Add(buffer);
            WriterBufferArrayList.Add(buffer);
        }
        else
        {
            // just use the buffer that is there.
            buffer = bufferArray[bufferIndex] as byte[];
        }

        _bufferLock.ReleaseWriterLock();

        return buffer;
    }

    private void CheckIfCanRemoveFromArrayList(long position, ArrayList arrayList, ref long firstBufferPosition)
    {
        // see if there are any buffers we can get rid of.
        var bufferIndex = (int)((position - firstBufferPosition) / BufferSize);

        if (bufferIndex > 0)
        {
            // we can safely remove all previous buffers from the ArrayList.
            var numBuffersToRemove = bufferIndex;

            // Ensure that while modifying the buffer position and buffer list that
            // another thread can't get partially updated information while
            // calling GetBufferFromFilePosition().
            _bufferLock.AcquireWriterLock(-1);

            // update buffer position offset for number of buffers to be
            // removed.
            firstBufferPosition += numBuffersToRemove * BufferSize;

            arrayList.RemoveRange(0, bufferIndex);

            _bufferLock.ReleaseWriterLock();
        }
    }


    internal WriterStream WriterStream { get; }

    internal ReaderStream ReaderStream { get; }

    internal long ReadPosition { get; set; }


    internal long ReadLength { get; set; }

    internal long WritePosition { get; set; }

    internal long WriteLength { get; set; }


    private int BufferSize => _bufferSize;


    private long ReaderFirstBufferPosition
    {
        get => _readerFirstBufferPosition;
        set => _readerFirstBufferPosition = value;
    }

    private long WriterFirstBufferPosition
    {
        get => _writerFirstBufferPosition;
        set => _writerFirstBufferPosition = value;
    }

    private ArrayList ReaderBufferArrayList { get; set; }

    private ArrayList WriterBufferArrayList { get; set; }

#if DEBUG
    internal bool WriteComplete { get; private set; }
#endif


    private readonly ReaderWriterLock _bufferLock;

    private long _readerFirstBufferPosition;
    private long _writerFirstBufferPosition;
#if DEBUG
#endif

    // size of each allocated buffer.
    private const int _bufferSize = 4096;
}

internal class WriterStream : Stream
{
    internal WriterStream(ReadWriteStreamManager streamManager)
    {
        StreamManager = streamManager;
    }


    public override bool CanRead => false;

    public override bool CanSeek => true;

    public override bool CanWrite => true;

    public override long Length => StreamManager.WriteLength;

    public override long Position
    {
        get => -1;
        set => throw new NotSupportedException();
    }


    private ReadWriteStreamManager StreamManager { get; }

    public override void Close()
    {
        StreamManager.WriterClose();
    }

    public override void Flush()
    {
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        throw new NotSupportedException();
    }

    public override int ReadByte()
    {
        throw new NotSupportedException();
    }

    public override long Seek(long offset, SeekOrigin loc)
    {
        return StreamManager.WriterSeek(offset, loc);
    }

    public override void SetLength(long value)
    {
        throw new NotSupportedException();
    }


    public override void Write(byte[] buffer, int offset, int count)
    {
        StreamManager.Write(buffer, offset, count);
    }


    internal void UpdateReaderLength(long position)
    {
        StreamManager.UpdateReaderLength(position);
    }
}

internal class ReaderStream : Stream
{
    internal ReaderStream(ReadWriteStreamManager streamManager)
    {
        StreamManager = streamManager;
    }


    public override bool CanRead => true;

    public override bool CanSeek => true;

    public override bool CanWrite => false;

    public override long Length => StreamManager.ReadLength;

    public override long Position
    {
        get => StreamManager.ReadPosition;
        set => StreamManager.ReaderSeek(value, SeekOrigin.Begin);
    }

#if DEBUG
    internal bool IsWriteComplete => StreamManager.WriteComplete;
#endif


    private ReadWriteStreamManager StreamManager { get; }

    public override void Close()
    {
        Debug.Fail("Close called on ReaderStream");
    }

    public override void Flush()
    {
        Debug.Fail("Flush called on ReaderStream");
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        return StreamManager.Read(buffer, offset, count);
    }

    public override int ReadByte()
    {
        return StreamManager.ReadByte();
    }


    public override long Seek(long offset, SeekOrigin loc)
    {
        return StreamManager.ReaderSeek(offset, loc);
    }

    public override void SetLength(long value)
    {
        throw new NotSupportedException();
    }


    public override void Write(byte[] buffer, int offset, int count)
    {
        throw new NotSupportedException();
    }


    internal void ReaderDoneWithFileUpToPosition(long position)
    {
        StreamManager.ReaderDoneWithFileUpToPosition(position);
    }
}