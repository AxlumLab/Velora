// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description: BamlLocalizabilityResolver class
//

namespace System.Windows.Markup.Localizer;

public abstract class BamlLocalizabilityResolver
{
    public abstract ElementLocalizability GetElementLocalizability(
        string assembly,
        string className
    );


    public abstract LocalizabilityAttribute GetPropertyLocalizability(
        string assembly,
        string className,
        string property
    );

    public abstract string ResolveFormattingTagToClass(
        string formattingTag
    );

    public abstract string ResolveAssemblyFromClass(
        string className
    );
}

public class ElementLocalizability
{
    public ElementLocalizability()
    {
    }

    public ElementLocalizability(string formattingTag, LocalizabilityAttribute attribute)
    {
        FormattingTag = formattingTag;
        Attribute = attribute;
    }

    public string FormattingTag { get; set; }

    public LocalizabilityAttribute Attribute { get; set; }
}