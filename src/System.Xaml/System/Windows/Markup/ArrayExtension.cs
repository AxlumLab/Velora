// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.Collections;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

[TypeForwardedFrom("PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35")]
[ContentProperty("Items")]
[MarkupExtensionReturnType(typeof(Array))]
public class ArrayExtension : MarkupExtension
{
    private readonly ArrayList _arrayList = new();

    public ArrayExtension()
    {
    }

    public ArrayExtension(Type arrayType)
    {
        Type = arrayType ?? throw new ArgumentNullException(nameof(arrayType));
    }

    public ArrayExtension(Array elements)
    {
        ArgumentNullException.ThrowIfNull(elements);

        _arrayList.AddRange(elements);
        Type = elements.GetType().GetElementType();
    }

    [ConstructorArgument("type")] public Type Type { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public IList Items => _arrayList;

    public void AddChild(object value)
    {
        _arrayList.Add(value);
    }

    public void AddText(string text)
    {
        AddChild(text);
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (Type is null) throw new InvalidOperationException(SR.MarkupExtensionArrayType);

        try
        {
            return _arrayList.ToArray(Type);
        }
        catch (InvalidCastException)
        {
            // If an element was added to the ArrayExtension that does not agree with the
            // ArrayType, then an InvalidCastException will occur.
            // Generate a more meaningful error for this case.
            throw new InvalidOperationException(SR.Format(SR.MarkupExtensionArrayBadType, Type.Name));
        }
    }
}