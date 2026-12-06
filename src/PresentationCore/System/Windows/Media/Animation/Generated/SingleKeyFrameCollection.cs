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

public class SingleKeyFrameCollection : Freezable, IList
{
    private static SingleKeyFrameCollection s_emptyCollection;

    private List<SingleKeyFrame> _keyFrames;


    public SingleKeyFrameCollection()
    {
        _keyFrames = new List<SingleKeyFrame>(2);
    }


    public static SingleKeyFrameCollection Empty
    {
        get
        {
            if (s_emptyCollection == null)
            {
                SingleKeyFrameCollection emptyCollection = new()
                {
                    _keyFrames = new List<SingleKeyFrame>(0)
                };
                emptyCollection.Freeze();

                s_emptyCollection = emptyCollection;
            }

            return s_emptyCollection;
        }
    }

    public SingleKeyFrame this[int index]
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
                    "SingleKeyFrameCollection[{0}]", index));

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
        return Add((SingleKeyFrame)keyFrame);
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
        return Contains((SingleKeyFrame)keyFrame);
    }

    int IList.IndexOf(object keyFrame)
    {
        return IndexOf((SingleKeyFrame)keyFrame);
    }

    void IList.Insert(int index, object keyFrame)
    {
        Insert(index, (SingleKeyFrame)keyFrame);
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
        Remove((SingleKeyFrame)keyFrame);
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
        set => this[index] = (SingleKeyFrame)value;
    }


    public new SingleKeyFrameCollection Clone()
    {
        return (SingleKeyFrameCollection)base.Clone();
    }

    protected override Freezable CreateInstanceCore()
    {
        return new SingleKeyFrameCollection();
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceCollection = (SingleKeyFrameCollection)sourceFreezable;
        base.CloneCore(sourceFreezable);

        var count = sourceCollection._keyFrames.Count;

        _keyFrames = new List<SingleKeyFrame>(count);

        for (var i = 0; i < count; i++)
        {
            var keyFrame = (SingleKeyFrame)sourceCollection._keyFrames[i].Clone();
            _keyFrames.Add(keyFrame);
            OnFreezablePropertyChanged(null, keyFrame);
        }
    }


    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceCollection = (SingleKeyFrameCollection)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);

        var count = sourceCollection._keyFrames.Count;

        _keyFrames = new List<SingleKeyFrame>(count);

        for (var i = 0; i < count; i++)
        {
            var keyFrame = (SingleKeyFrame)sourceCollection._keyFrames[i].CloneCurrentValue();
            _keyFrames.Add(keyFrame);
            OnFreezablePropertyChanged(null, keyFrame);
        }
    }


    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceCollection = (SingleKeyFrameCollection)sourceFreezable;
        base.GetAsFrozenCore(sourceFreezable);

        var count = sourceCollection._keyFrames.Count;

        _keyFrames = new List<SingleKeyFrame>(count);

        for (var i = 0; i < count; i++)
        {
            var keyFrame = (SingleKeyFrame)sourceCollection._keyFrames[i].GetAsFrozen();
            _keyFrames.Add(keyFrame);
            OnFreezablePropertyChanged(null, keyFrame);
        }
    }


    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceCollection = (SingleKeyFrameCollection)sourceFreezable;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);

        var count = sourceCollection._keyFrames.Count;

        _keyFrames = new List<SingleKeyFrame>(count);

        for (var i = 0; i < count; i++)
        {
            var keyFrame = (SingleKeyFrame)sourceCollection._keyFrames[i].GetCurrentValueAsFrozen();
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

    public void CopyTo(SingleKeyFrame[] array, int index)
    {
        ReadPreamble();

        _keyFrames.CopyTo(array, index);
    }

    public int Add(SingleKeyFrame keyFrame)
    {
        ArgumentNullException.ThrowIfNull(keyFrame);

        WritePreamble();

        OnFreezablePropertyChanged(null, keyFrame);
        _keyFrames.Add(keyFrame);

        WritePostscript();

        return _keyFrames.Count - 1;
    }

    public bool Contains(SingleKeyFrame keyFrame)
    {
        ReadPreamble();

        return _keyFrames.Contains(keyFrame);
    }

    public int IndexOf(SingleKeyFrame keyFrame)
    {
        ReadPreamble();

        return _keyFrames.IndexOf(keyFrame);
    }

    public void Insert(int index, SingleKeyFrame keyFrame)
    {
        ArgumentNullException.ThrowIfNull(keyFrame);

        WritePreamble();

        OnFreezablePropertyChanged(null, keyFrame);
        _keyFrames.Insert(index, keyFrame);

        WritePostscript();
    }

    public void Remove(SingleKeyFrame keyFrame)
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