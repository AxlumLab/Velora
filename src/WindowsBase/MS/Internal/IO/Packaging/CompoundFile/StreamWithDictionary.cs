// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//   The object for wrapping a data stream and its associated context
//   information dictionary.

using System.Collections;
using System.IO;

namespace MS.Internal.IO.Packaging.CompoundFile;

internal class StreamWithDictionary : Stream, IDictionary
{
    private readonly IDictionary baseDictionary;
    private readonly Stream baseStream;

    internal StreamWithDictionary(Stream wrappedStream, IDictionary wrappedDictionary)
    {
        baseStream = wrappedStream;
        baseDictionary = wrappedDictionary;
    }

    /*************************************************************************/
    // Stream members
    public override bool CanRead => !Disposed && baseStream.CanRead;
    public override bool CanSeek => !Disposed && baseStream.CanSeek;
    public override bool CanWrite => !Disposed && baseStream.CanWrite;

    public override long Length
    {
        get
        {
            CheckDisposed();
            return baseStream.Length;
        }
    }

    public override long Position
    {
        get
        {
            CheckDisposed();
            return baseStream.Position;
        }
        set
        {
            CheckDisposed();
            baseStream.Position = value;
        }
    }

    internal bool Disposed { get; private set; }

    /*************************************************************************/
    // IDictionary members
    bool IDictionary.Contains(object key)
    {
        CheckDisposed();
        return baseDictionary.Contains(key);
    }

    void IDictionary.Add(object key, object val)
    {
        CheckDisposed();
        baseDictionary.Add(key, val);
    }

    void IDictionary.Clear()
    {
        CheckDisposed();
        baseDictionary.Clear();
    }

    IDictionaryEnumerator IDictionary.GetEnumerator()
    {
        CheckDisposed();
        // IDictionary.GetEnumerator vs. IEnumerable.GetEnumerator?
        return baseDictionary.GetEnumerator();
    }

    void IDictionary.Remove(object key)
    {
        CheckDisposed();
        baseDictionary.Remove(key);
    }

    object IDictionary.this[object index]
    {
        get
        {
            CheckDisposed();
            return baseDictionary[index];
        }
        set
        {
            CheckDisposed();
            baseDictionary[index] = value;
        }
    }

    ICollection IDictionary.Keys
    {
        get
        {
            CheckDisposed();
            return baseDictionary.Keys;
        }
    }

    ICollection IDictionary.Values
    {
        get
        {
            CheckDisposed();
            return baseDictionary.Values;
        }
    }

    bool IDictionary.IsReadOnly
    {
        get
        {
            CheckDisposed();
            return baseDictionary.IsReadOnly;
        }
    }

    bool IDictionary.IsFixedSize
    {
        get
        {
            CheckDisposed();
            return baseDictionary.IsFixedSize;
        }
    }

    /*************************************************************************/
    // ICollection methods

    void ICollection.CopyTo(Array array, int index)
    {
        CheckDisposed();
        baseDictionary.CopyTo(array, index);
    }

    int ICollection.Count
    {
        get
        {
            CheckDisposed();
            return baseDictionary.Count;
        }
    }

    object ICollection.SyncRoot
    {
        get
        {
            CheckDisposed();
            return baseDictionary.SyncRoot;
        }
    }

    bool ICollection.IsSynchronized
    {
        get
        {
            CheckDisposed();
            return baseDictionary.IsSynchronized;
        }
    }

    /*************************************************************************/
    // IEnumerable method

    IEnumerator IEnumerable.GetEnumerator()
    {
        CheckDisposed();
        return ((IEnumerable)baseDictionary).GetEnumerator();
    }

    public override void Flush()
    {
        CheckDisposed();
        baseStream.Flush();
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        CheckDisposed();
        return baseStream.Seek(offset, origin);
    }

    public override void SetLength(long newLength)
    {
        CheckDisposed();
        baseStream.SetLength(newLength);
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        CheckDisposed();
        return baseStream.Read(buffer, offset, count);
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        CheckDisposed();
        baseStream.Write(buffer, offset, count);
    }

    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing && !Disposed)
            {
                Disposed = true;
                baseStream.Close();
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    private void CheckDisposed()
    {
        ObjectDisposedException.ThrowIf(Disposed, typeof(Stream));
    }
}