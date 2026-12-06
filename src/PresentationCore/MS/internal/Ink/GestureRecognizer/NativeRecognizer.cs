// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Description:
//      A wrapper class which interoperates with the unmanaged recognition APIS
//      in mshwgst.dll

using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using MS.Win32;
using MS.Win32.Recognizer;
using UnsafeNativeMethods = MS.Win32.Recognizer.UnsafeNativeMethods;

namespace MS.Internal.Ink.GestureRecognition;

internal sealed class NativeRecognizer : IDisposable
{
    private const string GestureRecognizerPath =
        @"SOFTWARE\MICROSOFT\TPG\SYSTEM RECOGNIZERS\{BED9A940-7D48-48E3-9A68-F4887A5A1B2E}";

    private const string GestureRecognizerFullPath = "HKEY_LOCAL_MACHINE" + @"\" + GestureRecognizerPath;
    private const string GestureRecognizerValueName = "RECOGNIZER DLL";
    private const string GestureRecognizerGuid = "{BED9A940-7D48-48E3-9A68-F4887A5A1B2E}";


    // This constant is an identical value as the one in drivers\tablet\recognition\ink\core\common\inc\gesture\gesturedefs.h
    private const ushort MAX_GESTURE_COUNT = 256;

    // This constant is an identical value as the one in drivers\tablet\include\sdk\recdefs.h
    private const ushort GESTURE_NULL = 0xf000;

    // This constant is an identical value as the one in public\internal\drivers\inc\msinkaut.h
    private const ushort IRAS_DefaultCount = 10;
    private const ushort MaxStylusPoints = 10000;

    // The GUID has been copied from public\internal\drivers\inc\tpcguid.h
    //DEFINE_GUID(GUID_CONFIDENCELEVEL, 0x7dfe11a7, 0xfb5d, 0x4958, 0x87, 0x65, 0x15, 0x4a, 0xdf, 0xd, 0x83, 0x3f);
    private static readonly Guid GUID_CONFIDENCELEVEL = new("{7DFE11A7-FB5D-4958-8765-154ADF0D833F}");

    private static readonly object _syncRoot = new();

    private static RecognizerSafeHandle s_hRec;

    private static Guid s_Gesture = new(GestureRecognizerGuid);

    private static readonly bool s_isSupported;

    private static readonly bool s_GetAlternateListExists = false;

    private readonly ContextSafeHandle _hContext;


    private bool _disposed;


    static NativeRecognizer()
    {
        s_isSupported = LoadRecognizerDll();
    }

    private NativeRecognizer()
    {
        Debug.Assert(RecognizerHandleSingleton != null);

        var hr = UnsafeNativeMethods.CreateContext(RecognizerHandleSingleton,
            out _hContext);
        if (HRESULT.Failed(hr))
            //don't throw a com exception here, we don't need to pass out any details
            throw new InvalidOperationException(SR.UnspecifiedGestureConstructionException);

        // We add a reference of the recognizer to the context handle.
        // The context will dereference the recognizer reference when it gets disposed.
        // This trick will prevent the GC from disposing the recognizer before all contexts.
        _hContext.AddReferenceOnRecognizer(RecognizerHandleSingleton);
    }


    private static RecognizerSafeHandle RecognizerHandleSingleton
    {
        get
        {
            if (s_isSupported && s_hRec == null)
                lock (_syncRoot)
                {
                    if (s_isSupported && s_hRec == null)
                        if (HRESULT.Failed(UnsafeNativeMethods.CreateRecognizer(ref s_Gesture, out s_hRec)))
                            s_hRec = null;
                }

            return s_hRec;
        }
    }


    public void Dispose()
    {
        if (_disposed) return;

        _hContext.Dispose();
        _disposed = true;
    }


    internal static NativeRecognizer CreateInstance()
    {
        if (RecognizerHandleSingleton != null) return new NativeRecognizer();

        return null;
    }

