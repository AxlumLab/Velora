// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++



    Abstract:
        This is an decleration of the interfacess defining methods needed for Adding DocumentStructure and StoryFragments


--*/
namespace System.Windows.Xps.Packaging
{
    public interface IDocumentStructureProvider
    {
    #region Public methods
        XpsStructure
        AddDocumentStructure(
            );

    #endregion Public methods
    }

    public interface IStoryFragmentProvider
    {
    #region Public methods
        XpsStructure
        AddStoryFragment(
            );

    #endregion Public methods
    }
}
