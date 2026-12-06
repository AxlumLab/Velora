// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;

namespace System.Windows.Input;

public class StylusPointProperty
{
    public StylusPointProperty(Guid identifier, bool isButton)
    {
        Initialize(identifier, isButton);
    }

    protected StylusPointProperty(StylusPointProperty stylusPointProperty)
    {
        ArgumentNullException.ThrowIfNull(stylusPointProperty);
        Initialize(stylusPointProperty.Id, stylusPointProperty.IsButton);
    }

    public Guid Id { get; private set; }

    public bool IsButton { get; private set; }

    private void Initialize(Guid identifier, bool isButton)
    {
        //
        // validate isButton for known guids
        //
        if (StylusPointPropertyIds.IsKnownButton(identifier))
        {
            if (!isButton)
                //error, this is a known button
                throw new ArgumentException(SR.InvalidIsButtonForId, nameof(isButton));
        }
        else
        {
            if (StylusPointPropertyIds.IsKnownId(identifier) && isButton)
                //error, this is a known guid that is NOT a button
                throw new ArgumentException(SR.InvalidIsButtonForId2, nameof(isButton));
        }

        Id = identifier;
        IsButton = isButton;
    }

    public override string ToString()
    {
        return "{Id=" +
               StylusPointPropertyIds.GetStringRepresentation(Id) +
               ", IsButton=" +
               IsButton.ToString(CultureInfo.InvariantCulture) +
               "}";
    }
}