    internal ApplicationGesture[] SetEnabledGestures(IEnumerable<ApplicationGesture> applicationGestures)
    {
        ObjectDisposedException.ThrowIf(_disposed, typeof(NativeRecognizer));

        //validate and get an array out
        var enabledGestures =
            GetApplicationGestureArrayAndVerify(applicationGestures);

        // Set enabled Gestures.
        var hr = SetEnabledGestures(_hContext, enabledGestures);
        if (HRESULT.Failed(hr))
            //don't throw a com exception here, we don't need to pass out any details
            throw new InvalidOperationException(SR.UnspecifiedSetEnabledGesturesException);

        return enabledGestures;
    }

    internal GestureRecognitionResult[] Recognize(StrokeCollection strokes)
    {
        ObjectDisposedException.ThrowIf(_disposed, typeof(NativeRecognizer));

        //
        // note that we validate this argument from GestureRecognizer 
        // but since this is marked TAS, we want to do it here as well
        //
        ArgumentNullException.ThrowIfNull(strokes);
        if (strokes.Count > 2) throw new ArgumentException(SR.StrokeCollectionCountTooBig, nameof(strokes));

        // Create an empty result.
        GestureRecognitionResult[] recResults = [];

        if (strokes.Count == 0) return recResults;

        var hr = 0;

        try
        {
            // Reset the context
            hr = UnsafeNativeMethods.ResetContext(_hContext);
            if (HRESULT.Failed(hr))
                //finally block will clean up and throw
                return recResults;

            // Add strokes
            hr = AddStrokes(_hContext, strokes);
            if (HRESULT.Failed(hr))
                //AddStrokes's finally block will clean up this finally block will throw
                return recResults;

            // recognize the ink
            hr = UnsafeNativeMethods.Process(_hContext, out var bIncremental);

            if (HRESULT.Succeeded(hr))
            {
                if (s_GetAlternateListExists)
                    recResults = InvokeGetAlternateList();
                else
                    recResults = InvokeGetLatticePtr();
            }
        }
        finally
        {
            // Check if we should report any error.
            if (HRESULT.Failed(hr))
                //don't throw a com exception here, we don't need to pass out any details
                throw new InvalidOperationException(SR.UnspecifiedGestureException);
        }

        return recResults;
    }


    internal static ApplicationGesture[] GetApplicationGestureArrayAndVerify(
        IEnumerable<ApplicationGesture> applicationGestures)
    {
        ArgumentNullException.ThrowIfNull(applicationGestures);

        uint count = 0;
        //we need to make a disconnected copy
        if (applicationGestures is ICollection<ApplicationGesture> collection)
            count = (uint)collection.Count;
        else
            foreach (var gesture in applicationGestures)
                count++;

        // Cannot be empty
        if (count == 0)
            // An empty array is not allowed.
            throw new ArgumentException(SR.ApplicationGestureArrayLengthIsZero, nameof(applicationGestures));

        var foundAllGestures = false;
        List<ApplicationGesture> gestures = new();
        foreach (var gesture in applicationGestures)
        {
            if (!ApplicationGestureHelper.IsDefined(gesture))
                throw new ArgumentException(SR.ApplicationGestureIsInvalid, nameof(applicationGestures));

            //check for allgestures
            if (gesture == ApplicationGesture.AllGestures) foundAllGestures = true;

            //check for dupes
            if (gestures.Contains(gesture))
                throw new ArgumentException(SR.DuplicateApplicationGestureFound, nameof(applicationGestures));

            gestures.Add(gesture);
        }

        // AllGesture cannot be specified with other gestures
        if (foundAllGestures && gestures.Count != 1)
            // no dupes allowed
            throw new ArgumentException(SR.AllGesturesMustExistAlone, nameof(applicationGestures));

        return [.. gestures];
    }


