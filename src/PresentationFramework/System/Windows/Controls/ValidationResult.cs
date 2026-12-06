// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: 
//      A ValidationResult is the result of call to ValidationRule.Validate
//
// See specs at Validation.mht
//

namespace System.Windows.Controls;

public class ValidationResult
{
    public ValidationResult(bool isValid, object errorContent)
    {
        IsValid = isValid;
        ErrorContent = errorContent;
    }

    public bool IsValid { get; }

    public object ErrorContent { get; }

    public static ValidationResult ValidResult { get; } = new(true, null);

    public static bool operator ==(ValidationResult left, ValidationResult right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(ValidationResult left, ValidationResult right)
    {
        return !Equals(left, right);
    }

    public override bool Equals(object obj)
    {
        // A cheaper alternative to Object.ReferenceEquals() is used here for better perf
        if (obj == this) return true;

        var vr = obj as ValidationResult;
        if (vr != null) return IsValid == vr.IsValid && ErrorContent == vr.ErrorContent;

        return false;
    }

    public override int GetHashCode()
    {
        return IsValid.GetHashCode() ^ (ErrorContent ?? int.MinValue).GetHashCode();
    }
}