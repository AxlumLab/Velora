// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Markup;

[EditorBrowsable(EditorBrowsableState.Never)]
[Browsable(false)]
public class ServiceProviders : IServiceProvider
{
    private readonly Dictionary<Type, object> _objDict = new();

    public object GetService(Type serviceType)
    {
        if (_objDict.ContainsKey(serviceType)) return _objDict[serviceType];

        return null;
    }

    public void AddService(Type serviceType, object service)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        ArgumentNullException.ThrowIfNull(service);

        if (!_objDict.ContainsKey(serviceType))
            _objDict.Add(serviceType, service);
        else if (_objDict[serviceType] != service)
            throw new ArgumentException(SR.ServiceTypeAlreadyAdded, nameof(serviceType));
    }
}