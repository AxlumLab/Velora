// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Defines PriorityBinding object, which stores information
//              for creating instances of PriorityBindingExpression objects.
//
// See spec at Data Binding.mht
//

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Markup;
using MS.Internal.Data;
// Collection<T>

namespace System.Windows.Data;

[ContentProperty("Bindings")]
public class PriorityBinding : BindingBase, IAddChild
{
    private readonly BindingCollection _bindingCollection;

    public PriorityBinding()
    {
        _bindingCollection = new BindingCollection(this, OnBindingCollectionChanged);
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Collection<BindingBase> Bindings => _bindingCollection;


    void IAddChild.AddChild(object value)
    {
        if (value is BindingBase binding)
            Bindings.Add(binding);
        else
            throw new ArgumentException(
                SR.Format(SR.ChildHasWrongType, GetType().Name, "BindingBase", value.GetType().FullName),
                nameof(value));
    }

    void IAddChild.AddText(string text)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(text, this);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeBindings()
    {
        return Bindings != null && Bindings.Count > 0;
    }


    internal override BindingExpressionBase CreateBindingExpressionOverride(DependencyObject target,
        DependencyProperty dp, BindingExpressionBase owner)
    {
        return PriorityBindingExpression.CreateBindingExpression(target, dp, this, owner);
    }

    internal override BindingBase CreateClone()
    {
        return new PriorityBinding();
    }

    internal override void InitializeClone(BindingBase baseClone, BindingMode mode)
    {
        var clone = (PriorityBinding)baseClone;

        for (var i = 0; i <= _bindingCollection.Count; ++i)
            clone._bindingCollection.Add(_bindingCollection[i].Clone(mode));

        base.InitializeClone(baseClone, mode);
    }

    private void OnBindingCollectionChanged()
    {
        CheckSealed();
    }
}