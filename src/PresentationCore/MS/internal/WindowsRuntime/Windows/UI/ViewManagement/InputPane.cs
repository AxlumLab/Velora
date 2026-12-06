// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//

using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace MS.Internal.WindowsRuntime
{
    namespace Windows.UI.ViewManagement
    {
        internal class InputPane : IDisposable
        {
            private static readonly bool _isSupported;


            private static object _winRtActivationFactory;


            private bool _disposed;

            private InputPaneRcw.IInputPane2 _inputPane;


            [SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes")]
            static InputPane()
            {
                // We don't want to throw here - so wrap in try..catch
                try
                {
                    // If we cannot get a new activation factory, then we cannot support
                    // this platform.  As such, null out the type to guard instantiations.
                    if (GetWinRtActivationFactory(true) == null) _isSupported = false;
                    _isSupported = true;
                }
                catch
                {
                    _isSupported = false;
                }
            }

            private InputPane(IntPtr? hwnd)
            {
                if (!_isSupported) throw new PlatformNotSupportedException();

                try
                {
                    if (hwnd.HasValue)
                    {
                        InputPaneRcw.IInputPaneInterop inputPaneInterop;

                        try
                        {
                            // Get the IActivationFactory and cast to IInputPaneInterop.  The WinRT pattern for
                            // static factory types implements an activation factory that allows casting to one
                            // or more COM interfaces containing "static" methods to use as initialization.  In 
                            // the case of InputPane this is an interop class that contains an init function
                            // designed to take an HWND.  This interface is cloaked and not part of the WinRT
                            // projections and therefore cannot be seen by reflecting on the type.
                            inputPaneInterop = GetWinRtActivationFactory() as InputPaneRcw.IInputPaneInterop;
                        }
                        catch (COMException)
                        {
                            // Do a fine grained catch here to detect the activation factory going stale.
                            // If this happens, we retry the cast querying a new factory.  If this retry fails
                            // something else is going wrong, allow the error to be handled by the outer block.
                            inputPaneInterop = GetWinRtActivationFactory(true) as InputPaneRcw.IInputPaneInterop;
                        }

                        _inputPane = inputPaneInterop?.GetForWindow(hwnd.Value, typeof(InputPaneRcw.IInputPane2).GUID);
                    }
                }
                catch (COMException)
                {
                    // Something went wrong in acquiring/using one of the COM RCWs above.
                    // This is not a fatal error and just means that this particular attempt to initialize InputPane
                    // has failed or the platform does not support this access (this can be caught at the Type init
                    // but it is possible that is not the case).
                }

                if (_inputPane == null) throw new PlatformNotSupportedException();
            }

            public void Dispose()
            {
                Dispose(true);
                GC.SuppressFinalize(this);
            }


            internal static InputPane GetForWindow(HwndSource source)
            {
                return new InputPane(source?.Handle ?? null);
            }

            internal bool TryShow()
            {
                var result = false;

                try
                {
                    result = _inputPane?.TryShow() ?? false;
                }
                catch (COMException)
                {
                    // It's possible that the IInputPane2 has gone stale for some reason
                    // in that case we should catch the exception here and simply return
                    // false indicating that the KB did not show.
                }

                return result;
            }

            internal bool TryHide()
            {
                var result = false;

                try
                {
                    result = _inputPane?.TryHide() ?? false;
                }
                catch (COMException)
                {
                    // It's possible that the IInputPane2 has gone stale for some reason
                    // in that case we should catch the exception here and simply return
                    // false indicating that the KB did not show.
                }

                return result;
            }

            private static object GetWinRtActivationFactory(bool forceInitialization = false)
            {
                if (forceInitialization || _winRtActivationFactory == null)
                    try
                    {
                        _winRtActivationFactory = InputPaneRcw.GetInputPaneActivationFactory();
                    }
                    catch (Exception e) when (e is TypeLoadException
                                              || e is FileNotFoundException
                                              || e is EntryPointNotFoundException
                                              || e is DllNotFoundException
                                              || e.HResult == NativeMethods.E_NOINTERFACE
                                              || e.HResult == NativeMethods.REGDB_E_CLASSNOTREG)
                    {
                        // Catch the set of exceptions that are considered activation exceptions,
                        // as well as exception with HResults that can be returned from DllGetActivationFactory when it fails.
                        // <see cref="https://msdn.microsoft.com/en-us/library/system.runtime.interopservices.windowsruntime.windowsruntimemarshal.getactivationfactory(v=vs.110).aspx"/>
                        // On some Windows SKUs, notably ServerCore, a failing static dependency in InputPane seems to cause a
                        // FileNotFoundException during acquisition of the activation factory. We explicitly catch this exception 
                        // here to alleviate this issue.  This is not an ideal solution to the platform bug, but keeps WPF applications 
                        // from being exposed to the issue.
                        // We also catch an EntryPointNotFoundException and DllNotFoundExceptions for when WinRT isn't supported on the platform.
                        _winRtActivationFactory = null;
                    }

                return _winRtActivationFactory;
            }

            ~InputPane()
            {
                Dispose(false);
            }

            private void Dispose(bool disposing)
            {
                if (!_disposed)
                {
                    if (_inputPane != null)
                    {
                        try
                        {
#if !WPF_XPLAT
                            // Release the input pane here
                            Marshal.ReleaseComObject(_inputPane);
#endif
                        }
                        catch
                        {
                            // Don't want to raise any exceptions in a finalizer, eat them here
                        }

                        _inputPane = null;
                    }

                    _disposed = true;
                }
            }
        }
    }
}