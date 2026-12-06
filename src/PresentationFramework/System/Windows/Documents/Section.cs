// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
// Description: Section element. 
//

using System.ComponentModel;
using System.Windows.Markup;

// ContentProperty

namespace System.Windows.Documents;

[ContentProperty("Blocks")]
public class Section : Block
{
    internal const string HasTrailingParagraphBreakOnPastePropertyName = "HasTrailingParagraphBreakOnPaste";


    private bool _ignoreTrailingParagraphBreakOnPaste;


    public Section()
    {
    }

    public Section(Block block)
    {
        ArgumentNullException.ThrowIfNull(block);

        Blocks.Add(block);
    }


    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [DefaultValue(true)]
    public bool HasTrailingParagraphBreakOnPaste
    {
        get => !_ignoreTrailingParagraphBreakOnPaste;
        set => _ignoreTrailingParagraphBreakOnPaste = !value;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public BlockCollection Blocks => new(this, /*isOwnerParent*/true);


    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeBlocks(XamlDesignerSerializationManager manager)
    {
        return manager != null && manager.XmlWriter == null;
    }
}