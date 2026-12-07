// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
// An implementation of the 'Chain of Responsibility' from Design Patterns

using System.Collections.Generic;

namespace MS.Internal.Documents.Application
{
internal class ChainOfResponsiblity<T,S> where T : IChainOfResponsibiltyNode<S>
{
    #region Constructors
    //--------------------------------------------------------------------------
    // Constructors
    //--------------------------------------------------------------------------

    internal ChainOfResponsiblity(
        params T[] members)
    {
        _members = new List<T>(members);
    }
    #endregion Constructors

    #region Internal Methods
    //--------------------------------------------------------------------------
    // Internal Methods
    //--------------------------------------------------------------------------

    internal bool Dispatch(ChainOfResponsiblity<T, S>.Action action, S subject)
    {
        bool handled = false;

        foreach (T member in _members)
        {
            if (member.IsResponsible(subject))
            {
                Trace.SafeWrite(
                    Trace.File,
                    "Dispatching {0} to {1} using {2}.",
                    action.Method.Name,
                    member.GetType().Name,
                    subject.GetType().Name);

                handled = action(member, subject);
                if (handled)
                {
                    Trace.SafeWrite(
                        Trace.File,
                       "Finished {0} by {1} with {2}.",
                        action.Method.Name,
                        member.GetType().Name,
                        subject.GetType().Name);
                    break;
                }
            }
        }
        return handled;
    }
    #endregion Internal Methods

    #region Internal Delegates
    //--------------------------------------------------------------------------
    // Internal Delegates
    //--------------------------------------------------------------------------

    internal delegate bool Action(T member, S subject);
    #endregion Internal Delegates

    #region Private Fields
    //--------------------------------------------------------------------------
    // Private Fields
    //--------------------------------------------------------------------------

    private List<T> _members;
    #endregion Private Fields
}
}
