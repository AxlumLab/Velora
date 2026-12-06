// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines DisplayMemberTemplateSelector class.
//

using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace MS.Internal.Data;

// Selects template appropriate for CLR/XML item in order to
// display string property at DisplayMemberPath on the item.
internal sealed class DisplayMemberTemplateSelector : DataTemplateSelector
{
    private readonly string _displayMemberPath;
    private readonly string _stringFormat;
    private DataTemplate _clrNodeContentTemplate;
    private DataTemplate _xmlNodeContentTemplate;

    public DisplayMemberTemplateSelector(string displayMemberPath, string stringFormat)
    {
        Debug.Assert(!(string.IsNullOrEmpty(displayMemberPath) && string.IsNullOrEmpty(stringFormat)));
        _displayMemberPath = displayMemberPath;
        _stringFormat = stringFormat;
    }

    public override DataTemplate SelectTemplate(object item, DependencyObject container)
    {
        if (SystemXmlHelper.IsXmlNode(item))
        {
            if (_xmlNodeContentTemplate == null)
            {
                _xmlNodeContentTemplate = new DataTemplate();
                var text = ContentPresenter.CreateTextBlockFactory();
                Binding binding = new()
                {
                    XPath = _displayMemberPath,
                    StringFormat = _stringFormat
                };
                text.SetBinding(TextBlock.TextProperty, binding);
                _xmlNodeContentTemplate.VisualTree = text;
                _xmlNodeContentTemplate.Seal();
            }

            return _xmlNodeContentTemplate;
        }

        if (_clrNodeContentTemplate == null)
        {
            _clrNodeContentTemplate = new DataTemplate();
            var text = ContentPresenter.CreateTextBlockFactory();
            Binding binding = new()
            {
                Path = new PropertyPath(_displayMemberPath),
                StringFormat = _stringFormat
            };
            text.SetBinding(TextBlock.TextProperty, binding);
            _clrNodeContentTemplate.VisualTree = text;
            _clrNodeContentTemplate.Seal();
        }

        return _clrNodeContentTemplate;
    }
}