    private static bool LoadRecognizerDll()
    {
#if WPF_XPLAT
        return false;
#else
        // ISSUE-2005/01/14-WAYNEZEN,
        // We may hit the problem when an application already load mshwgst.dll from somewhere rather than the
        // directory we are looking for. The options to resolve this -
        //  1. We fail the recognition functionality.
        //  2. We unload the previous mshwgst.dll
        //  3. We switch the DllImport usage to the new dynamic PInvoke mechanism in Whidbey. Please refer to the blog
        //     http://blogs.msdn.com/junfeng/archive/2004/07/14/181932.aspx. Then we don't have to unload the existing
        //     mshwgst.dll.
        String path = null;
        RegistryKey regkey = Registry.LocalMachine;
        RegistryKey recognizerKey = regkey.OpenSubKey(GestureRecognizerPath);
        if (recognizerKey != null)
        {
            try
            {
                // Try to read the recognizer path subkey
                path = recognizerKey.GetValue(GestureRecognizerValueName) as string;
                if (path == null)
                {
                    return false;
                } 
            }
            finally
            {
                recognizerKey.Close();
            }
        }
        else
        {
            // we couldn't find the path in the registry
            // no key to close
            return false;
        }

        if (path != null)
        {
            IntPtr hModule = MS.Win32.UnsafeNativeMethods.LoadLibrary(path);

            // Check whether GetAlternateList exists in the loaded Dll.
            s_GetAlternateListExists = false;
            if ( hModule != IntPtr.Zero )
            {
                s_GetAlternateListExists = MS.Win32.UnsafeNativeMethods.GetProcAddressNoThrow(
                    new HandleRef(null, hModule), "GetAlternateList") != IntPtr.Zero ?
                    true : false;
            }

            return hModule != IntPtr.Zero ? true : false; 
        }
        return false; //path was null 
#endif
    }

    private int SetEnabledGestures(ContextSafeHandle recContext, ApplicationGesture[] enabledGestures)
    {
        Debug.Assert(recContext != null && !recContext.IsInvalid);

        // NOTICE-2005/01/11-WAYNEZEN,
        // The following usage was copied from drivers\tablet\recognition\ink\core\twister\src\wispapis.c
        // SetEnabledUnicodeRanges
        //      Set ranges of gestures enabled in this recognition context
        //      The behavior of this function is the following:
        //          (a) (A part of) One of the requested ranges lies outside
        //              gesture interval---currently  [GESTURE_NULL, GESTURE_NULL + 255)
        //              return E_UNEXPECTED and keep the previously set ranges
        //          (b) All requested ranges are within the gesture interval but
        //              some of them are not supported:
        //              return S_TRUNCATED and set those requested gestures that are
        //              supported (possibly an empty set)
        //          (c) All requested gestures are supported
        //              return S_OK and set all requested gestures.
        //      Note:  An easy way to set all supported gestures as enabled is to use
        //              SetEnabledUnicodeRanges() with one range=(GESTURE_NULL,255).

        // Enabel gestures
        var cRanges = (uint)enabledGestures.Length;

        var charRanges = new CHARACTER_RANGE[cRanges];

        if (cRanges == 1 && enabledGestures[0] == ApplicationGesture.AllGestures)
        {
            charRanges[0].cChars = MAX_GESTURE_COUNT;
            charRanges[0].wcLow = GESTURE_NULL;
        }
        else
        {
            for (var i = 0; i < cRanges; i++)
            {
                charRanges[i].cChars = 1;
                charRanges[i].wcLow = (ushort)enabledGestures[i];
            }
        }

        var hr = UnsafeNativeMethods.SetEnabledUnicodeRanges(recContext, cRanges, charRanges);
        return hr;
    }

