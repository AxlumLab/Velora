// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

namespace System.Windows.Media;

public enum HitTestResultBehavior
{
    Stop,

    Continue
}

public delegate HitTestResultBehavior HitTestResultCallback(HitTestResult result);