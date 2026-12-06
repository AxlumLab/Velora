// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
// SiteOfOriginContainer is an implementation of the abstract Package class. 
// It contains nontrivial overrides for GetPartCore and Exists.
// Many of the methods on Package are not applicable to loading application 
// resources, so the SiteOfOriginContainer implementations of these methods throw 
// the NotSupportedException.
// 

using System.IO;
using System.IO.Packaging;
using System.Windows.Navigation;

namespace MS.Internal.AppModel;

internal class SiteOfOriginContainer : Package
{
    internal static BooleanSwitch _traceSwitch =
        new("SiteOfOrigin", "SiteOfOriginContainer and SiteOfOriginPart trace messages");


    internal SiteOfOriginContainer() : base(FileAccess.Read)
    {
    }


    internal static Uri SiteOfOrigin
    {
        get
        {
            // Calling FixFileUri because BaseDirectory will be a c:\\ style path
            var siteOfOrigin = BaseUriHelper.FixFileUri(new Uri(AppDomain.CurrentDomain.BaseDirectory));
#if DEBUG
            if (_traceSwitch.Enabled)
                Trace.TraceInformation(
                    DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                    Environment.CurrentManagedThreadId +
                    ": SiteOfOriginContainer: returning site of origin " + siteOfOrigin);
#endif

            return siteOfOrigin;
        }
    }


    // None

    // None


    internal static bool TraceSwitchEnabled
    {
        get => _traceSwitch.Enabled;
        set => _traceSwitch.Enabled = value;
    }


    // None  


    public override bool PartExists(Uri uri)
    {
        return true;
    }


    // None

    // None

    // None


    protected override PackagePart GetPartCore(Uri uri)
    {
#if DEBUG
        if (_traceSwitch.Enabled)
            Trace.TraceInformation(
                DateTime.Now.ToLongTimeString() + " " + DateTime.Now.Millisecond + " " +
                Environment.CurrentManagedThreadId +
                ": SiteOfOriginContainer: Creating SiteOfOriginPart for Uri " + uri);
#endif
        return new SiteOfOriginPart(this, uri);
    }


    protected override PackagePart CreatePartCore(Uri uri, string contentType, CompressionOption compressionOption)
    {
        return null;
    }

    protected override void DeletePartCore(Uri uri)
    {
        throw new NotSupportedException();
    }

    protected override PackagePart[] GetPartsCore()
    {
        throw new NotSupportedException();
    }

    protected override void FlushCore()
    {
        throw new NotSupportedException();
    }
}