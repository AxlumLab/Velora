// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Controls;
using System.Windows.Input;

namespace MS.Internal.Ink;

internal interface IStylusEditing
{
    void AddStylusPoints(StylusPointCollection stylusPoints, bool userInitiated);
}

internal abstract class StylusEditingBehavior : EditingBehavior, IStylusEditing
{
    private bool _disableInput; // No need for initializing. The default value is false.


    internal StylusEditingBehavior(EditingCoordinator editingCoordinator, InkCanvas inkCanvas)
        : base(editingCoordinator, inkCanvas)
    {
    }


    void IStylusEditing.AddStylusPoints(StylusPointCollection stylusPoints, bool userInitiated)
    {
        EditingCoordinator.DebugCheckActiveBehavior(this);

        // Don't process if SwitchToMode is called during the mid-stroke.
        if (_disableInput) return;

        if (!EditingCoordinator.UserIsEditing)
        {
            EditingCoordinator.UserIsEditing = true;
            StylusInputBegin(stylusPoints, userInitiated);
        }
        else
        {
            StylusInputContinue(stylusPoints, userInitiated);
        }
    }


    internal void SwitchToMode(InkCanvasEditingMode mode)
    {
        // 
        // The dispather frames can be entered. If one calls InkCanvas.Select/Paste from a dispather frame
        // during the user editing, this method will be called. But before the method is processed completely,
        // the user input could kick in AddStylusPoints. So EditingCoordinator.UserIsEditing flag may be messed up.
        // Now we use _disableInput to disable the input during changing the mode in mid-stroke. 
        _disableInput = true;
        try
        {
            OnSwitchToMode(mode);
        }
        finally
        {
            _disableInput = false;
        }
    }


    protected abstract void OnSwitchToMode(InkCanvasEditingMode mode);

    protected override void OnActivate()
    {
    }

    protected override void OnDeactivate()
    {
    }

    protected sealed override void OnCommit(bool commit)
    {
        // Make sure that user is still editing
        if (EditingCoordinator.UserIsEditing)
        {
            EditingCoordinator.UserIsEditing = false;

            // The follow code raises variety editing events.
            // The out-side code could throw exception in the their handlers. We use try/finally block to protect our status.
            StylusInputEnd(commit);
        }
        else
        {
            // If user isn't editing, we should still call the derive class.
            // So the dynamic behavior like LSB can be self deactivated when it has been commited.
            OnCommitWithoutStylusInput(commit);
        }
    }

    protected virtual void StylusInputBegin(StylusPointCollection stylusPoints, bool userInitiated)
    {
        //defer to derived classes
    }

    protected virtual void StylusInputContinue(StylusPointCollection stylusPoints, bool userInitiated)
    {
        //defer to derived classes
    }

    protected virtual void StylusInputEnd(bool commit)
    {
        //defer to derived classes
    }

    protected virtual void OnCommitWithoutStylusInput(bool commit)
    {
        //defer to derived classes
    }
}