// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Input;

namespace System.Windows;

public sealed class DragEventArgs : RoutedEventArgs
{
    private readonly Point _dropPoint;
    private readonly DependencyObject _target;
    private DragDropEffects _effects;


    internal DragEventArgs(IDataObject data, DragDropKeyStates dragDropKeyStates, DragDropEffects allowedEffects,
        DependencyObject target, Point point)
    {
        if (!DragDrop.IsValidDragDropKeyStates(dragDropKeyStates)) Debug.Fail("Invalid dragDropKeyStates");

        if (!DragDrop.IsValidDragDropEffects(allowedEffects)) Debug.Fail("Invalid allowedEffects");

        if (target == null) Debug.Fail("Invalid target");

        Data = data;
        KeyStates = dragDropKeyStates;
        AllowedEffects = allowedEffects;
        _target = target;
        _dropPoint = point;
        _effects = allowedEffects;
    }


    public IDataObject Data { get; }

    public DragDropKeyStates KeyStates { get; }

    public DragDropEffects AllowedEffects { get; }

    public DragDropEffects Effects
    {
        get => _effects;

        set
        {
            if (!DragDrop.IsValidDragDropEffects(value))
                throw new ArgumentException(SR.Format(SR.DragDrop_DragDropEffectsInvalid, "value"));

            _effects = value;
        }
    }


    public Point GetPosition(IInputElement relativeTo)
    {
        Point dropPoint;

        ArgumentNullException.ThrowIfNull(relativeTo);

        dropPoint = new Point(0, 0);

        if (_target != null)
            // Translate the drop point from the drop target to the relative element.
            dropPoint = InputElement.TranslatePoint(_dropPoint, _target, (DependencyObject)relativeTo);

        return dropPoint;
    }


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (DragEventHandler)genericHandler;
        handler(genericTarget, this);
    }
}