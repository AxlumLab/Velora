// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;

namespace MS.Internal.TextFormatting;

internal sealed class ThousandthOfEmRealDoubles : IList<double>
{
    // Default scaling is 1/1000 emsize.         
    private const double ToThousandthOfEm = 1000.0;
    private const double ToReal = 1.0 / ToThousandthOfEm;

    // To achieve precsion of no less than 1/2000 of an inch, font Em size must be no greater than 48. 
    // i.e. 48px is 1/2 inch. 1000th of Em size at 48px is 1/2000 inch.
    private const double CutOffEmSize = 48;
    private readonly double _emSize; // em size to scaled with
    private double[] _doubleList; // fall-back double list, is null for most cases

    private short[] _shortList; // scaled short values

    internal ThousandthOfEmRealDoubles(
        double emSize,
        int capacity
    )
    {
        Debug.Assert(capacity >= 0);
        _emSize = emSize;
        InitArrays(capacity);
    }

    internal ThousandthOfEmRealDoubles(
        double emSize,
        IList<double> realValues
    )
    {
        Debug.Assert(realValues != null);
        _emSize = emSize;
        InitArrays(realValues.Count);

        // do the setting
        for (var i = 0; i < Count; i++) this[i] = realValues[i];
    }

    public int Count
    {
        get
        {
            if (_shortList != null) return _shortList.Length;

            return _doubleList.Length;
        }
    }

    public bool IsReadOnly => false;

    public double this[int index]
    {
        get
        {
            // Let underlying array do boundary check
            if (_shortList != null) return ThousandthOfEmToReal(_shortList[index]);

            return _doubleList[index];
        }

        set
        {
            // Let underlying array do boundary check
            if (_shortList != null)
            {
                if (RealToThousandthOfEm(value, out var sValue))
                {
                    _shortList[index] = sValue;
                }
                else
                {
                    // The input double can't be scaled. We will 
                    // fall back to use double[] now                        
                    _doubleList = new double[_shortList.Length];
                    for (var i = 0; i < _shortList.Length; i++) _doubleList[i] = ThousandthOfEmToReal(_shortList[i]);

                    _doubleList[index] = value; // set the current value
                    _shortList = null; // deprecate the short array from now on
                }
            }
            else
            {
                _doubleList[index] = value; // we are using double array 
            }
        }
    }

    public int IndexOf(double item)
    {
        // linear search 
        for (var i = 0; i < Count; i++)
            if (this[i] == item)
                return i;

        return -1;
    }

    public void Clear()
    {
        // zero the stored values
        if (_shortList != null)
            for (var i = 0; i < _shortList.Length; i++)
                _shortList[i] = 0;
        else
            for (var i = 0; i < _doubleList.Length; i++)
                _doubleList[i] = 0;
    }

    public bool Contains(double item)
    {
        return IndexOf(item) >= 0;
    }

    public void CopyTo(double[] array, int arrayIndex)
    {
        // parameter validations
        ArgumentNullException.ThrowIfNull(array);

        if (array.Rank != 1)
            throw new ArgumentException(
                SR.Collection_CopyTo_ArrayCannotBeMultidimensional,
                nameof(array));

        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);

        if (arrayIndex >= array.Length)
            throw new ArgumentException(
                SR.Format(
                    SR.Collection_CopyTo_IndexGreaterThanOrEqualToArrayLength,
                    "arrayIndex",
                    "array"),
                nameof(arrayIndex));

        if (array.Length - Count - arrayIndex < 0)
            throw new ArgumentException(
                SR.Format(
                    SR.Collection_CopyTo_NumberOfElementsExceedsArrayLength,
                    "arrayIndex",
                    "array"));


        // do the copying here
        for (var i = 0; i < Count; i++) array[arrayIndex + i] = this[i];
    }

    public IEnumerator<double> GetEnumerator()
    {
        for (var i = 0; i < Count; i++) yield return this[i];
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return this.GetEnumerator();
    }


    public void Add(double value)
    {
        // not supported, same as double[] 
        throw new NotSupportedException(SR.CollectionIsFixedSize);
    }

    public void Insert(int index, double item)
    {
        // not supported, same as double[] 
        throw new NotSupportedException(SR.CollectionIsFixedSize);
    }

    public bool Remove(double item)
    {
        // not supported, same as double[]             
        throw new NotSupportedException(SR.CollectionIsFixedSize);
    }

    public void RemoveAt(int index)
    {
        // not supported, same as double[]             
        throw new NotSupportedException(SR.CollectionIsFixedSize);
    }

    private void InitArrays(int capacity)
    {
        if (_emSize > CutOffEmSize)
            // use double storage when emsize is too big
            _doubleList = new double[capacity];
        else
            // store value as scaled short.
            _shortList = new short[capacity];
    }

    private bool RealToThousandthOfEm(double value, out short thousandthOfEm)
    {
        var scaled = value / _emSize * ToThousandthOfEm;

        if (scaled is > short.MaxValue or < short.MinValue)
        {
            // value too big to fit into a short
            thousandthOfEm = 0;
            return false;
        }

        // round to nearest short
        thousandthOfEm = (short)Math.Round(scaled);
        return true;
    }

    private double ThousandthOfEmToReal(short thousandthOfEm)
    {
        return thousandthOfEm * ToReal * _emSize;
    }
}