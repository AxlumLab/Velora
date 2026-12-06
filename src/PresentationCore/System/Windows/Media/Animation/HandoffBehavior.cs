// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Media.Animation;

public enum HandoffBehavior
{
    SnapshotAndReplace,

    Compose
}

internal static class HandoffBehaviorEnum
{
    // FxCop doesn't like people using Enum.IsDefined for enum validation
    //    http://fxcop/CostlyCallAlternatives/EnumIsDefined.html
    //
    // We have this to have the validation code alongside the enum
    //  definition.  (Rather than spread throughtout the codebase causing
    //  maintenance headaches in the future.)
    internal static bool IsDefined(HandoffBehavior handoffBehavior)
    {
        if (handoffBehavior is < HandoffBehavior.SnapshotAndReplace or
            > HandoffBehavior.Compose)
            return false;

        return true;
    }
}