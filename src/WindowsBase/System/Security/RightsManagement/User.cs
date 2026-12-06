// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using MS.Internal;
using MS.Internal.Security.RightsManagement;

namespace System.Security.RightsManagement;

public class ContentUser
{
    private const string WindowsAuthProvider = "WindowsAuthProvider";
    private const string PassportAuthProvider = "PassportAuthProvider";

    private const string OwnerUserName = "Owner";

    private const string AnyoneUserName = "Anyone";

    internal static readonly ContentUserComparer _contentUserComparer = new();
    private static ContentUser _ownerUser;
    private static ContentUser _anyoneUser;

    private bool hashCalcIsDone; // flag that indicates the value in hasValue is already calculated and usable
    private int hashValue;

    public ContentUser(string name, AuthenticationType authenticationType)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (name.Trim().Length == 0) throw new ArgumentOutOfRangeException(nameof(name));

        if (authenticationType is not AuthenticationType.Windows and
            not AuthenticationType.Passport and
            not AuthenticationType.WindowsPassport and
            not AuthenticationType.Internal)
            throw new ArgumentOutOfRangeException(nameof(authenticationType));

        // We only support Anyone for the internal mode at the moment
        if (authenticationType == AuthenticationType.Internal)
            if (!CompareToAnyone(name) && !CompareToOwner(name))
                // we only support Anyone as internal user 
                throw new ArgumentOutOfRangeException(nameof(name));

        Name = name;
        AuthenticationType = authenticationType;
    }

    public AuthenticationType AuthenticationType { get; }

    public string Name { get; }

    public static ContentUser AnyoneUser
    {
        get
        {
            _anyoneUser ??= new ContentUser(AnyoneUserName, AuthenticationType.Internal);
            return _anyoneUser;
        }
    }

    public static ContentUser OwnerUser
    {
        get
        {
            _ownerUser ??= new ContentUser(OwnerUserName, AuthenticationType.Internal);
            return _ownerUser;
        }
    }

    internal string AuthenticationProviderType
    {
        get
        {
            if (AuthenticationType == AuthenticationType.Windows) return WindowsAuthProvider;

            if (AuthenticationType == AuthenticationType.Passport) return PassportAuthProvider;

            Invariant.Assert(false,
                "AuthenticationProviderType can only be queried for Windows or Passport authentication");
            return null;
        }
    }

    public bool IsAuthenticated()
    {
        // we can only have activated Windows or Passport users 
        // undefined authentication type can only be used for building a UnsignedPublishLicense  
        if (AuthenticationType is not AuthenticationType.Windows and
            not AuthenticationType.Passport)
            return false;

        // User specific client session to check it's status 
        using ClientSession userClientSession = new(this);
        return userClientSession.IsMachineActivated() &&
               userClientSession.IsUserActivated();
    }

    public override bool Equals(object obj)
    {
        if (obj == null)
            return false; // Standard behavior.

        if (GetType() != obj.GetType())
            return false; // Different type.

        var userObj = (ContentUser)obj;

        return string.Equals(Name, userObj.Name, StringComparison.OrdinalIgnoreCase)
               &&
               AuthenticationType.Equals(userObj.AuthenticationType);
    }

    public override int GetHashCode()
    {
        if (!hashCalcIsDone)
        {
            hashValue = (Name.ToUpperInvariant() + AuthenticationType).GetHashCode();
            hashCalcIsDone = true;
        }

        return hashValue;
    }

    internal bool GenericEquals(ContentUser userObj)
    {
        // this checks for null argument
        if (userObj == null) return false;

        return string.Equals(Name, userObj.Name, StringComparison.OrdinalIgnoreCase)
               &&
               AuthenticationType.Equals(userObj.AuthenticationType);
    }

    internal static bool CompareToAnyone(string name)
    {
        return string.Equals(AnyoneUserName, name, StringComparison.OrdinalIgnoreCase);
    }

    internal static bool CompareToOwner(string name)
    {
        return string.Equals(OwnerUserName, name, StringComparison.OrdinalIgnoreCase);
    }

    internal sealed class ContentUserComparer : IEqualityComparer<ContentUser>
    {
        bool IEqualityComparer<ContentUser>.Equals(ContentUser user1, ContentUser user2)
        {
            Invariant.Assert(user1 != null, "user1 should not be null");
            return user1.GenericEquals(user2);
        }

        int IEqualityComparer<ContentUser>.GetHashCode(ContentUser user)
        {
            Invariant.Assert(user != null, "user should not be null");
            return user.GetHashCode();
        }
    }
}