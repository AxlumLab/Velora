// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Globalization;

namespace System.Windows.Input;

public class TabletDeviceCollection : ICollection, IEnumerable
{
    private static TabletDeviceCollection _emptyTabletDeviceCollection;

    public TabletDevice this[int index]
    {
        get
        {
            if (index >= Count || index < 0)
                throw new ArgumentException(
                    SR.Format(SR.Stylus_IndexOutOfRange, index.ToString(CultureInfo.InvariantCulture)), nameof(index));

            return TabletDevices[index];
        }
    }


    internal List<TabletDevice> TabletDevices { get; set; } = new();

    internal static TabletDeviceCollection EmptyTabletDeviceCollection
    {
        get
        {
            _emptyTabletDeviceCollection ??= new TabletDeviceCollection();

            return _emptyTabletDeviceCollection;
        }
    }


    public int Count
    {
        get
        {
            ObjectDisposedException.ThrowIf(TabletDevices == null, typeof(TabletDeviceCollection));

            return TabletDevices.Count;
        }
    }

    void ICollection.CopyTo(Array array, int index)
    {
        Array.Copy(TabletDevices.ToArray(), 0, array, index, Count);
    }

    public object SyncRoot => this;

    public bool IsSynchronized => false;


    IEnumerator IEnumerable.GetEnumerator()
    {
        return TabletDevices.GetEnumerator();
    }

    internal T As<T>()
        where T : TabletDeviceCollection
    {
        return this as T;
    }

    public void CopyTo(TabletDevice[] array, int index)
    {
        TabletDevices.CopyTo(array, index);
    }
}