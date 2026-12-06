// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections;
using System.Windows.Markup;

[assembly: XmlnsDefinition(
    "http://schemas.microsoft.com/xps/2005/06/documentstructure",
    "System.Windows.Documents.DocumentStructures")]

namespace System.Windows.Documents.DocumentStructures;

[ContentProperty("StoryFragmentList")]
public class StoryFragments : IAddChild, IEnumerable<StoryFragment>, IEnumerable
{
    public StoryFragments()
    {
        StoryFragmentList = new List<StoryFragment>();
    }

    internal List<StoryFragment> StoryFragmentList { get; }

    void IAddChild.AddChild(object value)
    {
        //
        // Only the StoryFragment type are accepted. 
        //
        if (value is StoryFragment)
        {
            StoryFragmentList.Add((StoryFragment)value);
            return;
        }

        throw new ArgumentException(SR.Format(SR.UnexpectedParameterType, value.GetType(), typeof(StoryFragment)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
    }

    IEnumerator<StoryFragment> IEnumerable<StoryFragment>.GetEnumerator()
    {
        throw new NotSupportedException();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<StoryFragment>)this).GetEnumerator();
    }

    public void Add(StoryFragment storyFragment)
    {
        ArgumentNullException.ThrowIfNull(storyFragment);

        ((IAddChild)this).AddChild(storyFragment);
    }
}

[ContentProperty("BlockElementList")]
public class StoryFragment : IAddChild, IEnumerable<BlockElement>, IEnumerable
{
    public StoryFragment()
    {
        BlockElementList = new List<BlockElement>();
    }

    public string StoryName { get; set; }

    public string FragmentName { get; set; }

    public string FragmentType { get; set; }

    internal List<BlockElement> BlockElementList { get; }

    void IAddChild.AddChild(object value)
    {
        //
        // Only the following type are accepted. 
        // Section|Paragraph|Inline(Bold|Italic|Underline)|Floater|Figure|List
        // |Table|StoryBreak
        //
        if (value is SectionStructure or ParagraphStructure or FigureStructure
            or ListStructure or TableStructure or StoryBreak)
        {
            BlockElementList.Add((BlockElement)value);
            return;
        }

        throw new ArgumentException(SR.Format(SR.DocumentStructureUnexpectedParameterType6, value.GetType(),
                typeof(SectionStructure), typeof(ParagraphStructure), typeof(FigureStructure), typeof(ListStructure),
                typeof(TableStructure), typeof(StoryBreak)),
            nameof(value));
    }

    void IAddChild.AddText(string text)
    {
    }

    IEnumerator<BlockElement> IEnumerable<BlockElement>.GetEnumerator()
    {
        throw new NotSupportedException();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<BlockElement>)this).GetEnumerator();
    }

    public void Add(BlockElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        ((IAddChild)this).AddChild(element);
    }
}