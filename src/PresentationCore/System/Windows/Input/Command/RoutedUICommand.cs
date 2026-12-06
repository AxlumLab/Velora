// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.ComponentModel;
using MS.Internal.PresentationCore;
// for TypeConverter

namespace System.Windows.Input;

[TypeConverter("System.Windows.Input.CommandConverter, PresentationFramework, Version=" + BuildInfo.WCP_VERSION +
               ", Culture=neutral, PublicKeyToken=" + BuildInfo.WCP_PUBLIC_KEY_TOKEN + ", Custom=null")]
public class RoutedUICommand : RoutedCommand
{
    private string _text;

    public RoutedUICommand()
    {
        _text = string.Empty;
    }

    public RoutedUICommand(string text, string name, Type ownerType)
        : this(text, name, ownerType, null)
    {
    }

    public RoutedUICommand(string text, string name, Type ownerType, InputGestureCollection inputGestures)
        : base(name, ownerType, inputGestures)
    {
        ArgumentNullException.ThrowIfNull(text);
        _text = text;
    }

    internal RoutedUICommand(string name, Type ownerType, byte commandId) : base(name, ownerType, commandId)
    {
    }

    public string Text
    {
        get
        {
            _text ??= GetText();
            return _text;
        }
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _text = value;
        }
    }

    private string GetText()
    {
        if (OwnerType == typeof(ApplicationCommands)) return ApplicationCommands.GetUIText(CommandId);

        if (OwnerType == typeof(NavigationCommands)) return NavigationCommands.GetUIText(CommandId);

        if (OwnerType == typeof(MediaCommands)) return MediaCommands.GetUIText(CommandId);

        if (OwnerType == typeof(ComponentCommands)) return ComponentCommands.GetUIText(CommandId);
        return null;
    }
}