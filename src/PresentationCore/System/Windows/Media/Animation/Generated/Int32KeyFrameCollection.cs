// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// This file was generated, please do not edit it directly.
//
// Please see MilCodeGen.html for more information.
//

using System.Collections;
using System.Globalization;

namespace System.Windows.Media.Animation;

public class Int32KeyFrameCollection : Freezable, IList
{
    private static Int32KeyFrameCollection s_emptyCollection;

    private List<Int32KeyFrame> _keyFrames;


    public Int32KeyFrameCollection()
    {
        _keyFrames = new List<Int32KeyFrame>(2);
    }


    public static Int32KeyFrameCollection Empty
    {
        get
        {
            if (s_emptyCollection == null)
            {
                Int32KeyFrameCollection emptyCollection = new()
                {
                    _keyFrames = new List<Int32KeyFrame>(0)
                };
                emptyCollection.Freeze();

                s_emptyCollection = emptyCollection;
            }

            return s_emptyCollection;
        }
    }

    public Int32KeyFrame this[int index]
    {
        get
        {
            ReadPreamble();

            return _keyFrames[index];
        }
        set
        {
            if (value == null)
                throw new ArgumentNullException(string.Format(CultureInfo.InvariantCulture,
                    "Int32KeyFrameCollection[{0}]", index));

            WritePreamble();

            if (value != _keyFrames[index])
            {
                OnFreezablePropertyChanged(_keyFrames[index], value);
                _keyFrames[index] = value;

                Debug.Assert(_keyFrames[index] != null);

                WritePostscript();
            }
        }
    }


    public IEnumerator GetEnumerator()
    {
        ReadPreamble();

        return _keyFrames.GetEnumerator();
    }


    public int Count
    {
        get
        {
            ReadPreamble();

            return _keyFrames.Count;
        }
    }

    public bool IsSynchronized
    {
        get
        {
            ReadPreamble();

            return IsFrozen || Dispatcher != null;
        }
    }

    public object SyncRoot
    {
        get
        {
            ReadPreamble();

            return ((ICollection)_keyFrames).SyncRoot;
        }
    }

    void ICollection.CopyTo(Array array, int index)
    {
        ReadPreamble();

        ((ICollection)_keyFrames).CopyTo(array, index);
    }


    int IList.Add(object keyFrame)
    {
        return Add((Int32KeyFrame)keyFrame);
    }

    public void Clear()
    {
        WritePreamble();

        if (_keyFrames.Count > 0)
        {
            for (var i = 0; i < _keyFrames.Count; i++) OnFreezablePropertyChanged(_keyFrames[i], null);

            _keyFrames.Clear();

            WritePostscript();
        }
    }

    bool IList.Contains(object keyFrame)
    {
        return Contains((Int32KeyFrame)keyFrame);
    }

    int IList.IndexOf(object keyFrame)
    {
        return IndexOf((Int32KeyFrame)keyFrame);
    }

    void IList.Insert(int index, object keyFrame)
    {
        Insert(index, (Int32KeyFrame)keyFrame);
    }

    public bool IsFixedSize
    {
        get
        {
            ReadPreamble();

            return IsFrozen;
        }
    }

    public bool IsReadOnly
    {
        get
        {
            ReadPreamble();

            return IsFrozen;
        }
    }

    void IList.Remove(object keyFrame)
    {
        Remove((Int32KeyFrame)keyFrame);
    }

    public void RemoveAt(int index)
    {
        WritePreamble();

        OnFreezablePropertyChanged(_keyFrames[index], null);
        _keyFrames.RemoveAt(index);

        WritePostscript();
    }

    object IList.this[int index]
    {
        get => this[index];
        set => this[index] = (Int32KeyFrame)value;
    }


    public new Int32KeyFrameCollection Clone()
    {
        return (Int32KeyFrameCollection)base.Clone();
    }

    protected override Freezable CreateInstanceCore()
    {
        return new Int32KeyFrameCollection();
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceCollection = (Int32KeyFrameCollection)sourceFreezable;
        base.CloneCore(sourceFreezable);

        var count = sourceCollection._keyFrames.Count;

        _keyFrames = new List<Int32KeyFrame>(count);

        for (var i = 0; i < count; i++)
        {
            var keyFrame = (Int32KeyFrame)sourceCollection._keyFrames[i].Clone();
            _keyFrames.Add(keyFrame);
            OnFreezablePropertyChanged(null, keyFrame);
        }
    }


    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceCollection = (Int32KeyFrameCollection)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);

        var count = sourceCollection._keyFrames.Count;

        _keyFrames = new List<Int32KeyFrame>(count);

        for (var i = 0; i < count; i++)
        {
            var keyFrame = (Int32KeyFrame)sourceCollection._keyFrames[i].CloneCurrentValue();
            _keyFrames.Add(keyFrame);
            OnFreezablePropertyChanged(null, keyFrame);
        }
    }


    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceCollection = (Int32KeyFrameCollection)sourceFreezable;
        base.GetAsFrozenCore(sourceFreezable);

        var count = sourceCollection._keyFrames.Count;

        _keyFrames = new List<Int32KeyFrame>(count);

        for (var i = 0; i < count; i++)
        {
            var keyFrame = (Int32KeyFrame)sourceCollection._keyFrames[i].GetAsFrozen();
            _keyFrames.Add(keyFrame);
            OnFreezablePropertyChanged(null, keyFrame);
        }
    }


    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceCollection = (Int32KeyFrameCollection)sourceFreezable;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);

        var count = sourceCollection._keyFrames.Count;

        _keyFrames = new List<Int32KeyFrame>(count);

        for (var i = 0; i < count; i++)
        {
            var keyFrame = (Int32KeyFrame)sourceCollection._keyFrames[i].GetCurrentValueAsFrozen();
            _keyFrames.Add(keyFrame);
            OnFreezablePropertyChanged(null, keyFrame);
        }
    }

    protected override bool FreezeCore(bool isChecking)
    {
        var canFreeze = base.FreezeCore(isChecking);

        for (var i = 0; i < _keyFrames.Count && canFreeze; i++) canFreeze &= Freeze(_keyFrames[i], isChecking);

        return canFreeze;
    }

    public void CopyTo(Int32KeyFrame[] array, int index)
    {
        ReadPreamble();

        _keyFrames.CopyTo(array, index);
    }

    public int Add(Int32KeyFrame keyFrame)
    {
        ArgumentNullException.ThrowIfNull(keyFrame);

        WritePreamble();

        OnFreezablePropertyChanged(null, keyFrame);
        _keyFrames.Add(keyFrame);

        WritePostscript();

        return _keyFrames.Count - 1;
    }

    public bool Contains(Int32KeyFrame keyFrame)
    {
        ReadPreamble();

        return _keyFrames.Contains(keyFrame);
    }

    public int IndexOf(Int32KeyFrame keyFrame)
    {
        ReadPreamble();

        return _keyFrames.IndexOf(keyFrame);
    }

    public void Insert(int index, Int32KeyFrame keyFrame)
    {
        ArgumentNullException.ThrowIfNull(keyFrame);

        WritePreamble();

        OnFreezablePropertyChanged(null, keyFrame);
        _keyFrames.Insert(index, keyFrame);

        WritePostscript();
    }

    public void Remove(Int32KeyFrame keyFrame)
    {
        WritePreamble();

        if (_keyFrames.Contains(keyFrame))
        {
            OnFreezablePropertyChanged(keyFrame, null);
            _keyFrames.Remove(keyFrame);

            WritePostscript();
        }
    }
}