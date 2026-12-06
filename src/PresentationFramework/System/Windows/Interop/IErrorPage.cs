// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Threading;

namespace System.Windows.Interop;

public interface IErrorPage
{
    Uri DeploymentPath { get; set; }

    string ErrorTitle { get; set; }

    string ErrorText { get; set; }

    bool ErrorFlag { get; set; }

    string LogFilePath { get; set; }

    Uri SupportUri { get; set; }

    DispatcherOperationCallback RefreshCallback { get; set; }

    DispatcherOperationCallback GetWinFxCallback { get; set; }
}