// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:  
//      WebBrowserSite is a sub-class of ActiveXSite. 
//      Used to implement IDocHostUIHandler. 
//
//      Copied from WebBrowser.cs in winforms
//

using System.Threading;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using MS.Internal.Interop;
using MS.Win32;
using IComDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace MS.Internal.Controls;

//
// WebBrowserSite class:
//
internal class WebBrowserSite : ActiveXSite,
    UnsafeNativeMethods.IDocHostUIHandler,
    UnsafeNativeMethods.IOleControlSite // partial override
{
    internal WebBrowserSite(WebBrowser host) : base(host)
    {
    }


    int UnsafeNativeMethods.IDocHostUIHandler.ShowContextMenu(int dwID, ref NativeMethods.POINT pt,
        object pcmdtReserved, object pdispReserved)
    {
        //
        // Returning S_FALSE will allow the native control to do default processing,
        // i.e., execute the shortcut key. Returning S_OK will cancel the context menu
        //

        return NativeMethods.S_FALSE;
    }

    int UnsafeNativeMethods.IDocHostUIHandler.GetHostInfo(NativeMethods.DOCHOSTUIINFO info)
    {
        var wb = (WebBrowser)Host;

        info.dwDoubleClick = (int)NativeMethods.DOCHOSTUIDBLCLICK.DEFAULT;

        //
        // These are the current flags shdocvw uses. Assumed we want the same. 
        // 

        info.dwFlags = (int)(NativeMethods.DOCHOSTUIFLAG.DISABLE_HELP_MENU |
                             NativeMethods.DOCHOSTUIFLAG.DISABLE_SCRIPT_INACTIVE |
                             NativeMethods.DOCHOSTUIFLAG.ENABLE_INPLACE_NAVIGATION |
                             NativeMethods.DOCHOSTUIFLAG.IME_ENABLE_RECONVERSION |
                             NativeMethods.DOCHOSTUIFLAG.THEME |
                             NativeMethods.DOCHOSTUIFLAG.ENABLE_FORMS_AUTOCOMPLETE |
                             NativeMethods.DOCHOSTUIFLAG.DISABLE_UNTRUSTEDPROTOCOL |
                             NativeMethods.DOCHOSTUIFLAG.LOCAL_MACHINE_ACCESS_CHECK |
                             NativeMethods.DOCHOSTUIFLAG.ENABLE_REDIRECT_NOTIFICATION |
                             NativeMethods.DOCHOSTUIFLAG.NO3DOUTERBORDER);

        return NativeMethods.S_OK;
    }


    int UnsafeNativeMethods.IDocHostUIHandler.EnableModeless(bool fEnable)
    {
        return NativeMethods.E_NOTIMPL;
    }


    int UnsafeNativeMethods.IDocHostUIHandler.ShowUI(int dwID, UnsafeNativeMethods.IOleInPlaceActiveObject activeObject,
        NativeMethods.IOleCommandTarget commandTarget, UnsafeNativeMethods.IOleInPlaceFrame frame,
        UnsafeNativeMethods.IOleInPlaceUIWindow doc)
    {
        return NativeMethods.E_NOTIMPL;
    }


    int UnsafeNativeMethods.IDocHostUIHandler.HideUI()
    {
        return NativeMethods.E_NOTIMPL;
    }

    int UnsafeNativeMethods.IDocHostUIHandler.UpdateUI()
    {
        return NativeMethods.E_NOTIMPL;
    }

    int UnsafeNativeMethods.IDocHostUIHandler.OnDocWindowActivate(bool fActivate)
    {
        return NativeMethods.E_NOTIMPL;
    }

    int UnsafeNativeMethods.IDocHostUIHandler.OnFrameWindowActivate(bool fActivate)
    {
        return NativeMethods.E_NOTIMPL;
    }

    int UnsafeNativeMethods.IDocHostUIHandler.ResizeBorder(NativeMethods.COMRECT rect,
        UnsafeNativeMethods.IOleInPlaceUIWindow doc, bool fFrameWindow)
    {
        return NativeMethods.E_NOTIMPL;
    }

    int UnsafeNativeMethods.IDocHostUIHandler.GetOptionKeyPath(string[] pbstrKey, int dw)
    {
        return NativeMethods.E_NOTIMPL;
    }

    int UnsafeNativeMethods.IDocHostUIHandler.GetDropTarget(UnsafeNativeMethods.IOleDropTarget pDropTarget,
        out UnsafeNativeMethods.IOleDropTarget ppDropTarget)
    {
        //
        // Set to null no matter what we return, to prevent the marshaller
        // from behaving erroneously if the pointer points to random stuff.
        ppDropTarget = null;
        return NativeMethods.E_NOTIMPL;
    }

    int UnsafeNativeMethods.IDocHostUIHandler.GetExternal(out object ppDispatch)
    {
        var wb = (WebBrowser)Host;
        ppDispatch = wb.HostingAdaptor.ObjectForScripting;
        return NativeMethods.S_OK;
    }

    int UnsafeNativeMethods.IDocHostUIHandler.TranslateAccelerator(ref MSG msg, ref Guid group, int nCmdID)
    {
        //
        // Returning S_FALSE will allow the native control to do default processing,
        // i.e., execute the shortcut key. Returning S_OK will cancel the shortcut key.

        /*              WebBrowser wb = (WebBrowser)this.Host;

        if (!wb.WebBrowserShortcutsEnabled)
        {
            int keyCode = (int)msg.wParam | (int)Control.ModifierKeys;

            if (msg.message != WindowMessage.WM_CHAR
                    && Enum.IsDefined(typeof(Shortcut), (Shortcut)keyCode)) {
                return NativeMethods.S_OK;
            }
            return NativeMethods.S_FALSE;
        }
        */

        return NativeMethods.S_FALSE;
    }

    int UnsafeNativeMethods.IDocHostUIHandler.TranslateUrl(int dwTranslate, string strUrlIn, out string pstrUrlOut)
    {
        //
        // Set to null no matter what we return, to prevent the marshaller
        // from behaving erroneously if the pointer points to random stuff.
        pstrUrlOut = null;
        return NativeMethods.E_NOTIMPL;
    }

    int UnsafeNativeMethods.IDocHostUIHandler.FilterDataObject(IComDataObject pDO, out IComDataObject ppDORet)
    {
        //
        // Set to null no matter what we return, to prevent the marshaller
        // from behaving erroneously if the pointer points to random stuff.
        ppDORet = null;
        return NativeMethods.E_NOTIMPL;
    }


    int UnsafeNativeMethods.IOleControlSite.TranslateAccelerator(ref MSG msg, int grfModifiers)
    {
        // Handle tabbing out of the WebOC
        if ((WindowMessage)msg.message == WindowMessage.WM_KEYDOWN && (int)msg.wParam == NativeMethods.VK_TAB)
        {
            var direction =
                (grfModifiers & 1 /*KEYMOD_SHIFT*/) != 0
                    ? FocusNavigationDirection.Previous
                    : FocusNavigationDirection.Next;
            // For the WebOCHostedInBrowserProcess case, we need to switch to the right thread.
            Host.Dispatcher.Invoke(
                DispatcherPriority.Send, new SendOrPostCallback(MoveFocusCallback), direction);
            return NativeMethods.S_OK;
        }

        return NativeMethods.S_FALSE;
    }

    private void MoveFocusCallback(object direction)
    {
        Host.MoveFocus(new TraversalRequest((FocusNavigationDirection)direction));
    }
}