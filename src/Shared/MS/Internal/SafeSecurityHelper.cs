// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// Purpose:  Helper functions that require elevation but are safe to use.

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

#if SYSTEM_XAML
using TypeConverterHelper = System.Xaml.TypeConverterHelper;

#else
#endif

#if PRESENTATIONFRAMEWORK
using System.Windows;
using System.Windows.Media;
#endif

// The SafeSecurityHelper class differs between assemblies and could not actually be
//  shared, so it is duplicated across namespaces to prevent name collision.
#if PRESENTATION_CORE
using MS.Win32;
#endif
#if WINDOWS_BASE
namespace MS.Internal.WindowsBase
#elif PRESENTATION_CORE
namespace MS.Internal.PresentationCore
#elif PRESENTATIONFRAMEWORK
namespace MS.Internal.PresentationFramework
#elif REACHFRAMEWORK
namespace MS.Internal.ReachFramework
#elif DRT
namespace MS.Internal.Drt
#elif SYSTEM_XAML
namespace System.Xaml
#else
#error Class is being used from an unknown assembly.
#endif
{


internal static partial class SafeSecurityHelper
{
#if PRESENTATION_CORE
    internal static void TransformLocalRectToScreen(HandleRef hwnd, ref NativeMethods.RECT rcWindowCoords)
    {
        int retval =
            MS.Internal.WindowsBase.NativeMethodsSetLastError.MapWindowPoints(hwnd, new HandleRef(null, IntPtr.Zero),
                ref rcWindowCoords, 2);
        int win32Err = Marshal.GetLastWin32Error();
        if (retval == 0 && win32Err != 0) throw new System.ComponentModel.Win32Exception(win32Err);
    }
#endif

#if PRESENTATIONFRAMEWORK
    internal static Point ClientToScreen(UIElement relativeTo, Point point)
    {
        GeneralTransform transform;
        var source = PresentationSource.CriticalFromVisual(relativeTo);

        if (source == null) return new Point(double.NaN, double.NaN);
        transform = relativeTo.TransformToAncestor(source.RootVisual);
        Point ptRoot;
        transform.TryTransform(point, out ptRoot);
        var ptClient = PointUtil.RootToClient(ptRoot, source);
        var ptScreen = PointUtil.ClientToScreen(ptClient, source);

        return ptScreen;
    }
#endif // PRESENTATIONFRAMEWORK

#if WINDOWS_BASE || PRESENTATION_CORE || SYSTEM_XAML
    // Cache of Assembly -> AssemblyName, because calling new AssemblyName() is expensive.
    // If the assembly is static, the key is the assembly; if it's dynamic, the key is a WeakRefKey
    // pointing to the assembly, so we don't root collectible assemblies.
    //
    // This cache is bound (gated) by the number of assemblies in the appdomain.
    // We use a callback on GC to purge out collected assemblies, so we don't grow indefinitely.
    //
    private static Dictionary<object, AssemblyName> _assemblies; // get key via GetKeyForAssembly
    private static readonly object syncObject = new();
    private static bool _isGCCallbackPending;

    // PERF: Cache delegate for CleanupCollectedAssemblies to avoid allocating it each time.
    private static readonly WaitCallback _cleanupCollectedAssemblies = CleanupCollectedAssemblies;

    internal static Assembly GetLoadedAssembly(AssemblyName assemblyName)
    {
        var assemblies = AppDomain.CurrentDomain.GetAssemblies();

        var reqVersion = assemblyName.Version;
        var reqCulture = assemblyName.CultureInfo;
        var reqKeyToken = assemblyName.GetPublicKeyToken();

        for (var i = assemblies.Length - 1; i >= 0; i--)
        {
            var curAsmName = GetAssemblyName(assemblies[i]);
            var curVersion = curAsmName.Version;
            var curCulture = curAsmName.CultureInfo;
            var curKeyToken = curAsmName.GetPublicKeyToken();

            if (string.Equals(curAsmName.Name, assemblyName.Name, StringComparison.InvariantCultureIgnoreCase) &&
                (reqVersion is null || reqVersion.Equals(curVersion)) &&
                (reqCulture is null || reqCulture.Equals(curCulture)) &&
                (reqKeyToken is null || IsSameKeyToken(reqKeyToken, curKeyToken)))
                return assemblies[i];
        }

        return null;
    }

    private static AssemblyName GetAssemblyName(Assembly assembly)
    {
        var key = assembly.IsDynamic ? (object)new WeakRefKey(assembly) : assembly;
        lock (syncObject)
        {
            AssemblyName result;
            if (_assemblies is null)
            {
                _assemblies = new Dictionary<object, AssemblyName>();
            }
            else
            {
                if (_assemblies.TryGetValue(key, out result)) return result;
            }

            //
            // We use AssemblyName ctor here because GetName demands FileIOPermission
            // and does load more than just the required information.
            // Essentially we use AssemblyName just to help parsing the name, version, culture
            // and public key token from the assembly's name.
            //
            result = new AssemblyName(assembly.FullName);
            _assemblies.Add(key, result);
            if (assembly.IsDynamic && !_isGCCallbackPending)
            {
                // Make sure we clean up the cache if/when this dynamic assembly is GCed
                GCNotificationToken.RegisterCallback(_cleanupCollectedAssemblies, null);
                _isGCCallbackPending = true;
            }

            return result;
        }
    }

    // After a GC, clean up the weakrefs to any collected dynamic assemblies
    private static void
        CleanupCollectedAssemblies(object state) // dummy parameter required by WaitCallback definition
    {
        var foundLiveDynamicAssemblies = false;
        List<object> keysToRemove = null;
        lock (syncObject)
        {
            foreach (var key in _assemblies.Keys)
            {
                if (key is not WeakReference weakRef) continue;

                if (weakRef.IsAlive)
                {
                    // There is a weak ref that is still alive, register another GC callback for next time
                    foundLiveDynamicAssemblies = true;
                }
                else
                {
                    // The target has been collected, add it to our list of keys to remove
                    if (keysToRemove is null) keysToRemove = new List<object>();

                    keysToRemove.Add(key);
                }
            }

            if (keysToRemove is not null)
                foreach (var key in keysToRemove)
                    _assemblies.Remove(key);

            if (foundLiveDynamicAssemblies)
                GCNotificationToken.RegisterCallback(_cleanupCollectedAssemblies, null);
            else
                _isGCCallbackPending = false;
        }
    }

#endif // WINDOWS_BASE || PRESENTATION_CORE || SYSTEM_XAML

    //
    // Determine if two Public Key Tokens are the same.
    //
#if !REACHFRAMEWORK
#if PRESENTATIONFRAMEWORK || SYSTEM_XAML || PRESENTATION_CORE
    internal
#else
        private
#endif
        static bool IsSameKeyToken(byte[] reqKeyToken, byte[] curKeyToken)
    {
        var isSame = false;

        if (reqKeyToken is null && curKeyToken is null)
            // Both Key Tokens are not set, treat them as same.
            isSame = true;
        else if (reqKeyToken is not null && curKeyToken is not null)
            // Both KeyTokens are set.
            if (reqKeyToken.Length == curKeyToken.Length)
            {
                isSame = true;

                for (var i = 0; i < reqKeyToken.Length; i++)
                    if (reqKeyToken[i] != curKeyToken[i])
                    {
                        isSame = false;
                        break;
                    }
            }

        return isSame;
    }
#endif //!REACHFRAMEWORK

    internal const string IMAGE = "image";
}

#if WINDOWS_BASE || PRESENTATION_CORE || SYSTEM_XAML
// for use as the key to a dictionary, when the "real" key is an object
// that we should not keep alive by a strong reference.
internal class WeakRefKey : WeakReference
{
    private readonly int _hashCode; // cache target's hashcode, lest it get GC'd out from under us

    public WeakRefKey(object target) : base(target)
    {
        Debug.Assert(target is not null);
        _hashCode = target.GetHashCode();
    }

    public override int GetHashCode()
    {
        return _hashCode;
    }

    public override bool Equals(object o)
    {
        var weakRef = o as WeakRefKey;
        if (weakRef is not null)
        {
            var target1 = Target;
            var target2 = weakRef.Target;

            if (target1 is not null && target2 is not null) return target1 == target2;
        }

        return base.Equals(o);
    }

    public static bool operator ==(WeakRefKey left, WeakRefKey right)
    {
        if (ReferenceEquals(left, null)) return ReferenceEquals(right, null);

        return left.Equals(right);
    }

    public static bool operator !=(WeakRefKey left, WeakRefKey right)
    {
        return !(left == right);
    }
}

// This cleanup token will be immediately thrown away and as a result it will
// (a couple of GCs later) make it into the finalization queue and when finalized
// will kick off a thread-pool job that you can use to purge a weakref cache.
internal class GCNotificationToken
{
    private readonly WaitCallback callback;
    private readonly object state;

    private GCNotificationToken(WaitCallback callback, object state)
    {
        this.callback = callback;
        this.state = state;
    }

    ~GCNotificationToken()
    {
        // Schedule cleanup
        ThreadPool.QueueUserWorkItem(callback, state);
    }

    [SuppressMessage("Microsoft.Usage", "CA1806:DoNotIgnoreMethodResults", Justification = "See comment above")]
    internal static void RegisterCallback(WaitCallback callback, object state)
    {
        new GCNotificationToken(callback, state);
    }
}
#endif
}