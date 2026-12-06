// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: DefaultValueFactory for DrawingAttributes
//

using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;

namespace MS.Internal.Ink;

internal class DrawingAttributesDefaultValueFactory : DefaultValueFactory
{
    internal override object DefaultValue => new DrawingAttributes();

    internal override object CreateDefaultValue(DependencyObject owner, DependencyProperty property)
    {
        // Instantiate our default value instance.
        DrawingAttributes defaultValue = new();

        // Add event handlers for tracking the changes on the default value instance.
        DrawingAttributesDefaultPromoter promoter = new((InkCanvas)owner);

        defaultValue.AttributeChanged += promoter.OnDrawingAttributesChanged;
        defaultValue.PropertyDataChanged += promoter.OnDrawingAttributesChanged;

        return defaultValue;
    }

    private class DrawingAttributesDefaultPromoter
    {
        private readonly InkCanvas _owner;

        internal DrawingAttributesDefaultPromoter(InkCanvas owner)
        {
            _owner = owner;
        }

        internal void OnDrawingAttributesChanged(object sender, PropertyDataChangedEventArgs e)
        {
            var value = (DrawingAttributes)sender;

            // The current instance will be promoted to the local value other than the default value.
            // Then we could just remove our handlers to stop tracking.
            value.AttributeChanged -= OnDrawingAttributesChanged;
            value.PropertyDataChanged -= OnDrawingAttributesChanged;

            // 
            // We only promote the value when there is no local value set yet.
            if (_owner.ReadLocalValue(InkCanvas.DefaultDrawingAttributesProperty) == DependencyProperty.UnsetValue)
                // Promote the instance to the local value.
                _owner.SetValue(InkCanvas.DefaultDrawingAttributesProperty, value);

            // Remove this value from the DefaultValue cache so we stop
            // handing it out as the default value now that it has changed.
            var metadata = InkCanvas.DefaultDrawingAttributesProperty.GetMetadata(_owner.DependencyObjectType);
            metadata.ClearCachedDefaultValue(_owner, InkCanvas.DefaultDrawingAttributesProperty);
        }
    }
}