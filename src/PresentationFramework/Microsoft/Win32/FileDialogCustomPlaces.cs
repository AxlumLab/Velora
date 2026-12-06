// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.Win32;

// Guids defined here are copied from the KnownFolders.h file, part of the Windows SDK.
// Not all folders in that header will work for FileDialogs.  The WPF implementation limits the list to locations that have a physical backing,
// e.g. not ControlPanel, Computer, etc.  The real file dialogs work at a higher level of abstraction (shell namespaces instead of the file system)
//than the WPF wrapper.
//
// static properties in this class are guaranteed to be thread safe.
// static properties in this class are not guaranteed to have reference equality when retrieved on multiple calls.
public static class FileDialogCustomPlaces
{
    // Computer is always present in the Custom Places list.
    // It's not backed by a physical location, though, so we wouldn't support it if it was specified.
    //public static FileDialogCustomPlace Computer
    //{
    //    get { return new FileDialogCustomPlace(new Guid("0AC0837C-BBF8-452A-850D-79D08E667CA7")); }
    //}

    public static FileDialogCustomPlace RoamingApplicationData => new(new Guid("3EB685DB-65F9-4CF6-A03A-E3EF65729F3D"));

    public static FileDialogCustomPlace LocalApplicationData => new(new Guid("F1B32785-6FBA-4FCF-9D55-7B8E7F157091"));

    public static FileDialogCustomPlace Cookies => new(new Guid("2B0F765D-C0E9-4171-908E-08A611B84FF6"));

    public static FileDialogCustomPlace Contacts => new(new Guid("56784854-C6CB-462b-8169-88E350ACB882"));

    public static FileDialogCustomPlace Favorites => new(new Guid("1777F761-68AD-4D8A-87BD-30B759FA33DD"));

    public static FileDialogCustomPlace Programs => new(new Guid("A77F5D77-2E2B-44C3-A6A2-ABA601054A51"));

    public static FileDialogCustomPlace Music => new(new Guid("4BD8D571-6D19-48D3-BE97-422220080E43"));

    public static FileDialogCustomPlace Pictures => new(new Guid("33E28130-4E1E-4676-835A-98395C3BC3BB"));

    public static FileDialogCustomPlace SendTo => new(new Guid("8983036C-27C0-404B-8F08-102D10DCFD74"));

    public static FileDialogCustomPlace StartMenu => new(new Guid("625B53C3-AB48-4EC1-BA1F-A1EF4146FC19"));

    public static FileDialogCustomPlace Startup => new(new Guid("B97D20BB-F46A-4C97-BA10-5E3608430854"));

    public static FileDialogCustomPlace System => new(new Guid("1AC14E77-02E7-4E5D-B744-2EB1AE5198B7"));

    public static FileDialogCustomPlace Templates => new(new Guid("A63293E8-664E-48DB-A079-DF759E0509F7"));

    public static FileDialogCustomPlace Desktop => new(new Guid("B4BFCC3A-DB2C-424C-B029-7FE99A87C641"));

    public static FileDialogCustomPlace Documents => new(new Guid("FDD39AD0-238F-46AF-ADB4-6C85480369C7"));

    public static FileDialogCustomPlace ProgramFiles => new(new Guid("905E63B6-C1BF-494E-B29C-65B732D3D21A"));

    public static FileDialogCustomPlace ProgramFilesCommon => new(new Guid("F7F1ED05-9F6D-47A2-AAAE-29D317C6F066"));
}