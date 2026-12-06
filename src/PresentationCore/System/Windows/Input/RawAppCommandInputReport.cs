// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

internal class RawAppCommandInputReport : InputReport
{
    internal RawAppCommandInputReport(
        PresentationSource inputSource,
        InputMode mode,
        int timestamp,
        int appCommand,
        InputType device,
        InputType inputType) : base(inputSource, inputType, mode, timestamp)
    {
        AppCommand = appCommand;
        Device = device;
    }

    internal int AppCommand { get; }

    internal InputType Device { get; }
}