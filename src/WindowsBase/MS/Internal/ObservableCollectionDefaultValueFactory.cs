// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;

namespace MS.Internal;

// <summary>
// ObservableCollectionDefaultValueFactory is a DefaultValueFactory implementation which will
// promote the default value to a local value if the collection is modified.
// </summary>
internal class ObservableCollectionDefaultValueFactory<T> : DefaultValueFactory
{
    private readonly ObservableCollection<T> _default;

    internal ObservableCollectionDefaultValueFactory()
    {
        _default = new ObservableCollection<T>();
    }

    internal override object DefaultValue => _default;

    internal override object CreateDefaultValue(DependencyObject owner, DependencyProperty property)
    {
        Debug.Assert(owner != null && property != null,
            "It is the caller responsibility to ensure that owner and property are non-null.");

        var result = new ObservableCollection<T>();

        // Wire up a ObservableCollectionDefaultPromoter to observe the default value we
        // just created and automatically promote it to local if it is modified.
        // NOTE: We do not holding a reference to this because it should have the same lifetime as
        // the collection.  It will not be immediately GC'ed because it hooks the collections change event.
        new ObservableCollectionDefaultPromoter(owner, property, result);

        return result;
    }

    private class ObservableCollectionDefaultPromoter
    {
        private readonly ObservableCollection<T> _collection;

        private readonly DependencyObject _owner;
        private readonly DependencyProperty _property;

        internal ObservableCollectionDefaultPromoter(DependencyObject owner, DependencyProperty property,
            ObservableCollection<T> collection)
        {
            Debug.Assert(owner != null && property != null,
                "Caller is responsible for ensuring that owner and property are non-null.");
            Debug.Assert(property.GetMetadata(owner.DependencyObjectType).UsingDefaultValueFactory,
                "How did we end up observing a mutable if we were not registered for the factory pattern?");

            // We hang on to the property and owner so we can write the default
            // value back to the local store if it changes.  See also
            // OnDefaultValueChanged.
            _owner = owner;
            _property = property;
            _collection = collection;
            _collection.CollectionChanged += OnDefaultValueChanged;
        }

        internal void OnDefaultValueChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            var metadata = _property.GetMetadata(_owner.DependencyObjectType);

            // Remove this value from the DefaultValue cache so we stop
            // handing it out as the default value now that it has changed.
            metadata.ClearCachedDefaultValue(_owner, _property);

            // If someone else hasn't already written a local value,
            // promote the default value to local.
            if (_owner.ReadLocalValue(_property) == DependencyProperty.UnsetValue)
            {
                // Read-only properties must be set using the Key
                if (_property.ReadOnly)
                    _owner.SetValue(_property.DependencyPropertyKey, _collection);
                else
                    _owner.SetValue(_property, _collection);
            }

            // Unhook the change handler because we're finsihed promoting
            _collection.CollectionChanged -= OnDefaultValueChanged;
        }
    }
}