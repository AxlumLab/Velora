// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


//
// Description:
// Base EditingBehavior for InkCanvas
// Features:
//


using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MS.Internal.Ink;

internal abstract class EditingBehavior
{
    private Cursor _cachedCursor;


    internal EditingBehavior(EditingCoordinator editingCoordinator, InkCanvas inkCanvas)
    {
        ArgumentNullException.ThrowIfNull(inkCanvas);
        ArgumentNullException.ThrowIfNull(editingCoordinator);
        InkCanvas = inkCanvas;
        EditingCoordinator = editingCoordinator;
    }


    public Cursor Cursor
    {
        get
        {
            // If the cursor instance hasn't been created or is dirty, we will create a new instance.
            if (_cachedCursor == null || !EditingCoordinator.IsCursorValid(this))
                // Invoke the virtual method to get cursor. Then cache it.
                _cachedCursor = GetCurrentCursor();

            return _cachedCursor;
        }
    }


    protected InkCanvas InkCanvas { get; }

    protected EditingCoordinator EditingCoordinator { get; }


    public void Activate()
    {
        // Debug verification which will never be compiled into release bits.
        EditingCoordinator.DebugCheckActiveBehavior(this);

        // Invoke the virtual OnActivate method.
        OnActivate();
    }

    public void Deactivate()
    {
        // Debug verification which will never be compiled into release bits.
        EditingCoordinator.DebugCheckActiveBehavior(this);

        // Invoke the virtual OnDeactivate method.
        OnDeactivate();
    }

    public void Commit(bool commit)
    {
        // Debug verification which will never be compiled into release bits.
        EditingCoordinator.DebugCheckActiveBehavior(this);

        // Invoke the virtual OnCommit method.
        OnCommit(commit);
    }

    public void UpdateTransform()
    {
        if (!EditingCoordinator.IsTransformValid(this)) OnTransformChanged();
    }


    protected abstract void OnActivate();

    protected abstract void OnDeactivate();

    protected abstract void OnCommit(bool commit);

    protected abstract Cursor GetCurrentCursor();

    protected void SelfDeactivate()
    {
        EditingCoordinator.DeactivateDynamicBehavior();
    }

    protected Matrix GetElementTransformMatrix()
    {
        var layoutTransform = InkCanvas.LayoutTransform;
        var renderTransform = InkCanvas.RenderTransform;
        var xf = layoutTransform.Value;
        xf *= renderTransform.Value;

        return xf;
    }

    protected virtual void OnTransformChanged()
    {
        // Defer to derived.
    }
}