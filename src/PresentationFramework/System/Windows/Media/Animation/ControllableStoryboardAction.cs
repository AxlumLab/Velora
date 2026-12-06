// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/***************************************************************************\
*
*
* This object includes a named Storyboard references.  When triggered, the
*  name is resolved and passed to a derived class method to perform the
*  actual action.
*
*
\***************************************************************************/

using System.ComponentModel;
using System.Windows.Markup;
// DefaultValueAttribute

// INameScope

namespace System.Windows.Media.Animation;

public abstract class ControllableStoryboardAction : TriggerAction
{
    private string _beginStoryboardName;

    internal ControllableStoryboardAction()
    {
    }

    [DefaultValue(null)]
    public string BeginStoryboardName
    {
        get => _beginStoryboardName;
        set
        {
            if (IsSealed)
                throw new InvalidOperationException(SR.Format(SR.CannotChangeAfterSealed,
                    "ControllableStoryboardAction"));

            // Null is allowed to wipe out existing name - as long as another
            //  valid name is set before Invoke time.
            _beginStoryboardName = value;
        }
    }

    internal sealed override void Invoke(FrameworkElement fe, FrameworkContentElement fce, Style targetStyle,
        FrameworkTemplate frameworkTemplate, long layer)
    {
        Debug.Assert(fe != null || fce != null,
            "Caller of internal function failed to verify that we have a FE or FCE - we have neither.");
        Debug.Assert(targetStyle != null || frameworkTemplate != null,
            "This function expects to be called when the associated action is inside a Style/Template.  But it was not given a reference to anything.");

        INameScope nameScope = null;
        if (targetStyle != null)
        {
            nameScope = targetStyle;
        }
        else
        {
            Debug.Assert(frameworkTemplate != null);
            nameScope = frameworkTemplate;
        }

        Invoke(fe, fce, GetStoryboard(fe, fce, nameScope));
    }

    internal sealed override void Invoke(FrameworkElement fe)
    {
        Debug.Assert(fe != null, "Invoke needs an object as starting point");

        Invoke(fe, null, GetStoryboard(fe, null, null));
    }

    internal virtual void Invoke(FrameworkElement containingFE, FrameworkContentElement containingFCE,
        Storyboard storyboard)
    {
    }

    // Find a Storyboard object for this StoryboardAction to act on, using the
    //  given BeginStoryboardName to find a BeginStoryboard instance and use
    //  its Storyboard object reference.
    private Storyboard GetStoryboard(FrameworkElement fe, FrameworkContentElement fce, INameScope nameScope)
    {
        if (BeginStoryboardName == null) throw new InvalidOperationException(SR.Storyboard_BeginStoryboardNameRequired);

        var keyedBeginStoryboard = Storyboard.ResolveBeginStoryboardName(BeginStoryboardName, nameScope, fe, fce);

        var storyboard = keyedBeginStoryboard.Storyboard;

        if (storyboard == null)
            throw new InvalidOperationException(SR.Format(SR.Storyboard_BeginStoryboardNoStoryboard,
                BeginStoryboardName));

        return storyboard;
    }
}