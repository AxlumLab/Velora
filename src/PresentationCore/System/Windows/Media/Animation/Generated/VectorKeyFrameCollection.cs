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

public class VectorKeyFrameCollection : Freezable, IList
{
    private static VectorKeyFrameCollection s_emptyCollection;

    private List<VectorKeyFrame> _keyFrames;


    public VectorKeyFrameCollection()
    {
        _keyFrames = new List<VectorKeyFrame>(2);
    }


    public static VectorKeyFrameCollection Empty
    {
        get
        {
            if (s_emptyCollection == null)
            {
                VectorKeyFrameCollection emptyCollection = new()
                {
                    _keyFrames = new List<VectorKeyFrame>(0)
                };
                emptyCollection.Freeze();

                s_emptyCollection = emptyCollection;
            }

            return s_emptyCollection;
        }
    }

    public VectorKeyFrame this[int index]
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
                    "VectorKeyFrameCollection[{0}]", index));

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
        return Add((VectorKeyFrame)keyFrame);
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
        return Contains((VectorKeyFrame)keyFrame);
    }

    int IList.IndexOf(object keyFrame)
    {
        return IndexOf((VectorKeyFrame)keyFrame);
    }

    void IList.Insert(int index, object keyFrame)
    {
        Insert(index, (VectorKeyFrame)keyFrame);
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
        Remove((VectorKeyFrame)keyFrame);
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
        set => this[index] = (VectorKeyFrame)value;
    }


    public new VectorKeyFrameCollection Clone()
    {
        return (VectorKeyFrameCollection)base.Clone();
    }

    protected override Freezable CreateInstanceCore()
    {
        return new VectorKeyFrameCollection();
    }

    protected override void CloneCore(Freezable sourceFreezable)
    {
        var sourceCollection = (VectorKeyFrameCollection)sourceFreezable;
        base.CloneCore(sourceFreezable);

        var count = sourceCollection._keyFrames.Count;

        _keyFrames = new List<VectorKeyFrame>(count);

        for (var i = 0; i < count; i++)
        {
            var keyFrame = (VectorKeyFrame)sourceCollection._keyFrames[i].Clone();
            _keyFrames.Add(keyFrame);
            OnFreezablePropertyChanged(null, keyFrame);
        }
    }


    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        var sourceCollection = (VectorKeyFrameCollection)sourceFreezable;
        base.CloneCurrentValueCore(sourceFreezable);

        var count = sourceCollection._keyFrames.Count;

        _keyFrames = new List<VectorKeyFrame>(count);

        for (var i = 0; i < count; i++)
        {
            var keyFrame = (VectorKeyFrame)sourceCollection._keyFrames[i].CloneCurrentValue();
            _keyFrames.Add(keyFrame);
            OnFreezablePropertyChanged(null, keyFrame);
        }
    }


    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceCollection = (VectorKeyFrameCollection)sourceFreezable;
        base.GetAsFrozenCore(sourceFreezable);

        var count = sourceCollection._keyFrames.Count;

        _keyFrames = new List<VectorKeyFrame>(count);

        for (var i = 0; i < count; i++)
        {
            var keyFrame = (VectorKeyFrame)sourceCollection._keyFrames[i].GetAsFrozen();
            _keyFrames.Add(keyFrame);
            OnFreezablePropertyChanged(null, keyFrame);
        }
    }


    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        var sourceCollection = (VectorKeyFrameCollection)sourceFreezable;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);

        var count = sourceCollection._keyFrames.Count;

        _keyFrames = new List<VectorKeyFrame>(count);

        for (var i = 0; i < count; i++)
        {
            var keyFrame = (VectorKeyFrame)sourceCollection._keyFrames[i].GetCurrentValueAsFrozen();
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

    public void CopyTo(VectorKeyFrame[] array, int index)
    {
        ReadPreamble();

        _keyFrames.CopyTo(array, index);
    }

    public int Add(VectorKeyFrame keyFrame)
    {
        ArgumentNullException.ThrowIfNull(keyFrame);

        WritePreamble();

        OnFreezablePropertyChanged(null, keyFrame);
        _keyFrames.Add(keyFrame);

        WritePostscript();

        return _keyFrames.Count - 1;
    }

    public bool Contains(VectorKeyFrame keyFrame)
    {
        ReadPreamble();

        return _keyFrames.Contains(keyFrame);
    }

    public int IndexOf(VectorKeyFrame keyFrame)
    {
        ReadPreamble();

        return _keyFrames.IndexOf(keyFrame);
    }

    public void Insert(int index, VectorKeyFrame keyFrame)
    {
        ArgumentNullException.ThrowIfNull(keyFrame);

        WritePreamble();

        OnFreezablePropertyChanged(null, keyFrame);
        _keyFrames.Insert(index, keyFrame);

        WritePostscript();
    }

    public void Remove(VectorKeyFrame keyFrame)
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