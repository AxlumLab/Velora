// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
//
// Description: ListParaClient is responsible for handling display
//              related data of list paragraphs.
//


using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.PtsHost.UnsafeNativeMethods;
using MS.Internal.Text;

namespace MS.Internal.PtsHost;

internal sealed class ListParaClient : ContainerParaClient
{
    internal ListParaClient(ListParagraph paragraph) : base(paragraph)
    {
    }

    internal override void ValidateVisual(PTS.FSKUPDATE fskupdInherited)
    {
        // Query paragraph details
        PTS.Validate(PTS.FsQuerySubtrackDetails(PtsContext.Context, _paraHandle, out var subtrackDetails));

        // Draw border and background info.
        var mbp = MbpInfo.FromElement(Paragraph.Element, Paragraph.StructuralCache.TextFormatterHost.PixelsPerDip);
        if (ThisFlowDirection != PageFlowDirection) mbp.MirrorBP();

        var fswdir =
            PTS.FlowDirectionToFswdir(
                (FlowDirection)Paragraph.Element.GetValue(FrameworkElement.FlowDirectionProperty));

        var backgroundBrush = (Brush)Paragraph.Element.GetValue(TextElement.BackgroundProperty);

        // This textProperties object is eventually used in creation of LineProperties, which leads to creation of a TextMarkerSource. TextMarkerSource relies on PixelsPerDip
        // from TextProperties, therefore it must be set here properly.
        TextProperties textProperties = new(Paragraph.Element, StaticTextPointer.Null, false /* inline objects */,
            false /* get background */,
            Paragraph.StructuralCache.TextFormatterHost.PixelsPerDip);

        // There might be possibility to get empty sub-track, skip the sub-track in such case.
        if (subtrackDetails.cParas != 0)
        {
            PtsHelper.ParaListFromSubtrack(PtsContext, _paraHandle, ref subtrackDetails, out var arrayParaDesc);

            using (var ctx = _visual.RenderOpen())
            {
                _visual.DrawBackgroundAndBorderIntoContext(ctx, backgroundBrush, mbp.BorderBrush, mbp.Border,
                    _rect.FromTextDpi(), IsFirstChunk, IsLastChunk);

                // Get list of paragraphs
                ListMarkerLine listMarkerLine = new(Paragraph.StructuralCache.TextFormatterHost, this);
                var indexFirstParaInSubtrack = 0;

                for (var index = 0; index < subtrackDetails.cParas; index++)
                {
                    var list = Paragraph.Element as List;

                    var listItemParaClient =
                        PtsContext.HandleToObject(arrayParaDesc[index].pfsparaclient) as BaseParaClient;
                    PTS.ValidateHandle(listItemParaClient);

                    if (index == 0)
                        indexFirstParaInSubtrack =
                            list.GetListItemIndex(listItemParaClient.Paragraph.Element as ListItem);

                    if (listItemParaClient.IsFirstChunk)
                    {
                        var dvBaseline = listItemParaClient.GetFirstTextLineBaseline();

                        if (PageFlowDirection != ThisFlowDirection)
                            ctx.PushTransform(new MatrixTransform(-1.0, 0.0, 0.0, 1.0,
                                TextDpi.FromTextDpi(2 * listItemParaClient.Rect.u + listItemParaClient.Rect.du), 0.0));

                        int adjustedIndex;
                        if (int.MaxValue - index < indexFirstParaInSubtrack)
                            adjustedIndex = int.MaxValue;
                        else
                            adjustedIndex = indexFirstParaInSubtrack + index;
                        LineProperties lineProps = new(Paragraph.Element, Paragraph.StructuralCache.FormattingOwner,
                            textProperties, new MarkerProperties(list, adjustedIndex));
                        listMarkerLine.FormatAndDrawVisual(ctx, lineProps, listItemParaClient.Rect.u, dvBaseline);

                        if (PageFlowDirection != ThisFlowDirection) ctx.Pop();
                    }
                }


                listMarkerLine.Dispose();
            }

            // Render list of paragraphs
            PtsHelper.UpdateParaListVisuals(PtsContext, _visual.Children, fskupdInherited, arrayParaDesc);
        }
        else
        {
            _visual.Children.Clear();
        }
    }
}