// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Security.RightsManagement;

public class ContentGrant
{
    public ContentGrant(ContentUser user, ContentRight right)
        : this(user, right, DateTime.MinValue, DateTime.MaxValue)
    {
    }

    public ContentGrant(ContentUser user, ContentRight right, DateTime validFrom, DateTime validUntil)
    {
        // Add validation here 

        ArgumentNullException.ThrowIfNull(user);

        if (right is not ContentRight.View and
            not ContentRight.Edit and
            not ContentRight.Print and
            not ContentRight.Extract and
            not ContentRight.ObjectModel and
            not ContentRight.Owner and
            not ContentRight.ViewRightsData and
            not ContentRight.Forward and
            not ContentRight.Reply and
            not ContentRight.ReplyAll and
            not ContentRight.Sign and
            not ContentRight.DocumentEdit and
            not ContentRight.Export)
            throw new ArgumentOutOfRangeException(nameof(right));

        ArgumentOutOfRangeException.ThrowIfGreaterThan(validFrom, validUntil);

        User = user;
        Right = right;

        ValidFrom = validFrom;
        ValidUntil = validUntil;
    }


    public ContentUser User { get; }

    public ContentRight Right { get; }

    public DateTime ValidFrom { get; }

    public DateTime ValidUntil { get; }
}