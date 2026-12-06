// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

namespace System.Xaml;

public class AttachableMemberIdentifier : IEquatable<AttachableMemberIdentifier>
{
    public AttachableMemberIdentifier(Type declaringType, string memberName)
    {
        this.DeclaringType = declaringType;
        this.MemberName = memberName;
    }

    public string MemberName { get; }

    public Type DeclaringType { get; }

    public bool Equals(AttachableMemberIdentifier other)
    {
        if (other is null) return false;

        return DeclaringType == other.DeclaringType && MemberName == other.MemberName;
    }

    public static bool operator !=(AttachableMemberIdentifier left, AttachableMemberIdentifier right)
    {
        return !(left == right);
    }

    public static bool operator ==(AttachableMemberIdentifier left, AttachableMemberIdentifier right)
    {
        if (left is null) return right is null;

        return left.Equals(right);
    }

    public override bool Equals(object obj)
    {
        return Equals(obj as AttachableMemberIdentifier);
    }

    public override int GetHashCode()
    {
        var a = DeclaringType is null ? 0 : DeclaringType.GetHashCode();
        var b = MemberName is null ? 0 : MemberName.GetHashCode();
        return ((a << 5) + a) ^ b;
    }

    public override string ToString()
    {
        if (DeclaringType is null) return MemberName;

        return $"{DeclaringType}.{MemberName}";
    }
}