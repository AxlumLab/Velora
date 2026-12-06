// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.IO;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using MS.Internal;

namespace System.Windows.Baml2006;

internal class DeferredBinaryDeserializerExtension : MarkupExtension
{
    private readonly bool _canFreeze;
    private readonly int _converterId;
    private readonly IFreezeFreezables _freezer;
    private readonly BinaryReader _reader;
    private readonly Stream _stream;

    public DeferredBinaryDeserializerExtension(IFreezeFreezables freezer, BinaryReader reader, int converterId,
        int dataByteSize)
    {
        _freezer = freezer;
        // We need to evaluate this immediately since ProvideValue may be called much later.
        _canFreeze = freezer.FreezeFreezables;
        var bytes = reader.ReadBytes(dataByteSize);
        _stream = new MemoryStream(bytes);
        _reader = new BinaryReader(_stream);
        _converterId = converterId;
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        _stream.Position = 0;
        return _converterId switch
        {
            Baml2006SchemaContext.KnownTypes.XamlBrushSerializer => SolidColorBrush.DeserializeFrom(_reader,
                new DeferredBinaryDeserializerExtensionContext(serviceProvider, _freezer, _canFreeze)),
            Baml2006SchemaContext.KnownTypes.XamlPathDataSerializer => Parsers.DeserializeStreamGeometry(_reader),
            Baml2006SchemaContext.KnownTypes.XamlPoint3DCollectionSerializer =>
                Point3DCollection.DeserializeFrom(_reader),
            Baml2006SchemaContext.KnownTypes.XamlPointCollectionSerializer => PointCollection.DeserializeFrom(_reader),
            Baml2006SchemaContext.KnownTypes.XamlVector3DCollectionSerializer =>
                Vector3DCollection.DeserializeFrom(_reader),
            _ => throw new NotImplementedException()
        };
    }

    private class DeferredBinaryDeserializerExtensionContext : ITypeDescriptorContext, IFreezeFreezables
    {
        private readonly bool _canFreeze;
        private readonly IFreezeFreezables _freezer;
        private readonly IServiceProvider _serviceProvider;

        public DeferredBinaryDeserializerExtensionContext(IServiceProvider serviceProvider, IFreezeFreezables freezer,
            bool canFreeze)
        {
            _freezer = freezer;
            _canFreeze = canFreeze;
            _serviceProvider = serviceProvider;
        }


        bool IFreezeFreezables.FreezeFreezables => _canFreeze;

        bool IFreezeFreezables.TryFreeze(string value, Freezable freezable)
        {
            return _freezer.TryFreeze(value, freezable);
        }

        Freezable IFreezeFreezables.TryGetFreezable(string value)
        {
            return _freezer.TryGetFreezable(value);
        }

        object IServiceProvider.GetService(Type serviceType)
        {
            if (serviceType == typeof(IFreezeFreezables)) return this;
            return _serviceProvider.GetService(serviceType);
        }

        // ITypeDescriptorContext derives from IServiceProvider.
        void ITypeDescriptorContext.OnComponentChanged()
        {
        }

        bool ITypeDescriptorContext.OnComponentChanging()
        {
            return false;
        }

        IContainer ITypeDescriptorContext.Container => null;

        object ITypeDescriptorContext.Instance => null;

        PropertyDescriptor ITypeDescriptorContext.PropertyDescriptor => null;
    }
}