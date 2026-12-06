// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media;
// for XmlLanguage

/*++
    Description:
        A semantic container that contains all the first-level containers on the page
--*/

namespace System.Windows.Documents;

internal sealed class FixedSOMPage : FixedSOMContainer
{
    private CultureInfo _cultureInfo;


    internal override FixedElement.ElementType[] ElementTypes => [FixedElement.ElementType.Section];

    internal List<FixedNode> MarkupOrder { get; set; }

    internal CultureInfo CultureInfo
    {
        set => _cultureInfo = value;
    }
#if DEBUG
    public override void Render(DrawingContext dc, string label, DrawDebugVisual debugVisuals)
    {
        switch (debugVisuals)
        {
            case DrawDebugVisual.None:
            case DrawDebugVisual.Glyphs: //Handled in FixedPage
                //Nothing to do
                break;
            default:
                var groupIndex = 0;
                var boxIndex = 0;
                for (var i = 0; i < _semanticBoxes.Count; i++)
                    if (_semanticBoxes[i] is FixedSOMGroup group)
                    {
                        if (debugVisuals == DrawDebugVisual.Groups)
                        {
                            group.Render(dc, groupIndex.ToString(), debugVisuals);
                            groupIndex++;
                        }

                        var groupBoxes = group.SemanticBoxes;
                        for (var j = 0; j < groupBoxes.Count; j++)
                        {
                            groupBoxes[j].Render(dc, boxIndex.ToString(), debugVisuals);
                            boxIndex++;
                        }
                    }
                    else
                    {
                        _semanticBoxes[i].Render(dc, boxIndex.ToString(), debugVisuals);
                        boxIndex++;
                    }

                break;
        }
    }
#endif

    public void AddFixedBlock(FixedSOMFixedBlock fixedBlock)
    {
        Add(fixedBlock);
    }

    public void AddTable(FixedSOMTable table)
    {
        Add(table);
    }

    public override void SetRTFProperties(FixedElement element)
    {
        if (_cultureInfo != null)
            element.SetValue(FrameworkContentElement.LanguageProperty,
                XmlLanguage.GetLanguage(_cultureInfo.IetfLanguageTag));
    }
}