    private int AddStrokes(ContextSafeHandle recContext, StrokeCollection strokes)
    {
        Debug.Assert(recContext != null && !recContext.IsInvalid);

        int hr;

        foreach (var stroke in strokes)
        {
            PACKET_DESCRIPTION packetDescription =
                new();
            var packets = IntPtr.Zero;
            try
            {
                GetPacketData(stroke, out packetDescription, out var countOfBytes, out packets, out var xForm);
                if (packets == IntPtr.Zero)
                    return -2147483640; //E_FAIL - 0x80000008.  We never raise this in an exception

                hr = UnsafeNativeMethods.AddStroke(recContext, ref packetDescription, (uint)countOfBytes, packets,
                    xForm);
                if (HRESULT.Failed(hr))
                    // Return from here. The finally block will free the memory and report the error properly.
                    return hr;
            }
            finally
            {
                // Release the resources in the finally block
                ReleaseResourcesinPacketDescription(packetDescription, packets);
            }
        }

        return UnsafeNativeMethods.EndInkInput(recContext);
    }

    private void GetPacketData
    (
        Stroke stroke,
        out PACKET_DESCRIPTION packetDescription,
        out int countOfBytes,
        out IntPtr packets,
        out NativeMethods.XFORM xForm
    )
    {
        int i;
        countOfBytes = 0;
        packets = IntPtr.Zero;
        packetDescription = new PACKET_DESCRIPTION();
        var matrix = Matrix.Identity;
        xForm = new NativeMethods.XFORM((float)matrix.M11, (float)matrix.M12, (float)matrix.M21,
            (float)matrix.M22, (float)matrix.OffsetX, (float)matrix.OffsetY);

        var stylusPoints = stroke.StylusPoints;
        if (stylusPoints.Count == 0) return; //we'll fail when the calling routine sees that packets is IntPtr.Zer

        if (stylusPoints.Description.PropertyCount > StylusPointDescription.RequiredCountOfProperties)
        {
            //
            // reformat to X, Y, P
            //
            StylusPointDescription reformatDescription
                = new(
                    new[]
                    {
                        new(StylusPointProperties.X),
                        new(StylusPointProperties.Y),
                        stylusPoints.Description.GetPropertyInfo(StylusPointProperties.NormalPressure)
                    });
            stylusPoints = stylusPoints.Reformat(reformatDescription);
        }

        //
        // now make sure we only take a finite amount of data for the stroke
        //
        if (stylusPoints.Count > MaxStylusPoints) stylusPoints = stylusPoints.Clone(MaxStylusPoints);

        Guid[] propertyGuids =
        [
            StylusPointPropertyIds.X, //required index for SPD
            StylusPointPropertyIds.Y, //required index for SPD
            StylusPointPropertyIds.NormalPressure
        ]; //required index for SPD

        Debug.Assert(stylusPoints != null);
        Debug.Assert(propertyGuids.Length == StylusPointDescription.RequiredCountOfProperties);

        // Get the packet description
        packetDescription.cbPacketSize = (uint)(propertyGuids.Length * sizeof(int));
        packetDescription.cPacketProperties = (uint)propertyGuids.Length;

        //
        // use X, Y defaults for metrics, sometimes mouse metrics can be bogus
        // always use NormalPressure metrics, though.
        //
        StylusPointPropertyInfo[] infosToUse =
        [
            StylusPointPropertyInfoDefaults.X,
            StylusPointPropertyInfoDefaults.Y,
            stylusPoints.Description.GetPropertyInfo(StylusPointProperties.NormalPressure)
        ];
        var packetProperties =
            new PACKET_PROPERTY[packetDescription.cPacketProperties];

        StylusPointPropertyInfo propertyInfo;
        for (i = 0; i < packetDescription.cPacketProperties; i++)
        {
            packetProperties[i].guid = propertyGuids[i];
            propertyInfo = infosToUse[i];

            PROPERTY_METRICS propertyMetrics = new()
            {
                nLogicalMin = propertyInfo.Minimum,
                nLogicalMax = propertyInfo.Maximum,
                Units = (int)propertyInfo.Unit,
                fResolution = propertyInfo.Resolution
            };
            packetProperties[i].PropertyMetrics = propertyMetrics;
        }

        unsafe
        {
            var allocationSize = (int)(Marshal.SizeOf(typeof(PACKET_PROPERTY)) * packetDescription.cPacketProperties);
            packetDescription.pPacketProperties = Marshal.AllocCoTaskMem(allocationSize);
            var pPacketProperty =
                (PACKET_PROPERTY*)packetDescription.pPacketProperties.ToPointer();
            var pElement = pPacketProperty;
            for (i = 0; i < packetDescription.cPacketProperties; i++)
            {
                Marshal.StructureToPtr(packetProperties[i], new IntPtr(pElement), false);
                pElement++;
            }
        }

        // Get packet data
        var rawPackets = stylusPoints.ToHiMetricArray();
        var packetCount = rawPackets.Length;
        if (packetCount != 0)
        {
            countOfBytes = packetCount * sizeof(int);
            packets = Marshal.AllocCoTaskMem(countOfBytes);
            Marshal.Copy(rawPackets, 0, packets, packetCount);
        }
    }

