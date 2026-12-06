// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: DefaultValueFactory for StrokeCollection
//


using System.Windows;
using System.Windows.Ink;

namespace MS.Internal.Ink;

internal class StrokeCollectionDefaultValueFactory : DefaultValueFactory
{
    internal override object DefaultValue => new StrokeCollection();

    internal override object CreateDefaultValue(DependencyObject owner, DependencyProperty property)
    {
        Debug.Assert(property.PropertyType == typeof(StrokeCollection),
            $"The DependencyProperty {property} has to be type of StrokeCollection.");

        // Instantiate our default value instance.
        StrokeCollection defaultValue = new();

        // Add event handlers for tracking the changes on the default value instance.
        StrokeCollectionDefaultPromoter promoter = new(owner, property);

        defaultValue.StrokesChanged +=
            promoter.OnStrokeCollectionChanged;
        defaultValue.PropertyDataChanged +=
            promoter.OnStrokeCollectionChanged;

        return defaultValue;
    }

    private class StrokeCollectionDefaultPromoter
    {
        private readonly DependencyProperty _dependencyProperty;

        private readonly DependencyObject _owner;

        internal StrokeCollectionDefaultPromoter(DependencyObject owner, DependencyProperty property)
        {
            _owner = owner;
            _dependencyProperty = property;
        }

        internal void OnStrokeCollectionChanged<TEventArgs>(object sender, TEventArgs e)
        {
            var value = (StrokeCollection)sender;

            // The current instance will be promoted to the local value other than the default value.
            // Then we could just remove our handlers to stop tracking.
            value.StrokesChanged -= OnStrokeCollectionChanged<StrokeCollectionChangedEventArgs>;
            value.PropertyDataChanged -= OnStrokeCollectionChanged<PropertyDataChangedEventArgs>;

            //
            // We only promote the value when there is no local value set yet.
            if (_owner.ReadLocalValue(_dependencyProperty) == DependencyProperty.UnsetValue)
                // Promote the instance to the local value.
                _owner.SetValue(_dependencyProperty, value);

            // Remove this value from the DefaultValue cache so we stop
            // handing it out as the default value now that it has changed.
            var metadata = _dependencyProperty.GetMetadata(_owner.DependencyObjectType);
            metadata.ClearCachedDefaultValue(_owner, _dependencyProperty);
        }
    }
}