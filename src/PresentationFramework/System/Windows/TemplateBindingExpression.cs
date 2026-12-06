// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
*  Expression to represent a TemplateBindingExtension during editing of a
*  template.
*
*
\***************************************************************************/

using System.ComponentModel;

namespace System.Windows;

[TypeConverter(typeof(TemplateBindingExpressionConverter))]
public class TemplateBindingExpression : Expression
{
    internal TemplateBindingExpression(TemplateBindingExtension templateBindingExtension)
    {
        TemplateBindingExtension = templateBindingExtension;
    }


    public TemplateBindingExtension TemplateBindingExtension { get; }


    internal override object GetValue(DependencyObject d, DependencyProperty dp)
    {
        return dp.GetDefaultValue(d.DependencyObjectType);
    }
}