    private void ReleaseResourcesinPacketDescription(PACKET_DESCRIPTION pd, IntPtr packets)
    {
        if (pd.pPacketProperties != IntPtr.Zero)
        {
            unsafe
            {
                var pPacketProperty =
                    (PACKET_PROPERTY*)pd.pPacketProperties.ToPointer();
                var pElement = pPacketProperty;

                for (var i = 0; i < pd.cPacketProperties; i++)
                {
                    Marshal.DestroyStructure(new IntPtr(pElement), typeof(PACKET_PROPERTY));
                    pElement++;
                }
            }

            Marshal.FreeCoTaskMem(pd.pPacketProperties);
            pd.pPacketProperties = IntPtr.Zero;
        }

        if (pd.pguidButtons != IntPtr.Zero)
        {
            Marshal.FreeCoTaskMem(pd.pguidButtons);
            pd.pguidButtons = IntPtr.Zero;
        }

        if (packets != IntPtr.Zero)
        {
            Marshal.FreeCoTaskMem(packets);
            packets = IntPtr.Zero;
        }
    }

    private GestureRecognitionResult[] InvokeGetAlternateList()
    {
        GestureRecognitionResult[] recResults = [];
        var hr = 0;

        RECO_RANGE recoRange;
        recoRange.iwcBegin = 0;
        recoRange.cCount = 1;
        uint countOfAlternates = IRAS_DefaultCount;
        var pRecoAlternates = new IntPtr[IRAS_DefaultCount];

        try
        {
            hr = UnsafeNativeMethods.GetAlternateList(_hContext, ref recoRange, ref countOfAlternates, pRecoAlternates,
                ALT_BREAKS.ALT_BREAKS_SAME);

            if (HRESULT.Succeeded(hr) && countOfAlternates != 0)
            {
                List<GestureRecognitionResult> resultList = new();

                for (var i = 0; i < countOfAlternates; i++)
                {
                    uint size = 1; // length of string == 1 since gesture id is a single WCHAR
                    StringBuilder recoString = new(1);

                    if (HRESULT.Failed(UnsafeNativeMethods.GetString(pRecoAlternates[i], out recoRange, ref size,
                            recoString))
                        || HRESULT.Failed(UnsafeNativeMethods.GetConfidenceLevel(pRecoAlternates[i], out recoRange,
                            out var confidenceLevel)))
                        // Fail to retrieve the reco result, skip this one
                        continue;

                    var gesture = (ApplicationGesture)recoString[0];
                    Debug.Assert(ApplicationGestureHelper.IsDefined(gesture));
                    if (ApplicationGestureHelper.IsDefined(gesture))
                        resultList.Add(new GestureRecognitionResult(confidenceLevel, gesture));
                }

                recResults = [.. resultList];
            }
        }
        finally
        {
            // Destroy the alternates
            for (var i = 0; i < countOfAlternates; i++)
                if (pRecoAlternates[i] != IntPtr.Zero)
                {
                    UnsafeNativeMethods.DestroyAlternate(pRecoAlternates[i]);
                    pRecoAlternates[i] = IntPtr.Zero;
                }
        }

        return recResults;
    }

