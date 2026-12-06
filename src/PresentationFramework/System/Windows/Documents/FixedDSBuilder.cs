// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Windows.Controls;
using System.Windows.Documents.DocumentStructures;
using System.Windows.Markup;
using System.Windows.Shapes;

//
// Description:
//      FixedTextBuilder contains heuristics to map fixed document elements
//      into stream of flow text
//

namespace System.Windows.Documents;

internal sealed class FixedDSBuilder
{
    private readonly FixedPage _fixedPage;
    private readonly Dictionary<string, NameHashFixedNode> _nameHashTable;

    private List<FixedNode> _fixedNodes;
    private FixedTextBuilder.FlowModelBuilder _flowBuilder;
    private BitArray _visitedArray;


    public FixedDSBuilder(FixedPage fp, StoryFragments sf)
    {
        _nameHashTable = new Dictionary<string, NameHashFixedNode>();
        _fixedPage = fp;
        StoryFragments = sf;
    }

    public StoryFragments StoryFragments { get; }

    public void BuildNameHashTable(string Name, UIElement e, int indexToFixedNodes)
    {
        if (!_nameHashTable.ContainsKey(Name))
            _nameHashTable.Add(Name,
                new NameHashFixedNode(e, indexToFixedNodes));
    }

    public void ConstructFlowNodes(FixedTextBuilder.FlowModelBuilder flowBuilder, List<FixedNode> fixedNodes)
    {
        //
        // Initialize some variables inside this class.
        //
        _fixedNodes = fixedNodes;
        _visitedArray = new BitArray(fixedNodes.Count);
        _flowBuilder = flowBuilder;

        var StoryFragmentList = StoryFragments.StoryFragmentList;
        foreach (var storyFragme in StoryFragmentList)
        {
            var blockElementList = storyFragme.BlockElementList;
            foreach (var be in blockElementList) _CreateFlowNodes(be);
        }

        //
        // After all the document structure referenced elements, we will go over
        // the FixedNodes again to take out all the un-referenced elements and put 
        // them in the end of the story. 
        //
        // Add the start node in the flow array.
        //
        _flowBuilder.AddStartNode(FixedElement.ElementType.Paragraph);

        for (var i = 0; i < _visitedArray.Count; i++)
            if (!_visitedArray[i])
                AddFixedNodeInFlow(i, null);

        _flowBuilder.AddEndNode();

        //Add any undiscovered hyperlinks at the end of the page
        _flowBuilder.AddLeftoverHyperlinks();
    }

    private void AddFixedNodeInFlow(int index, UIElement e)
    {
        if (_visitedArray[index])
            // this has already been added to the document structure
            // Debug.Fail("An element is referenced in the document structure multiple times");
            return; // ignore this reference
        var fn = _fixedNodes[index];

        e ??= _fixedPage.GetElement(fn) as UIElement;

        _visitedArray[index] = true;

        var somElement = FixedSOMElement.CreateFixedSOMElement(_fixedPage, e, fn, -1, -1);
        if (somElement != null) _flowBuilder.AddElement(somElement);
    }

    private void _CreateFlowNodes(BlockElement be)
    {
        //
        // Break, NamedElement and SemanticBasicElement all derived from BlockElement.
        // Break element is ignored for now.
        //
        if (be is NamedElement ne)
        {
            //
            // That is the NamedElement, it might use namedReference or HierachyReference, 
            // we need to construct FixedSOMElement list from this named element.
            //
            ConstructSomElement(ne);
        }
        else
        {
            if (be is SemanticBasicElement sbe)
            {
                //
                // Add the start node in the flow array.
                //
                _flowBuilder.AddStartNode(be.ElementType);

                //Set the culture info on this node
                var language = (XmlLanguage)_fixedPage.GetValue(FrameworkElement.LanguageProperty);
                _flowBuilder.FixedElement.SetValue(FixedElement.LanguageProperty, language);

                SpecialProcessing(sbe);
                //
                // Enumerate all the childeren under this element.
                //
                var blockElementList = sbe.BlockElementList;
                foreach (var bElement in blockElementList) _CreateFlowNodes(bElement);

                //
                // Add the end node in the flow array.
                //
                _flowBuilder.AddEndNode();
            }
        }
    }

    private void AddChildofFixedNodeinFlow(int[] childIndex, NamedElement ne)
    {
        // Create a fake FixedNode to help binary search.
        var fn = FixedNode.Create(_fixedNodes[0].Page, childIndex);
        // Launch the binary search to find the matching FixedNode 
        var index = _fixedNodes.BinarySearch(fn);

        if (index >= 0)
        {
            int startIndex;
            // Search backward for the first Node in this scope
            for (startIndex = index - 1; startIndex >= 0; startIndex--)
            {
                fn = _fixedNodes[startIndex];
                if (fn.ComparetoIndex(childIndex) != 0) break;
            }

            // Search forward to add all the nodes in order.
            for (var i = startIndex + 1; i < _fixedNodes.Count; i++)
            {
                fn = _fixedNodes[i];
                if (fn.ComparetoIndex(childIndex) == 0)
                    AddFixedNodeInFlow(i, null);
                else break;
            }
        }
    }

    private void SpecialProcessing(SemanticBasicElement sbe)
    {
        if (sbe is ListItemStructure listItem && listItem.Marker != null)
            if (_nameHashTable.TryGetValue(listItem.Marker, out var fen))
                _visitedArray[fen.index] = true;
    }

    private void ConstructSomElement(NamedElement ne)
    {
        if (_nameHashTable.TryGetValue(ne.NameReference, out var fen))
        {
            if (fen.uiElement is Glyphs or Path or
                Image)
            {
                // Elements that can't have childrent
                AddFixedNodeInFlow(fen.index, fen.uiElement);
            }
            else
            {
                if (fen.uiElement is Canvas)
                {
                    // We need to find all the fixed nodes inside the scope of 
                    // this grouping element, add all of them in the arraylist.
                    var childIndex = _fixedPage._CreateChildIndex(fen.uiElement);

                    AddChildofFixedNodeinFlow(childIndex, ne);
                }
            }
        }
    }

    private class NameHashFixedNode
    {
        internal readonly int index;
        internal readonly UIElement uiElement;

        internal NameHashFixedNode(UIElement e, int i)
        {
            uiElement = e;
            index = i;
        }
    }
}