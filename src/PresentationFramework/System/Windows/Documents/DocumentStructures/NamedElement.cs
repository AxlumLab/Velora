// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Windows.Markup;

[assembly: XmlnsDefinition(
    "http://schemas.microsoft.com/xps/2005/06/documentstructure",
    "System.Windows.Documents.DocumentStructures")]

namespace System.Windows.Documents.DocumentStructures;

public class BlockElement
{
    internal FixedElement.ElementType _elementType;
    internal FixedElement.ElementType ElementType => _elementType;
}

public class StoryBreak : BlockElement
{
}

public class NamedElement : BlockElement
{
    public string NameReference { get; set; }
}