    private GestureRecognitionResult[] InvokeGetLatticePtr()
    {
        GestureRecognitionResult[] recResults = [];

        //            int hr = 0;
        var ptr = IntPtr.Zero;

        // NOTICE-2005/07/11-WAYNEZEN,
        // There is no need to free the returned the structure. 
        // The memory will be released when ResetContext, which is invoked in the callee - Recognize, is called.
        if (HRESULT.Succeeded(
                UnsafeNativeMethods.GetLatticePtr(
                    _hContext, ref ptr)))
            unsafe
            {
                var pRecoLattice = (RECO_LATTICE*)ptr;

                var bestResultColumnCount = pRecoLattice->ulBestResultColumnCount;
                Debug.Assert(!(bestResultColumnCount != 0 && pRecoLattice->pLatticeColumns == IntPtr.Zero),
                    "Invalid results!");
                if (bestResultColumnCount > 0 && pRecoLattice->pLatticeColumns != IntPtr.Zero)
                {
                    List<GestureRecognitionResult> resultList = new();

                    var pLatticeColumns =
                        (RECO_LATTICE_COLUMN*)pRecoLattice->pLatticeColumns;
                    var pulBestResultColumns = (ulong*)pRecoLattice->pulBestResultColumns;

                    for (uint i = 0; i < bestResultColumnCount; i++)
                    {
                        var column = pulBestResultColumns[i];
                        var recoColumn = pLatticeColumns[column];

                        Debug.Assert(0 < recoColumn.cLatticeElements, "Invalid results!");

                        for (var j = 0; j < recoColumn.cLatticeElements; j++)
                        {
                            var recoElement =
                                ((RECO_LATTICE_ELEMENT*)recoColumn.pLatticeElements)[j];

                            Debug.Assert((RECO_TYPE)recoElement.type == RECO_TYPE.RECO_TYPE_WCHAR,
                                "The Application gesture has to be WCHAR type");

                            if ((RECO_TYPE)recoElement.type == RECO_TYPE.RECO_TYPE_WCHAR)
                            {
                                // Retrieve the confidence lever
                                var confidenceLevel = RecognitionConfidence.Poor;

                                var recoProperties = recoElement.epProp;

                                var propertyCount = recoProperties.cProperties;
                                var apProps =
                                    (RECO_LATTICE_PROPERTY**)recoProperties.apProps;
                                for (var k = 0; k < propertyCount; k++)
                                {
                                    var pProps = apProps[k];
                                    if (pProps->guidProperty == GUID_CONFIDENCELEVEL)
                                    {
                                        Debug.Assert(pProps->cbPropertyValue == sizeof(uint) / sizeof(byte));
                                        var level = (RecognitionConfidence)((uint*)pProps->pPropertyValue)[0];
                                        if (level is >= RecognitionConfidence.Strong and <= RecognitionConfidence.Poor)
                                            confidenceLevel = level;

                                        break;
                                    }
                                }

                                var gesture = (ApplicationGesture)(char)recoElement.pData;
                                Debug.Assert(ApplicationGestureHelper.IsDefined(gesture));
                                if (ApplicationGestureHelper.IsDefined(gesture))
                                    // Get the gesture result
                                    resultList.Add(new GestureRecognitionResult(confidenceLevel, gesture));
                            }
                        }
                    }

                    recResults = [.. resultList];
                }
            }

        return recResults;
    }

    private enum RECO_TYPE : ushort
    {
        RECO_TYPE_WSTRING = 0,
        RECO_TYPE_WCHAR = 1
    }
}