// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//  Contents:  BamlLocalizableResource class, part of Baml Localization API
// 

namespace System.Windows.Markup.Localizer;

public class BamlLocalizableResource
{
    private LocalizationFlags _flags;

    public BamlLocalizableResource() : this(
        null,
        null,
        LocalizationCategory.None,
        true,
        true
    )
    {
    }

    public BamlLocalizableResource(
        string content,
        string comments,
        LocalizationCategory category,
        bool modifiable,
        bool readable
    )
    {
        Content = content;
        Comments = comments;
        Category = category;
        Modifiable = modifiable;
        Readable = readable;
    }

    internal BamlLocalizableResource(BamlLocalizableResource other)
    {
        Debug.Assert(other != null);
        Content = other.Content;
        Comments = other.Comments;
        _flags = other._flags;
        Category = other.Category;
    }


    public string Content { get; set; }

    public string Comments { get; set; }

    public bool Modifiable
    {
        get => (_flags & LocalizationFlags.Modifiable) > 0;

        set
        {
            if (value)
                _flags |= LocalizationFlags.Modifiable;
            else
                _flags &= ~LocalizationFlags.Modifiable;
        }
    }

    public bool Readable
    {
        get => (_flags & LocalizationFlags.Readable) > 0;

        set
        {
            if (value)
                _flags |= LocalizationFlags.Readable;
            else
                _flags &= ~LocalizationFlags.Readable;
        }
    }

    public LocalizationCategory Category { get; set; }

    public override bool Equals(object other)
    {
        if (other is not BamlLocalizableResource otherResource)
            return false;

        return Content == otherResource.Content
               && Comments == otherResource.Comments
               && _flags == otherResource._flags
               && Category == otherResource.Category;
    }

    public override int GetHashCode()
    {
        return (Content == null ? 0 : Content.GetHashCode())
               ^ (Comments == null ? 0 : Comments.GetHashCode())
               ^ (int)_flags
               ^ (int)Category;
    }


    [Flags]
    private enum LocalizationFlags : byte
    {
        Readable = 1,
        Modifiable = 2
    }
}