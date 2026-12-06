// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;

namespace System.Windows.Input;

public class StylusPointDescription
{
    internal const int RequiredCountOfProperties = 3;
    internal const int RequiredXIndex = 0;
    internal const int RequiredYIndex = 1;
    internal const int RequiredPressureIndex = 2;
    internal const int MaximumButtonCount = 31;

    private readonly StylusPointPropertyInfo[] _stylusPointPropertyInfos;

    public StylusPointDescription()
    {
        //implement the default packet description
        _stylusPointPropertyInfos =
        [
            StylusPointPropertyInfoDefaults.X,
            StylusPointPropertyInfoDefaults.Y,
            StylusPointPropertyInfoDefaults.NormalPressure
        ];
    }

    public StylusPointDescription(IEnumerable<StylusPointPropertyInfo> stylusPointPropertyInfos)
    {
        ArgumentNullException.ThrowIfNull(stylusPointPropertyInfos);
        List<StylusPointPropertyInfo> infos =
            new(stylusPointPropertyInfos);

        if (infos.Count < RequiredCountOfProperties ||
            infos[RequiredXIndex].Id != StylusPointPropertyIds.X ||
            infos[RequiredYIndex].Id != StylusPointPropertyIds.Y ||
            infos[RequiredPressureIndex].Id != StylusPointPropertyIds.NormalPressure)
            throw new ArgumentException(SR.InvalidStylusPointDescription, nameof(stylusPointPropertyInfos));

        //
        // look for duplicates, validate that buttons are last
        //
        List<Guid> seenIds = new();
        seenIds.Add(StylusPointPropertyIds.X);
        seenIds.Add(StylusPointPropertyIds.Y);
        seenIds.Add(StylusPointPropertyIds.NormalPressure);

        var buttonCount = 0;
        for (var x = RequiredCountOfProperties; x < infos.Count; x++)
        {
            if (seenIds.Contains(infos[x].Id))
                throw new ArgumentException(SR.InvalidStylusPointDescriptionDuplicatesFound,
                    nameof(stylusPointPropertyInfos));
            if (infos[x].IsButton)
            {
                buttonCount++;
            }
            else
            {
                //this is not a button, make sure we haven't seen one before
                if (buttonCount > 0)
                    throw new ArgumentException(SR.InvalidStylusPointDescriptionButtonsMustBeLast,
                        nameof(stylusPointPropertyInfos));
            }

            seenIds.Add(infos[x].Id);
        }

        if (buttonCount > MaximumButtonCount)
            throw new ArgumentException(SR.InvalidStylusPointDescriptionTooManyButtons,
                nameof(stylusPointPropertyInfos));

        ButtonCount = buttonCount;
        _stylusPointPropertyInfos = [.. infos];
    }

    internal StylusPointDescription(IEnumerable<StylusPointPropertyInfo> stylusPointPropertyInfos,
        int originalPressureIndex)
        : this(stylusPointPropertyInfos)
    {
        OriginalPressureIndex = originalPressureIndex;
    }

    public int PropertyCount => _stylusPointPropertyInfos.Length;

    internal int ButtonCount { get; }

    internal bool ContainsTruePressure => OriginalPressureIndex != -1;

    internal int OriginalPressureIndex { get; } = RequiredPressureIndex;

    public bool HasProperty(StylusPointProperty stylusPointProperty)
    {
        ArgumentNullException.ThrowIfNull(stylusPointProperty);

        var index = IndexOf(stylusPointProperty.Id);
        if (-1 == index) return false;
        return true;
    }

    public StylusPointPropertyInfo GetPropertyInfo(StylusPointProperty stylusPointProperty)
    {
        ArgumentNullException.ThrowIfNull(stylusPointProperty);
        return GetPropertyInfo(stylusPointProperty.Id);
    }

    internal StylusPointPropertyInfo GetPropertyInfo(Guid guid)
    {
        var index = IndexOf(guid);
        if (-1 == index)
            //we didn't find it
            throw new ArgumentException("stylusPointProperty");
        return _stylusPointPropertyInfos[index];
    }

    internal int GetPropertyIndex(Guid guid)
    {
        return IndexOf(guid);
    }

    public ReadOnlyCollection<StylusPointPropertyInfo> GetStylusPointProperties()
    {
        return new ReadOnlyCollection<StylusPointPropertyInfo>(_stylusPointPropertyInfos);
    }

    internal Guid[] GetStylusPointPropertyIds()
    {
        var ret = new Guid[_stylusPointPropertyInfos.Length];
        for (var x = 0; x < ret.Length; x++) ret[x] = _stylusPointPropertyInfos[x].Id;
        return ret;
    }

    internal int GetInputArrayLengthPerPoint()
    {
        var buttonLength = ButtonCount > 0 ? 1 : 0;
        var propertyLength = _stylusPointPropertyInfos.Length - ButtonCount + buttonLength;
        if (!ContainsTruePressure) propertyLength--;
        return propertyLength;
    }

    internal int GetExpectedAdditionalDataCount()
    {
        var buttonLength = ButtonCount > 0 ? 1 : 0;
        var expectedLength = _stylusPointPropertyInfos.Length - ButtonCount + buttonLength - 3 /*x, y, p*/;
        return expectedLength;
    }

    internal int GetOutputArrayLengthPerPoint()
    {
        var length = GetInputArrayLengthPerPoint();
        if (!ContainsTruePressure) length++;
        return length;
    }

