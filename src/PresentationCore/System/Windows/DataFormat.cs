// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Private.Windows.Ole;

namespace System.Windows;

public sealed class DataFormat : IDataFormat<DataFormat>
{
    public DataFormat(string name, int id)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (name.Length == 0) throw new ArgumentException(SR.DataObject_EmptyFormatNotAllowed);

        Name = name;
        Id = id;
    }

    public string Name { get; }

    public int Id { get; }

    static DataFormat IDataFormat<DataFormat>.Create(string name, int id)
    {
        return new DataFormat(name, id);
    }
}