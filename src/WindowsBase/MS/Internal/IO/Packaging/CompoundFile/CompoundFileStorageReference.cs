// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace MS.Internal.IO.Packaging.CompoundFile;

internal class CompoundFileStorageReference : CompoundFileReference, IComparable
{
    // this can never be null - use String.Empty
    private string _fullName; // whack-path

    public CompoundFileStorageReference(string fullName)
    {
        SetFullName(fullName);
    }

    public override string FullName => _fullName;


    int IComparable.CompareTo(object o)
    {
        if (o == null)
            return 1; // Standard behavior.

        // different type?
        if (o.GetType() != GetType())
            throw new ArgumentException(
                SR.CanNotCompareDiffTypes);

        // Note that because of the GetType() checking above, the casting must be valid.
        var r = (CompoundFileStorageReference)o;
        return string.CompareOrdinal(_fullName.ToUpperInvariant(), r._fullName.ToUpperInvariant());
    }

    public override bool Equals(object o)
    {
        if (o == null)
            return false; // Standard behavior.

        // support subclassing - our subclasses can call us and do any additive work themselves
        if (o.GetType() != GetType())
            return false;

        // Note that because of the GetType() checking above, the casting must be valid.
        var r = (CompoundFileStorageReference)o;
        return string.Equals(_fullName, r._fullName, StringComparison.OrdinalIgnoreCase);
    }

    public override int GetHashCode()
    {
        return _fullName.GetHashCode();
    }

    private void SetFullName(string fullName)
    {
        if (fullName == null || fullName.Length == 0)
        {
            _fullName = string.Empty;
        }
        else
        {
            // fail on leading path separator to match functionality across the board
            // Although we need to do ToUpperInvariant before we do string comparison, in this case
            //  it is not necessary since PathSeparatorAsString is a path symbol
            if (fullName.StartsWith(ContainerUtilities.PathSeparatorAsString, StringComparison.Ordinal))
                throw new ArgumentException(
                    SR.DelimiterLeading, nameof(fullName));

            _fullName = fullName;

            // ensure that the string is a legal whack-path
            var strings = ContainerUtilities.ConvertBackSlashPathToStringArrayPath(_fullName);
            if (strings.Length == 0)
                throw new ArgumentException(
                    SR.CompoundFilePathNullEmpty, nameof(fullName));
        }
    }
}