    internal int GetButtonBitPosition(StylusPointProperty buttonProperty)
    {
        if (!buttonProperty.IsButton) throw new InvalidOperationException();
        var buttonIndex = 0;
        for (var x = _stylusPointPropertyInfos.Length - ButtonCount; //start of the buttons
             x < _stylusPointPropertyInfos.Length;
             x++)
        {
            if (_stylusPointPropertyInfos[x].Id == buttonProperty.Id) return buttonIndex;
            if (_stylusPointPropertyInfos[x].IsButton)
                // we're in the buttons, but this isn't the right one,
                // bump the button index and keep looking
                buttonIndex++;
        }

        return -1;
    }

    public static bool AreCompatible(StylusPointDescription stylusPointDescription1,
        StylusPointDescription stylusPointDescription2)
    {
        if (stylusPointDescription1 == null || stylusPointDescription2 == null)
            throw new ArgumentNullException("stylusPointDescription");

        // if a StylusPointDescription is not null, then _stylusPointPropertyInfos is not null.
        //
        // ignore X, Y, Pressure - they are guaranteed to be the first3 members
        //
        Debug.Assert(stylusPointDescription1._stylusPointPropertyInfos.Length >= RequiredCountOfProperties &&
                     stylusPointDescription1._stylusPointPropertyInfos[0].Id == StylusPointPropertyIds.X &&
                     stylusPointDescription1._stylusPointPropertyInfos[1].Id == StylusPointPropertyIds.Y &&
                     stylusPointDescription1._stylusPointPropertyInfos[2].Id == StylusPointPropertyIds.NormalPressure);

        Debug.Assert(stylusPointDescription2._stylusPointPropertyInfos.Length >= RequiredCountOfProperties &&
                     stylusPointDescription2._stylusPointPropertyInfos[0].Id == StylusPointPropertyIds.X &&
                     stylusPointDescription2._stylusPointPropertyInfos[1].Id == StylusPointPropertyIds.Y &&
                     stylusPointDescription2._stylusPointPropertyInfos[2].Id == StylusPointPropertyIds.NormalPressure);

        if (stylusPointDescription1._stylusPointPropertyInfos.Length !=
            stylusPointDescription2._stylusPointPropertyInfos.Length) return false;
        for (var x = RequiredCountOfProperties; x < stylusPointDescription1._stylusPointPropertyInfos.Length; x++)
            if (!StylusPointPropertyInfo.AreCompatible(stylusPointDescription1._stylusPointPropertyInfos[x],
                    stylusPointDescription2._stylusPointPropertyInfos[x]))
                return false;

        return true;
    }

    public static StylusPointDescription GetCommonDescription(StylusPointDescription stylusPointDescription,
        StylusPointDescription stylusPointDescriptionPreserveInfo)
    {
        ArgumentNullException.ThrowIfNull(stylusPointDescription);
        ArgumentNullException.ThrowIfNull(stylusPointDescriptionPreserveInfo);


        // if a StylusPointDescription is not null, then _stylusPointPropertyInfos is not null.
        //
        // ignore X, Y, Pressure - they are guaranteed to be the first3 members
        //
        Debug.Assert(stylusPointDescription._stylusPointPropertyInfos.Length >= 3 &&
                     stylusPointDescription._stylusPointPropertyInfos[0].Id == StylusPointPropertyIds.X &&
                     stylusPointDescription._stylusPointPropertyInfos[1].Id == StylusPointPropertyIds.Y &&
                     stylusPointDescription._stylusPointPropertyInfos[2].Id == StylusPointPropertyIds.NormalPressure);

        Debug.Assert(stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos.Length >= 3 &&
                     stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[0].Id == StylusPointPropertyIds.X &&
                     stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[1].Id == StylusPointPropertyIds.Y &&
                     stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[2].Id ==
                     StylusPointPropertyIds.NormalPressure);


        //add x, y, p
        List<StylusPointPropertyInfo> commonProperties = new();
        commonProperties.Add(stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[0]);
        commonProperties.Add(stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[1]);
        commonProperties.Add(stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[2]);

        //add common properties
        for (var x = RequiredCountOfProperties; x < stylusPointDescription._stylusPointPropertyInfos.Length; x++)
        for (var y = RequiredCountOfProperties;
             y < stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos.Length;
             y++)
            if (StylusPointPropertyInfo.AreCompatible(stylusPointDescription._stylusPointPropertyInfos[x],
                    stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[y]))
                commonProperties.Add(stylusPointDescriptionPreserveInfo._stylusPointPropertyInfos[y]);

        return new StylusPointDescription(commonProperties);
    }

    public bool IsSubsetOf(StylusPointDescription stylusPointDescriptionSuperset)
    {
        ArgumentNullException.ThrowIfNull(stylusPointDescriptionSuperset);
        if (stylusPointDescriptionSuperset._stylusPointPropertyInfos.Length <
            _stylusPointPropertyInfos.Length) return false;
        //
        // iterate through our local properties and make sure that the 
        // superset contains them
        //
        for (var x = 0; x < _stylusPointPropertyInfos.Length; x++)
        {
            var id = _stylusPointPropertyInfos[x].Id;
            if (-1 == stylusPointDescriptionSuperset.IndexOf(id)) return false;
        }

        return true;
    }

    private int IndexOf(Guid propertyId)
    {
        for (var x = 0; x < _stylusPointPropertyInfos.Length; x++)
            if (_stylusPointPropertyInfos[x].Id == propertyId)
                return x;

        return -1;
    }
}