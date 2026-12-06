// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;

namespace System.Windows.Markup;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Method)]
public sealed class DesignerSerializationOptionsAttribute : Attribute
{
    public DesignerSerializationOptionsAttribute(DesignerSerializationOptions designerSerializationOptions)
    {
        if (DesignerSerializationOptions.SerializeAsAttribute == designerSerializationOptions)
            DesignerSerializationOptions = designerSerializationOptions;
        else
            throw new InvalidEnumArgumentException(SR.Format(SR.Enum_Invalid, "DesignerSerializationOptions"));
    }


    public DesignerSerializationOptions DesignerSerializationOptions { get; }
}