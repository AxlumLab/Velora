// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using MS.Internal;
using MS.Internal.FontCache;
using MS.Utility;
using Standard;
using NativeMethods = MS.Win32.NativeMethods;
using SM = MS.Internal.Interop.SM;
using MS.Win32;

namespace System.Windows;

public enum PowerLineStatus
{
    Offline = 0x00,

    Online = 0x01,

    Unknown = 0xFF
}

// Implementation note:
// All the property getters follow the pattern:
//      lock (_cacheValid)
//      {
//          while (!_cacheValid[mySlot])
//          {
//              _cacheValid[mySlot] = true;
//              _myCache = FetchValueFromOS();
//          }
//      }
//      return _myCache;
//
// This pattern defends against a race condition that arises when the OS
// changes its internal value after the getter fetches the value.  The OS
// can notify another thread (e.g. via WM_THEMECHANGED), which will clear
// the valid bit.  That can happen during the current setter, because
// InvalidateProperty does not lock.
//
// By (a) setting the valid bit _before_ fetching the value and
// (b) checking the valid bit again after caching the value, we guarantee
// that the return value isn't stale.  The precise claim: during the timespan
// from one internal OS change to the next, once any thread invalidates the
// property, all threads will see the latest value.
//
// See UxThemeWrapper for more discussion of the race.

public static partial class SystemParameters
{
    private static readonly BitArray _cacheValid = new((int)CacheSlot.NumSlots);

    private static bool _isGlassEnabled;
    private static string _uxThemeName;
    private static string _uxThemeColor;
    private static CornerRadius _windowCornerRadius;
    private static Color _windowGlassColor;
    private static Brush _windowGlassBrush;
    private static Thickness _windowNonClientFrameThickness;
    private static Thickness _windowResizeBorderThickness;

    private static int _dpiX;
    private static bool _setDpiX = true;

    private static double _focusBorderWidth;
    private static double _focusBorderHeight;
    private static bool _highContrast;
    private static bool _mouseVanish;

    private static bool _dropShadow;
    private static bool _flatMenu;
    private static NativeMethods.RECT _workAreaInternal;
    private static Rect _workArea;

    private static NativeMethods.ICONMETRICS _iconMetrics;

    private static bool _keyboardCues;
    private static int _keyboardDelay;
    private static bool _keyboardPref;
    private static int _keyboardSpeed;
    private static bool _snapToDefButton;
    private static int _wheelScrollLines;
    private static int _mouseHoverTime;
    private static double _mouseHoverHeight;
    private static double _mouseHoverWidth;

    private static bool _menuDropAlignment;
    private static bool _menuFade;
    private static int _menuShowDelay;

    private static bool _comboBoxAnimation;
    private static bool _clientAreaAnimation;
    private static bool _cursorShadow;
    private static bool _gradientCaptions;
    private static bool _hotTracking;
    private static bool _listBoxSmoothScrolling;
    private static bool _menuAnimation;
    private static bool _selectionFade;
    private static bool _stylusHotTracking;
    private static bool _toolTipAnimation;
    private static bool _tooltipFade;
    private static bool _uiEffects;

    private static bool _minAnimation;
    private static int _border;
    private static double _caretWidth;
    private static bool _dragFullWindows;
    private static int _foregroundFlashCount;
    private static NativeMethods.NONCLIENTMETRICS _ncm;

    private static double _thinHorizontalBorderHeight;
    private static double _thinVerticalBorderWidth;
    private static double _cursorWidth;
    private static double _cursorHeight;
    private static double _thickHorizontalBorderHeight;
    private static double _thickVerticalBorderWidth;
    private static double _minimumHorizontalDragDistance;
    private static double _minimumVerticalDragDistance;
    private static double _fixedFrameHorizontalBorderHeight;
    private static double _fixedFrameVerticalBorderWidth;
    private static double _focusHorizontalBorderHeight;
    private static double _focusVerticalBorderWidth;
    private static double _fullPrimaryScreenHeight;
    private static double _fullPrimaryScreenWidth;
    private static double _horizontalScrollBarHeight;
    private static double _horizontalScrollBarButtonWidth;
    private static double _horizontalScrollBarThumbWidth;
    private static double _iconWidth;
    private static double _iconHeight;
    private static double _iconGridWidth;
    private static double _iconGridHeight;
    private static double _maximizedPrimaryScreenWidth;
    private static double _maximizedPrimaryScreenHeight;
    private static double _maximumWindowTrackWidth;
    private static double _maximumWindowTrackHeight;
    private static double _menuCheckmarkWidth;
    private static double _menuCheckmarkHeight;
    private static double _menuButtonWidth;
    private static double _menuButtonHeight;
    private static double _minimumWindowWidth;
    private static double _minimumWindowHeight;
    private static double _minimizedWindowWidth;
    private static double _minimizedWindowHeight;
    private static double _minimizedGridWidth;
    private static double _minimizedGridHeight;
    private static double _minimumWindowTrackWidth;
    private static double _minimumWindowTrackHeight;
    private static double _primaryScreenWidth;
    private static double _primaryScreenHeight;
    private static double _windowCaptionButtonWidth;
    private static double _windowCaptionButtonHeight;
    private static double _resizeFrameHorizontalBorderHeight;
    private static double _resizeFrameVerticalBorderWidth;
    private static double _smallIconWidth;
    private static double _smallIconHeight;
    private static double _smallWindowCaptionButtonWidth;
    private static double _smallWindowCaptionButtonHeight;
    private static double _virtualScreenWidth;
    private static double _virtualScreenHeight;
    private static double _verticalScrollBarWidth;
    private static double _verticalScrollBarButtonHeight;
    private static double _windowCaptionHeight;
    private static double _kanjiWindowHeight;
    private static double _menuBarHeight;
    private static double _verticalScrollBarThumbHeight;
    private static bool _isImmEnabled;
    private static bool _isMediaCenter;
    private static bool _isMenuDropRightAligned;
    private static bool _isMiddleEastEnabled;
    private static bool _isMousePresent;
    private static bool _isMouseWheelPresent;
    private static bool _isPenWindows;
    private static bool _isRemotelyControlled;
    private static bool _isRemoteSession;
    private static bool _showSounds;
    private static bool _isSlowMachine;
    private static bool _swapButtons;
    private static bool _isTabletPC;
    private static double _virtualScreenLeft;
    private static double _virtualScreenTop;
    private static PowerLineStatus _powerLineStatus;

    private static SystemResourceKey _cacheThinHorizontalBorderHeight;
    private static SystemResourceKey _cacheThinVerticalBorderWidth;
    private static SystemResourceKey _cacheCursorWidth;
    private static SystemResourceKey _cacheCursorHeight;
    private static SystemResourceKey _cacheThickHorizontalBorderHeight;
    private static SystemResourceKey _cacheThickVerticalBorderWidth;
    private static SystemResourceKey _cacheFixedFrameHorizontalBorderHeight;
    private static SystemResourceKey _cacheFixedFrameVerticalBorderWidth;
    private static SystemResourceKey _cacheFocusHorizontalBorderHeight;
    private static SystemResourceKey _cacheFocusVerticalBorderWidth;
    private static SystemResourceKey _cacheFullPrimaryScreenWidth;
    private static SystemResourceKey _cacheFullPrimaryScreenHeight;
    private static SystemResourceKey _cacheHorizontalScrollBarButtonWidth;
    private static SystemResourceKey _cacheHorizontalScrollBarHeight;
    private static SystemResourceKey _cacheHorizontalScrollBarThumbWidth;
    private static SystemResourceKey _cacheIconWidth;
    private static SystemResourceKey _cacheIconHeight;
    private static SystemResourceKey _cacheIconGridWidth;
    private static SystemResourceKey _cacheIconGridHeight;
    private static SystemResourceKey _cacheMaximizedPrimaryScreenWidth;
    private static SystemResourceKey _cacheMaximizedPrimaryScreenHeight;
    private static SystemResourceKey _cacheMaximumWindowTrackWidth;
    private static SystemResourceKey _cacheMaximumWindowTrackHeight;
    private static SystemResourceKey _cacheMenuCheckmarkWidth;
    private static SystemResourceKey _cacheMenuCheckmarkHeight;
    private static SystemResourceKey _cacheMenuButtonWidth;
    private static SystemResourceKey _cacheMenuButtonHeight;
    private static SystemResourceKey _cacheMinimumWindowWidth;
    private static SystemResourceKey _cacheMinimumWindowHeight;
    private static SystemResourceKey _cacheMinimizedWindowWidth;
    private static SystemResourceKey _cacheMinimizedWindowHeight;
    private static SystemResourceKey _cacheMinimizedGridWidth;
    private static SystemResourceKey _cacheMinimizedGridHeight;
    private static SystemResourceKey _cacheMinimumWindowTrackWidth;
    private static SystemResourceKey _cacheMinimumWindowTrackHeight;
    private static SystemResourceKey _cachePrimaryScreenWidth;
    private static SystemResourceKey _cachePrimaryScreenHeight;
    private static SystemResourceKey _cacheWindowCaptionButtonWidth;
    private static SystemResourceKey _cacheWindowCaptionButtonHeight;
    private static SystemResourceKey _cacheResizeFrameHorizontalBorderHeight;
    private static SystemResourceKey _cacheResizeFrameVerticalBorderWidth;
    private static SystemResourceKey _cacheSmallIconWidth;
    private static SystemResourceKey _cacheSmallIconHeight;
    private static SystemResourceKey _cacheSmallWindowCaptionButtonWidth;
    private static SystemResourceKey _cacheSmallWindowCaptionButtonHeight;
    private static SystemResourceKey _cacheVirtualScreenWidth;
    private static SystemResourceKey _cacheVirtualScreenHeight;
    private static SystemResourceKey _cacheVerticalScrollBarWidth;
    private static SystemResourceKey _cacheVerticalScrollBarButtonHeight;
    private static SystemResourceKey _cacheWindowCaptionHeight;
    private static SystemResourceKey _cacheKanjiWindowHeight;
    private static SystemResourceKey _cacheMenuBarHeight;
    private static SystemResourceKey _cacheSmallCaptionHeight;
    private static SystemResourceKey _cacheVerticalScrollBarThumbHeight;
    private static SystemResourceKey _cacheIsImmEnabled;
    private static SystemResourceKey _cacheIsMediaCenter;
    private static SystemResourceKey _cacheIsMenuDropRightAligned;
    private static SystemResourceKey _cacheIsMiddleEastEnabled;
    private static SystemResourceKey _cacheIsMousePresent;
    private static SystemResourceKey _cacheIsMouseWheelPresent;
    private static SystemResourceKey _cacheIsPenWindows;
    private static SystemResourceKey _cacheIsRemotelyControlled;
    private static SystemResourceKey _cacheIsRemoteSession;
    private static SystemResourceKey _cacheShowSounds;
    private static SystemResourceKey _cacheIsSlowMachine;
    private static SystemResourceKey _cacheSwapButtons;
    private static SystemResourceKey _cacheIsTabletPC;
    private static SystemResourceKey _cacheVirtualScreenLeft;
    private static SystemResourceKey _cacheVirtualScreenTop;
    private static SystemResourceKey _cacheFocusBorderWidth;
    private static SystemResourceKey _cacheFocusBorderHeight;
    private static SystemResourceKey _cacheHighContrast;
    private static SystemResourceKey _cacheDropShadow;
    private static SystemResourceKey _cacheFlatMenu;
    private static SystemResourceKey _cacheWorkArea;
    private static SystemResourceKey _cacheIconHorizontalSpacing;
    private static SystemResourceKey _cacheIconVerticalSpacing;
    private static SystemResourceKey _cacheIconTitleWrap;
    private static SystemResourceKey _cacheKeyboardCues;
    private static SystemResourceKey _cacheKeyboardDelay;
    private static SystemResourceKey _cacheKeyboardPreference;
    private static SystemResourceKey _cacheKeyboardSpeed;
    private static SystemResourceKey _cacheSnapToDefaultButton;
    private static SystemResourceKey _cacheWheelScrollLines;
    private static SystemResourceKey _cacheMouseHoverTime;
    private static SystemResourceKey _cacheMouseHoverHeight;
    private static SystemResourceKey _cacheMouseHoverWidth;
    private static SystemResourceKey _cacheMenuDropAlignment;
    private static SystemResourceKey _cacheMenuFade;
    private static SystemResourceKey _cacheMenuShowDelay;
    private static SystemResourceKey _cacheComboBoxAnimation;
    private static SystemResourceKey _cacheClientAreaAnimation;
    private static SystemResourceKey _cacheCursorShadow;
    private static SystemResourceKey _cacheGradientCaptions;
    private static SystemResourceKey _cacheHotTracking;
    private static SystemResourceKey _cacheListBoxSmoothScrolling;
    private static SystemResourceKey _cacheMenuAnimation;
    private static SystemResourceKey _cacheSelectionFade;
    private static SystemResourceKey _cacheStylusHotTracking;
    private static SystemResourceKey _cacheToolTipAnimation;
    private static SystemResourceKey _cacheToolTipFade;
    private static SystemResourceKey _cacheUIEffects;
    private static SystemResourceKey _cacheMinimizeAnimation;
    private static SystemResourceKey _cacheBorder;
    private static SystemResourceKey _cacheCaretWidth;
    private static SystemResourceKey _cacheForegroundFlashCount;
    private static SystemResourceKey _cacheDragFullWindows;
    private static SystemResourceKey _cacheBorderWidth;
    private static SystemResourceKey _cacheScrollWidth;
    private static SystemResourceKey _cacheScrollHeight;
    private static SystemResourceKey _cacheCaptionWidth;
    private static SystemResourceKey _cacheCaptionHeight;
    private static SystemResourceKey _cacheSmallCaptionWidth;
    private static SystemResourceKey _cacheMenuWidth;
    private static SystemResourceKey _cacheMenuHeight;
    private static SystemResourceKey _cacheComboBoxPopupAnimation;
    private static SystemResourceKey _cacheMenuPopupAnimation;
    private static SystemResourceKey _cacheToolTipPopupAnimation;
    private static SystemResourceKey _cachePowerLineStatus;

    private static SystemThemeKey _cacheFocusVisualStyle;
    private static SystemThemeKey _cacheNavigationChromeStyle;
    private static SystemThemeKey _cacheNavigationChromeDownLevelStyle;


    public static double FocusBorderWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.FocusBorderWidth])
                {
                    _cacheValid[(int)CacheSlot.FocusBorderWidth] = true;

                    var focusBorderWidth = 0;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETFOCUSBORDERWIDTH, 0,
                            ref focusBorderWidth, 0))
                    {
                        _focusBorderWidth = ConvertPixel(focusBorderWidth);
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.FocusBorderWidth] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _focusBorderWidth;
        }
    }

    public static double FocusBorderHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.FocusBorderHeight])
                {
                    _cacheValid[(int)CacheSlot.FocusBorderHeight] = true;

                    var focusBorderHeight = 0;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETFOCUSBORDERHEIGHT, 0,
                            ref focusBorderHeight, 0))
                    {
                        _focusBorderHeight = ConvertPixel(focusBorderHeight);
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.FocusBorderHeight] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _focusBorderHeight;
        }
    }

    public static bool HighContrast
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.HighContrast])
                {
                    _cacheValid[(int)CacheSlot.HighContrast] = true;

                    NativeMethods.HIGHCONTRAST_I highContrast = new()
                    {
                        cbSize = Marshal.SizeOf(typeof(NativeMethods.HIGHCONTRAST_I))
                    };
                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETHIGHCONTRAST, highContrast.cbSize,
                            ref highContrast, 0))
                    {
                        _highContrast = (highContrast.dwFlags & NativeMethods.HCF_HIGHCONTRASTON) ==
                                        NativeMethods.HCF_HIGHCONTRASTON;
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.HighContrast] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _highContrast;
        }
    }

    // If this becomes public, it will need a matching ResourceKey.
    internal static bool MouseVanish
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MouseVanish])
                {
                    _cacheValid[(int)CacheSlot.MouseVanish] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETMOUSEVANISH, 0, ref _mouseVanish,
                            0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.MouseVanish] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _mouseVanish;
        }
    }


    public static ResourceKey FocusBorderWidthKey
    {
        get
        {
            _cacheFocusBorderWidth ??= CreateInstance(SystemResourceKeyID.FocusBorderWidth);

            return _cacheFocusBorderWidth;
        }
    }

    public static ResourceKey FocusBorderHeightKey
    {
        get
        {
            _cacheFocusBorderHeight ??= CreateInstance(SystemResourceKeyID.FocusBorderHeight);

            return _cacheFocusBorderHeight;
        }
    }

    public static ResourceKey HighContrastKey
    {
        get
        {
            _cacheHighContrast ??= CreateInstance(SystemResourceKeyID.HighContrast);

            return _cacheHighContrast;
        }
    }


    public static bool DropShadow
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.DropShadow])
                {
                    _cacheValid[(int)CacheSlot.DropShadow] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETDROPSHADOW, 0, ref _dropShadow,
                            0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.DropShadow] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _dropShadow;
        }
    }

    public static bool FlatMenu
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.FlatMenu])
                {
                    _cacheValid[(int)CacheSlot.FlatMenu] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETFLATMENU, 0, ref _flatMenu, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.FlatMenu] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _flatMenu;
        }
    }

    internal static NativeMethods.RECT WorkAreaInternal
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.WorkAreaInternal])
                {
                    _cacheValid[(int)CacheSlot.WorkAreaInternal] = true;

                    _workAreaInternal = new NativeMethods.RECT();
                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETWORKAREA, 0,
                            ref _workAreaInternal, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.WorkAreaInternal] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _workAreaInternal;
        }
    }

    public static Rect WorkArea
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.WorkArea])
                {
                    _cacheValid[(int)CacheSlot.WorkArea] = true;

                    var workArea = WorkAreaInternal;
                    _workArea = new Rect(ConvertPixel(workArea.left), ConvertPixel(workArea.top),
                        ConvertPixel(workArea.Width), ConvertPixel(workArea.Height));
                }
            }

            return _workArea;
        }
    }


    public static ResourceKey DropShadowKey
    {
        get
        {
            _cacheDropShadow ??= CreateInstance(SystemResourceKeyID.DropShadow);

            return _cacheDropShadow;
        }
    }

    public static ResourceKey FlatMenuKey
    {
        get
        {
            _cacheFlatMenu ??= CreateInstance(SystemResourceKeyID.FlatMenu);

            return _cacheFlatMenu;
        }
    }

    public static ResourceKey WorkAreaKey
    {
        get
        {
            _cacheWorkArea ??= CreateInstance(SystemResourceKeyID.WorkArea);

            return _cacheWorkArea;
        }
    }


    internal static NativeMethods.ICONMETRICS IconMetrics
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IconMetrics])
                {
                    _cacheValid[(int)CacheSlot.IconMetrics] = true;

                    _iconMetrics = new NativeMethods.ICONMETRICS();
                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETICONMETRICS, _iconMetrics.cbSize,
                            _iconMetrics, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.IconMetrics] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _iconMetrics;
        }
    }

    public static double IconHorizontalSpacing => ConvertPixel(IconMetrics.iHorzSpacing);

    public static double IconVerticalSpacing => ConvertPixel(IconMetrics.iVertSpacing);

    public static bool IconTitleWrap => IconMetrics.iTitleWrap != 0;


    public static ResourceKey IconHorizontalSpacingKey
    {
        get
        {
            _cacheIconHorizontalSpacing ??= CreateInstance(SystemResourceKeyID.IconHorizontalSpacing);

            return _cacheIconHorizontalSpacing;
        }
    }

    public static ResourceKey IconVerticalSpacingKey
    {
        get
        {
            _cacheIconVerticalSpacing ??= CreateInstance(SystemResourceKeyID.IconVerticalSpacing);

            return _cacheIconVerticalSpacing;
        }
    }

    public static ResourceKey IconTitleWrapKey
    {
        get
        {
            _cacheIconTitleWrap ??= CreateInstance(SystemResourceKeyID.IconTitleWrap);

            return _cacheIconTitleWrap;
        }
    }


    public static bool KeyboardCues
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.KeyboardCues])
                {
                    _cacheValid[(int)CacheSlot.KeyboardCues] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETKEYBOARDCUES, 0,
                            ref _keyboardCues, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.KeyboardCues] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _keyboardCues;
        }
    }

    public static int KeyboardDelay
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.KeyboardDelay])
                {
                    _cacheValid[(int)CacheSlot.KeyboardDelay] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETKEYBOARDDELAY, 0,
                            ref _keyboardDelay, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.KeyboardDelay] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _keyboardDelay;
        }
    }

    public static bool KeyboardPreference
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.KeyboardPreference])
                {
                    _cacheValid[(int)CacheSlot.KeyboardPreference] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETKEYBOARDPREF, 0,
                            ref _keyboardPref, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.KeyboardPreference] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _keyboardPref;
        }
    }

    public static int KeyboardSpeed
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.KeyboardSpeed])
                {
                    _cacheValid[(int)CacheSlot.KeyboardSpeed] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETKEYBOARDSPEED, 0,
                            ref _keyboardSpeed, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.KeyboardSpeed] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _keyboardSpeed;
        }
    }

    public static bool SnapToDefaultButton
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.SnapToDefaultButton])
                {
                    _cacheValid[(int)CacheSlot.SnapToDefaultButton] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETSNAPTODEFBUTTON, 0,
                            ref _snapToDefButton, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.SnapToDefaultButton] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _snapToDefButton;
        }
    }

    public static int WheelScrollLines
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.WheelScrollLines])
                {
                    _cacheValid[(int)CacheSlot.WheelScrollLines] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETWHEELSCROLLLINES, 0,
                            ref _wheelScrollLines, 0))
                    {
#if WPF_XPLAT
                        if (_wheelScrollLines <= 0)
                            _wheelScrollLines = 3;
#endif
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.WheelScrollLines] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _wheelScrollLines;
        }
    }

    public static TimeSpan MouseHoverTime => TimeSpan.FromMilliseconds(MouseHoverTimeMilliseconds);

    internal static int MouseHoverTimeMilliseconds
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MouseHoverTime])
                {
                    _cacheValid[(int)CacheSlot.MouseHoverTime] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETMOUSEHOVERTIME, 0,
                            ref _mouseHoverTime, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.MouseHoverTime] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _mouseHoverTime;
        }
    }

    public static double MouseHoverHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MouseHoverHeight])
                {
                    _cacheValid[(int)CacheSlot.MouseHoverHeight] = true;

                    var mouseHoverHeight = 0;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETMOUSEHOVERHEIGHT, 0,
                            ref mouseHoverHeight, 0))
                    {
                        _mouseHoverHeight = ConvertPixel(mouseHoverHeight);
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.MouseHoverHeight] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _mouseHoverHeight;
        }
    }

    public static double MouseHoverWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MouseHoverWidth])
                {
                    _cacheValid[(int)CacheSlot.MouseHoverWidth] = true;

                    var mouseHoverWidth = 0;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETMOUSEHOVERWIDTH, 0,
                            ref mouseHoverWidth, 0))
                    {
                        _mouseHoverWidth = ConvertPixel(mouseHoverWidth);
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.MouseHoverWidth] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _mouseHoverWidth;
        }
    }


    public static ResourceKey KeyboardCuesKey
    {
        get
        {
            _cacheKeyboardCues ??= CreateInstance(SystemResourceKeyID.KeyboardCues);

            return _cacheKeyboardCues;
        }
    }

    public static ResourceKey KeyboardDelayKey
    {
        get
        {
            _cacheKeyboardDelay ??= CreateInstance(SystemResourceKeyID.KeyboardDelay);

            return _cacheKeyboardDelay;
        }
    }

    public static ResourceKey KeyboardPreferenceKey
    {
        get
        {
            _cacheKeyboardPreference ??= CreateInstance(SystemResourceKeyID.KeyboardPreference);

            return _cacheKeyboardPreference;
        }
    }

    public static ResourceKey KeyboardSpeedKey
    {
        get
        {
            _cacheKeyboardSpeed ??= CreateInstance(SystemResourceKeyID.KeyboardSpeed);

            return _cacheKeyboardSpeed;
        }
    }

    public static ResourceKey SnapToDefaultButtonKey
    {
        get
        {
            _cacheSnapToDefaultButton ??= CreateInstance(SystemResourceKeyID.SnapToDefaultButton);

            return _cacheSnapToDefaultButton;
        }
    }

    public static ResourceKey WheelScrollLinesKey
    {
        get
        {
            _cacheWheelScrollLines ??= CreateInstance(SystemResourceKeyID.WheelScrollLines);

            return _cacheWheelScrollLines;
        }
    }

    public static ResourceKey MouseHoverTimeKey
    {
        get
        {
            _cacheMouseHoverTime ??= CreateInstance(SystemResourceKeyID.MouseHoverTime);

            return _cacheMouseHoverTime;
        }
    }

    public static ResourceKey MouseHoverHeightKey
    {
        get
        {
            _cacheMouseHoverHeight ??= CreateInstance(SystemResourceKeyID.MouseHoverHeight);

            return _cacheMouseHoverHeight;
        }
    }

    public static ResourceKey MouseHoverWidthKey
    {
        get
        {
            _cacheMouseHoverWidth ??= CreateInstance(SystemResourceKeyID.MouseHoverWidth);

            return _cacheMouseHoverWidth;
        }
    }


    public static bool MenuDropAlignment
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MenuDropAlignment])
                {
                    _cacheValid[(int)CacheSlot.MenuDropAlignment] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETMENUDROPALIGNMENT, 0,
                            ref _menuDropAlignment, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.MenuDropAlignment] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _menuDropAlignment;
        }
    }

    public static bool MenuFade
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MenuFade])
                {
                    _cacheValid[(int)CacheSlot.MenuFade] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETMENUFADE, 0, ref _menuFade, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.MenuFade] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _menuFade;
        }
    }

    public static int MenuShowDelay
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MenuShowDelay])
                {
                    _cacheValid[(int)CacheSlot.MenuShowDelay] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETMENUSHOWDELAY, 0,
                            ref _menuShowDelay, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.MenuShowDelay] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _menuShowDelay;
        }
    }


    public static ResourceKey MenuDropAlignmentKey
    {
        get
        {
            _cacheMenuDropAlignment ??= CreateInstance(SystemResourceKeyID.MenuDropAlignment);

            return _cacheMenuDropAlignment;
        }
    }

    public static ResourceKey MenuFadeKey
    {
        get
        {
            _cacheMenuFade ??= CreateInstance(SystemResourceKeyID.MenuFade);

            return _cacheMenuFade;
        }
    }

    public static ResourceKey MenuShowDelayKey
    {
        get
        {
            _cacheMenuShowDelay ??= CreateInstance(SystemResourceKeyID.MenuShowDelay);

            return _cacheMenuShowDelay;
        }
    }


    public static PopupAnimation ComboBoxPopupAnimation
    {
        get
        {
            if (ComboBoxAnimation) return PopupAnimation.Slide;

            return PopupAnimation.None;
        }
    }


    public static bool ComboBoxAnimation
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ComboBoxAnimation])
                {
                    _cacheValid[(int)CacheSlot.ComboBoxAnimation] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETCOMBOBOXANIMATION, 0,
                            ref _comboBoxAnimation, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.ComboBoxAnimation] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _comboBoxAnimation;
        }
    }

    public static bool ClientAreaAnimation
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ClientAreaAnimation])
                {
                    _cacheValid[(int)CacheSlot.ClientAreaAnimation] = true;

                    // This parameter is only available on Windows Versions >= 0x0600 (Vista)
                    if (Environment.OSVersion.Version.Major >= 6)
                    {
                        if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETCLIENTAREAANIMATION, 0,
                                ref _clientAreaAnimation, 0))
                        {
                        }
                        else
                        {
                            _cacheValid[(int)CacheSlot.ClientAreaAnimation] = false;
                            throw new Win32Exception();
                        }
                    }
                    else // Windows XP, assume value is true
                    {
                        _clientAreaAnimation = true;
                    }
                }
            }

            return _clientAreaAnimation;
        }
    }

    public static bool CursorShadow
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.CursorShadow])
                {
                    _cacheValid[(int)CacheSlot.CursorShadow] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETCURSORSHADOW, 0,
                            ref _cursorShadow, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.CursorShadow] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _cursorShadow;
        }
    }

    public static bool GradientCaptions
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.GradientCaptions])
                {
                    _cacheValid[(int)CacheSlot.GradientCaptions] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETGRADIENTCAPTIONS, 0,
                            ref _gradientCaptions, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.GradientCaptions] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _gradientCaptions;
        }
    }

    public static bool HotTracking
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.HotTracking])
                {
                    _cacheValid[(int)CacheSlot.HotTracking] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETHOTTRACKING, 0, ref _hotTracking,
                            0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.HotTracking] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _hotTracking;
        }
    }

    public static bool ListBoxSmoothScrolling
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ListBoxSmoothScrolling])
                {
                    _cacheValid[(int)CacheSlot.ListBoxSmoothScrolling] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETLISTBOXSMOOTHSCROLLING, 0,
                            ref _listBoxSmoothScrolling, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.ListBoxSmoothScrolling] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _listBoxSmoothScrolling;
        }
    }

    public static PopupAnimation MenuPopupAnimation
    {
        get
        {
            if (MenuAnimation)
            {
                if (MenuFade) return PopupAnimation.Fade;

                return PopupAnimation.Scroll;
            }

            return PopupAnimation.None;
        }
    }

    public static bool MenuAnimation
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MenuAnimation])
                {
                    _cacheValid[(int)CacheSlot.MenuAnimation] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETMENUANIMATION, 0,
                            ref _menuAnimation, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.MenuAnimation] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _menuAnimation;
        }
    }

    public static bool SelectionFade
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.SelectionFade])
                {
                    _cacheValid[(int)CacheSlot.SelectionFade] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETSELECTIONFADE, 0,
                            ref _selectionFade, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.SelectionFade] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _selectionFade;
        }
    }

    public static bool StylusHotTracking
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.StylusHotTracking])
                {
                    _cacheValid[(int)CacheSlot.StylusHotTracking] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETSTYLUSHOTTRACKING, 0,
                            ref _stylusHotTracking, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.StylusHotTracking] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _stylusHotTracking;
        }
    }

    public static PopupAnimation ToolTipPopupAnimation
    {
        get
        {
            // Win32 ToolTips do not appear to scroll, only fade
            if (ToolTipAnimation && ToolTipFade) return PopupAnimation.Fade;

            return PopupAnimation.None;
        }
    }

    public static bool ToolTipAnimation
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ToolTipAnimation])
                {
                    _cacheValid[(int)CacheSlot.ToolTipAnimation] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETTOOLTIPANIMATION, 0,
                            ref _toolTipAnimation, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.ToolTipAnimation] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _toolTipAnimation;
        }
    }

    public static bool ToolTipFade
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ToolTipFade])
                {
                    _cacheValid[(int)CacheSlot.ToolTipFade] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETTOOLTIPFADE, 0, ref _tooltipFade,
                            0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.ToolTipFade] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _tooltipFade;
        }
    }

    public static bool UIEffects
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.UIEffects])
                {
                    _cacheValid[(int)CacheSlot.UIEffects] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETUIEFFECTS, 0, ref _uiEffects, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.UIEffects] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _uiEffects;
        }
    }


    public static ResourceKey ComboBoxAnimationKey
    {
        get
        {
            _cacheComboBoxAnimation ??= CreateInstance(SystemResourceKeyID.ComboBoxAnimation);

            return _cacheComboBoxAnimation;
        }
    }

    public static ResourceKey ClientAreaAnimationKey
    {
        get
        {
            _cacheClientAreaAnimation ??= CreateInstance(SystemResourceKeyID.ClientAreaAnimation);

            return _cacheClientAreaAnimation;
        }
    }

    public static ResourceKey CursorShadowKey
    {
        get
        {
            _cacheCursorShadow ??= CreateInstance(SystemResourceKeyID.CursorShadow);

            return _cacheCursorShadow;
        }
    }

    public static ResourceKey GradientCaptionsKey
    {
        get
        {
            _cacheGradientCaptions ??= CreateInstance(SystemResourceKeyID.GradientCaptions);

            return _cacheGradientCaptions;
        }
    }

    public static ResourceKey HotTrackingKey
    {
        get
        {
            _cacheHotTracking ??= CreateInstance(SystemResourceKeyID.HotTracking);

            return _cacheHotTracking;
        }
    }

    public static ResourceKey ListBoxSmoothScrollingKey
    {
        get
        {
            _cacheListBoxSmoothScrolling ??= CreateInstance(SystemResourceKeyID.ListBoxSmoothScrolling);

            return _cacheListBoxSmoothScrolling;
        }
    }

    public static ResourceKey MenuAnimationKey
    {
        get
        {
            _cacheMenuAnimation ??= CreateInstance(SystemResourceKeyID.MenuAnimation);

            return _cacheMenuAnimation;
        }
    }

    public static ResourceKey SelectionFadeKey
    {
        get
        {
            _cacheSelectionFade ??= CreateInstance(SystemResourceKeyID.SelectionFade);

            return _cacheSelectionFade;
        }
    }

    public static ResourceKey StylusHotTrackingKey
    {
        get
        {
            _cacheStylusHotTracking ??= CreateInstance(SystemResourceKeyID.StylusHotTracking);

            return _cacheStylusHotTracking;
        }
    }

    public static ResourceKey ToolTipAnimationKey
    {
        get
        {
            _cacheToolTipAnimation ??= CreateInstance(SystemResourceKeyID.ToolTipAnimation);

            return _cacheToolTipAnimation;
        }
    }

    public static ResourceKey ToolTipFadeKey
    {
        get
        {
            _cacheToolTipFade ??= CreateInstance(SystemResourceKeyID.ToolTipFade);

            return _cacheToolTipFade;
        }
    }

    public static ResourceKey UIEffectsKey
    {
        get
        {
            _cacheUIEffects ??= CreateInstance(SystemResourceKeyID.UIEffects);

            return _cacheUIEffects;
        }
    }

    public static ResourceKey ComboBoxPopupAnimationKey
    {
        get
        {
            _cacheComboBoxPopupAnimation ??= CreateInstance(SystemResourceKeyID.ComboBoxPopupAnimation);

            return _cacheComboBoxPopupAnimation;
        }
    }

    public static ResourceKey MenuPopupAnimationKey
    {
        get
        {
            _cacheMenuPopupAnimation ??= CreateInstance(SystemResourceKeyID.MenuPopupAnimation);

            return _cacheMenuPopupAnimation;
        }
    }

    public static ResourceKey ToolTipPopupAnimationKey
    {
        get
        {
            _cacheToolTipPopupAnimation ??= CreateInstance(SystemResourceKeyID.ToolTipPopupAnimation);

            return _cacheToolTipPopupAnimation;
        }
    }


    public static bool MinimizeAnimation
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MinimizeAnimation])
                {
                    _cacheValid[(int)CacheSlot.MinimizeAnimation] = true;

                    NativeMethods.ANIMATIONINFO animInfo = new();

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETANIMATION, animInfo.cbSize,
                            animInfo, 0))
                    {
                        _minAnimation = animInfo.iMinAnimate != 0;
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.MinimizeAnimation] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _minAnimation;
        }
    }

    public static int Border
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.Border])
                {
                    _cacheValid[(int)CacheSlot.Border] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETBORDER, 0, ref _border, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.Border] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _border;
        }
    }

    public static double CaretWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.CaretWidth])
                {
                    _cacheValid[(int)CacheSlot.CaretWidth] = true;

                    var caretWidth = 0;

#if NEVER
                    // this code would work if the OS treated SPI_GETCARETWIDTH
                    // like all the other metrics, scaling it to the primary monitor's DPI
                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETCARETWIDTH, 0, ref caretWidth, 0))
                    {
                        _caretWidth = ConvertPixel(caretWidth);
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.CaretWidth] = false;
                        throw new Win32Exception();
                    }
#else
                    // the OS doesn't scale SPI_GETCARETWIDTH to the primary monitor's DPI,
                    // so we should not apply the ConvertPixel adjustment.
                    // Call SPI in "unaware" mode;  this ensures we won't break
                    // if the OS decides to "fix" their anomalous behavior.
                    using (DpiUtil.WithDpiAwarenessContext(DpiAwarenessContextValue.Unaware))
                    {
                        if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETCARETWIDTH, 0, ref caretWidth,
                                0))
                        {
                            _caretWidth = caretWidth;
                        }
                        else
                        {
                            _cacheValid[(int)CacheSlot.CaretWidth] = false;
                            throw new Win32Exception();
                        }
                    }
#endif
                }
            }

            return _caretWidth;
        }
    }

    public static bool DragFullWindows
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.DragFullWindows])
                {
                    _cacheValid[(int)CacheSlot.DragFullWindows] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETDRAGFULLWINDOWS, 0,
                            ref _dragFullWindows, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.DragFullWindows] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _dragFullWindows;
        }
    }


    public static int ForegroundFlashCount
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ForegroundFlashCount])
                {
                    _cacheValid[(int)CacheSlot.ForegroundFlashCount] = true;

                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETFOREGROUNDFLASHCOUNT, 0,
                            ref _foregroundFlashCount, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.ForegroundFlashCount] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _foregroundFlashCount;
        }
    }

    internal static NativeMethods.NONCLIENTMETRICS NonClientMetrics
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.NonClientMetrics])
                {
                    _cacheValid[(int)CacheSlot.NonClientMetrics] = true;

                    _ncm = new NativeMethods.NONCLIENTMETRICS();
                    if (UnsafeNativeMethods.SystemParametersInfo(NativeMethods.SPI_GETNONCLIENTMETRICS, _ncm.cbSize,
                            _ncm, 0))
                    {
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.NonClientMetrics] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _ncm;
        }
    }

    public static double BorderWidth => ConvertPixel(NonClientMetrics.iBorderWidth);

    public static double ScrollWidth => ConvertPixel(NonClientMetrics.iScrollWidth);

    public static double ScrollHeight => ConvertPixel(NonClientMetrics.iScrollHeight);

    public static double CaptionWidth => ConvertPixel(NonClientMetrics.iCaptionWidth);

    public static double CaptionHeight => ConvertPixel(NonClientMetrics.iCaptionHeight);

    public static double SmallCaptionWidth => ConvertPixel(NonClientMetrics.iSmCaptionWidth);

    public static double SmallCaptionHeight => ConvertPixel(NonClientMetrics.iSmCaptionHeight);

    public static double MenuWidth => ConvertPixel(NonClientMetrics.iMenuWidth);

    public static double MenuHeight => ConvertPixel(NonClientMetrics.iMenuHeight);


    public static ResourceKey MinimizeAnimationKey
    {
        get
        {
            _cacheMinimizeAnimation ??= CreateInstance(SystemResourceKeyID.MinimizeAnimation);

            return _cacheMinimizeAnimation;
        }
    }

    public static ResourceKey BorderKey
    {
        get
        {
            _cacheBorder ??= CreateInstance(SystemResourceKeyID.Border);

            return _cacheBorder;
        }
    }

    public static ResourceKey CaretWidthKey
    {
        get
        {
            _cacheCaretWidth ??= CreateInstance(SystemResourceKeyID.CaretWidth);

            return _cacheCaretWidth;
        }
    }

    public static ResourceKey ForegroundFlashCountKey
    {
        get
        {
            _cacheForegroundFlashCount ??= CreateInstance(SystemResourceKeyID.ForegroundFlashCount);

            return _cacheForegroundFlashCount;
        }
    }

    public static ResourceKey DragFullWindowsKey
    {
        get
        {
            _cacheDragFullWindows ??= CreateInstance(SystemResourceKeyID.DragFullWindows);

            return _cacheDragFullWindows;
        }
    }

    public static ResourceKey BorderWidthKey
    {
        get
        {
            _cacheBorderWidth ??= CreateInstance(SystemResourceKeyID.BorderWidth);

            return _cacheBorderWidth;
        }
    }

    public static ResourceKey ScrollWidthKey
    {
        get
        {
            _cacheScrollWidth ??= CreateInstance(SystemResourceKeyID.ScrollWidth);

            return _cacheScrollWidth;
        }
    }

    public static ResourceKey ScrollHeightKey
    {
        get
        {
            _cacheScrollHeight ??= CreateInstance(SystemResourceKeyID.ScrollHeight);

            return _cacheScrollHeight;
        }
    }

    public static ResourceKey CaptionWidthKey
    {
        get
        {
            _cacheCaptionWidth ??= CreateInstance(SystemResourceKeyID.CaptionWidth);

            return _cacheCaptionWidth;
        }
    }

    public static ResourceKey CaptionHeightKey
    {
        get
        {
            _cacheCaptionHeight ??= CreateInstance(SystemResourceKeyID.CaptionHeight);

            return _cacheCaptionHeight;
        }
    }

    public static ResourceKey SmallCaptionWidthKey
    {
        get
        {
            _cacheSmallCaptionWidth ??= CreateInstance(SystemResourceKeyID.SmallCaptionWidth);

            return _cacheSmallCaptionWidth;
        }
    }

    public static ResourceKey MenuWidthKey
    {
        get
        {
            _cacheMenuWidth ??= CreateInstance(SystemResourceKeyID.MenuWidth);

            return _cacheMenuWidth;
        }
    }

    public static ResourceKey MenuHeightKey
    {
        get
        {
            _cacheMenuHeight ??= CreateInstance(SystemResourceKeyID.MenuHeight);

            return _cacheMenuHeight;
        }
    }


    public static double ThinHorizontalBorderHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ThinHorizontalBorderHeight])
                {
                    _cacheValid[(int)CacheSlot.ThinHorizontalBorderHeight] = true;
                    _thinHorizontalBorderHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXBORDER));
                }
            }

            return _thinHorizontalBorderHeight;
        }
    }

    public static double ThinVerticalBorderWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ThinVerticalBorderWidth])
                {
                    _cacheValid[(int)CacheSlot.ThinVerticalBorderWidth] = true;
                    _thinVerticalBorderWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYBORDER));
                }
            }

            return _thinVerticalBorderWidth;
        }
    }

    public static double CursorWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.CursorWidth])
                {
                    _cacheValid[(int)CacheSlot.CursorWidth] = true;
                    _cursorWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXCURSOR));
                }
            }

            return _cursorWidth;
        }
    }

    public static double CursorHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.CursorHeight])
                {
                    _cacheValid[(int)CacheSlot.CursorHeight] = true;
                    _cursorHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYCURSOR));
                }
            }

            return _cursorHeight;
        }
    }

    public static double ThickHorizontalBorderHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ThickHorizontalBorderHeight])
                {
                    _cacheValid[(int)CacheSlot.ThickHorizontalBorderHeight] = true;
                    _thickHorizontalBorderHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXEDGE));
                }
            }

            return _thickHorizontalBorderHeight;
        }
    }

    public static double ThickVerticalBorderWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ThickVerticalBorderWidth])
                {
                    _cacheValid[(int)CacheSlot.ThickVerticalBorderWidth] = true;
                    _thickVerticalBorderWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYEDGE));
                }
            }

            return _thickVerticalBorderWidth;
        }
    }

    public static double MinimumHorizontalDragDistance
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MinimumHorizontalDragDistance])
                {
                    _cacheValid[(int)CacheSlot.MinimumHorizontalDragDistance] = true;
                    _minimumHorizontalDragDistance = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXDRAG));
                }
            }

            return _minimumHorizontalDragDistance;
        }
    }

    public static double MinimumVerticalDragDistance
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MinimumVerticalDragDistance])
                {
                    _cacheValid[(int)CacheSlot.MinimumVerticalDragDistance] = true;
                    _minimumVerticalDragDistance = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYDRAG));
                }
            }

            return _minimumVerticalDragDistance;
        }
    }

    public static double FixedFrameHorizontalBorderHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.FixedFrameHorizontalBorderHeight])
                {
                    _cacheValid[(int)CacheSlot.FixedFrameHorizontalBorderHeight] = true;
                    _fixedFrameHorizontalBorderHeight =
                        ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXFIXEDFRAME));
                }
            }

            return _fixedFrameHorizontalBorderHeight;
        }
    }

    public static double FixedFrameVerticalBorderWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.FixedFrameVerticalBorderWidth])
                {
                    _cacheValid[(int)CacheSlot.FixedFrameVerticalBorderWidth] = true;
                    _fixedFrameVerticalBorderWidth =
                        ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYFIXEDFRAME));
                }
            }

            return _fixedFrameVerticalBorderWidth;
        }
    }

    public static double FocusHorizontalBorderHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.FocusHorizontalBorderHeight])
                {
                    _cacheValid[(int)CacheSlot.FocusHorizontalBorderHeight] = true;
                    _focusHorizontalBorderHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXFOCUSBORDER));
                }
            }

            return _focusHorizontalBorderHeight;
        }
    }

    public static double FocusVerticalBorderWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.FocusVerticalBorderWidth])
                {
                    _cacheValid[(int)CacheSlot.FocusVerticalBorderWidth] = true;
                    _focusVerticalBorderWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYFOCUSBORDER));
                }
            }

            return _focusVerticalBorderWidth;
        }
    }

    public static double FullPrimaryScreenWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.FullPrimaryScreenWidth])
                {
                    _cacheValid[(int)CacheSlot.FullPrimaryScreenWidth] = true;
                    _fullPrimaryScreenWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXFULLSCREEN));
                }
            }

            return _fullPrimaryScreenWidth;
        }
    }

    public static double FullPrimaryScreenHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.FullPrimaryScreenHeight])
                {
                    _cacheValid[(int)CacheSlot.FullPrimaryScreenHeight] = true;
                    _fullPrimaryScreenHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYFULLSCREEN));
                }
            }

            return _fullPrimaryScreenHeight;
        }
    }

    public static double HorizontalScrollBarButtonWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.HorizontalScrollBarButtonWidth])
                {
                    _cacheValid[(int)CacheSlot.HorizontalScrollBarButtonWidth] = true;
                    _horizontalScrollBarButtonWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXHSCROLL));
                }
            }

            return _horizontalScrollBarButtonWidth;
        }
    }

    public static double HorizontalScrollBarHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.HorizontalScrollBarHeight])
                {
                    _cacheValid[(int)CacheSlot.HorizontalScrollBarHeight] = true;
                    _horizontalScrollBarHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYHSCROLL));
                }
            }

            return _horizontalScrollBarHeight;
        }
    }

    public static double HorizontalScrollBarThumbWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.HorizontalScrollBarThumbWidth])
                {
                    _cacheValid[(int)CacheSlot.HorizontalScrollBarThumbWidth] = true;
                    _horizontalScrollBarThumbWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXHTHUMB));
                }
            }

            return _horizontalScrollBarThumbWidth;
        }
    }

    public static double IconWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IconWidth])
                {
                    _cacheValid[(int)CacheSlot.IconWidth] = true;
                    _iconWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXICON));
                }
            }

            return _iconWidth;
        }
    }

    public static double IconHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IconHeight])
                {
                    _cacheValid[(int)CacheSlot.IconHeight] = true;
                    _iconHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYICON));
                }
            }

            return _iconHeight;
        }
    }

    public static double IconGridWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IconGridWidth])
                {
                    _cacheValid[(int)CacheSlot.IconGridWidth] = true;
                    _iconGridWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXICONSPACING));
                }
            }

            return _iconGridWidth;
        }
    }

    public static double IconGridHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IconGridHeight])
                {
                    _cacheValid[(int)CacheSlot.IconGridHeight] = true;
                    _iconGridHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYICONSPACING));
                }
            }

            return _iconGridHeight;
        }
    }

    public static double MaximizedPrimaryScreenWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MaximizedPrimaryScreenWidth])
                {
                    _cacheValid[(int)CacheSlot.MaximizedPrimaryScreenWidth] = true;
                    _maximizedPrimaryScreenWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXMAXIMIZED));
                }
            }

            return _maximizedPrimaryScreenWidth;
        }
    }

    public static double MaximizedPrimaryScreenHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MaximizedPrimaryScreenHeight])
                {
                    _cacheValid[(int)CacheSlot.MaximizedPrimaryScreenHeight] = true;
                    _maximizedPrimaryScreenHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYMAXIMIZED));
                }
            }

            return _maximizedPrimaryScreenHeight;
        }
    }

    public static double MaximumWindowTrackWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MaximumWindowTrackWidth])
                {
                    _cacheValid[(int)CacheSlot.MaximumWindowTrackWidth] = true;
                    _maximumWindowTrackWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXMAXTRACK));
                }
            }

            return _maximumWindowTrackWidth;
        }
    }

    public static double MaximumWindowTrackHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MaximumWindowTrackHeight])
                {
                    _cacheValid[(int)CacheSlot.MaximumWindowTrackHeight] = true;
                    _maximumWindowTrackHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYMAXTRACK));
                }
            }

            return _maximumWindowTrackHeight;
        }
    }

    public static double MenuCheckmarkWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MenuCheckmarkWidth])
                {
                    _cacheValid[(int)CacheSlot.MenuCheckmarkWidth] = true;
                    _menuCheckmarkWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXMENUCHECK));
                }
            }

            return _menuCheckmarkWidth;
        }
    }

    public static double MenuCheckmarkHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MenuCheckmarkHeight])
                {
                    _cacheValid[(int)CacheSlot.MenuCheckmarkHeight] = true;
                    _menuCheckmarkHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYMENUCHECK));
                }
            }

            return _menuCheckmarkHeight;
        }
    }

    public static double MenuButtonWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MenuButtonWidth])
                {
                    _cacheValid[(int)CacheSlot.MenuButtonWidth] = true;
                    _menuButtonWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXMENUSIZE));
                }
            }

            return _menuButtonWidth;
        }
    }

    public static double MenuButtonHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MenuButtonHeight])
                {
                    _cacheValid[(int)CacheSlot.MenuButtonHeight] = true;
                    _menuButtonHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYMENUSIZE));
                }
            }

            return _menuButtonHeight;
        }
    }

    public static double MinimumWindowWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MinimumWindowWidth])
                {
                    _cacheValid[(int)CacheSlot.MinimumWindowWidth] = true;
                    _minimumWindowWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXMIN));
                }
            }

            return _minimumWindowWidth;
        }
    }

    public static double MinimumWindowHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MinimumWindowHeight])
                {
                    _cacheValid[(int)CacheSlot.MinimumWindowHeight] = true;
                    _minimumWindowHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYMIN));
                }
            }

            return _minimumWindowHeight;
        }
    }

    public static double MinimizedWindowWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MinimizedWindowWidth])
                {
                    _cacheValid[(int)CacheSlot.MinimizedWindowWidth] = true;
                    _minimizedWindowWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXMINIMIZED));
                }
            }

            return _minimizedWindowWidth;
        }
    }

    public static double MinimizedWindowHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MinimizedWindowHeight])
                {
                    _cacheValid[(int)CacheSlot.MinimizedWindowHeight] = true;
                    _minimizedWindowHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYMINIMIZED));
                }
            }

            return _minimizedWindowHeight;
        }
    }

    public static double MinimizedGridWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MinimizedGridWidth])
                {
                    _cacheValid[(int)CacheSlot.MinimizedGridWidth] = true;
                    _minimizedGridWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXMINSPACING));
                }
            }

            return _minimizedGridWidth;
        }
    }

    public static double MinimizedGridHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MinimizedGridHeight])
                {
                    _cacheValid[(int)CacheSlot.MinimizedGridHeight] = true;
                    _minimizedGridHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYMINSPACING));
                }
            }

            return _minimizedGridHeight;
        }
    }

    public static double MinimumWindowTrackWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MinimumWindowTrackWidth])
                {
                    _cacheValid[(int)CacheSlot.MinimumWindowTrackWidth] = true;
                    _minimumWindowTrackWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXMINTRACK));
                }
            }

            return _minimumWindowTrackWidth;
        }
    }

    public static double MinimumWindowTrackHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MinimumWindowTrackHeight])
                {
                    _cacheValid[(int)CacheSlot.MinimumWindowTrackHeight] = true;
                    _minimumWindowTrackHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYMINTRACK));
                }
            }

            return _minimumWindowTrackHeight;
        }
    }

    public static double PrimaryScreenWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.PrimaryScreenWidth])
                {
                    _cacheValid[(int)CacheSlot.PrimaryScreenWidth] = true;
                    _primaryScreenWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXSCREEN));
                }
            }

            return _primaryScreenWidth;
        }
    }

    public static double PrimaryScreenHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.PrimaryScreenHeight])
                {
                    _cacheValid[(int)CacheSlot.PrimaryScreenHeight] = true;
                    _primaryScreenHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYSCREEN));
                }
            }

            return _primaryScreenHeight;
        }
    }

    public static double WindowCaptionButtonWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.WindowCaptionButtonWidth])
                {
                    _cacheValid[(int)CacheSlot.WindowCaptionButtonWidth] = true;
                    _windowCaptionButtonWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXSIZE));
                }
            }

            return _windowCaptionButtonWidth;
        }
    }

    public static double WindowCaptionButtonHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.WindowCaptionButtonHeight])
                {
                    _cacheValid[(int)CacheSlot.WindowCaptionButtonHeight] = true;
                    _windowCaptionButtonHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYSIZE));
                }
            }

            return _windowCaptionButtonHeight;
        }
    }

    public static double ResizeFrameHorizontalBorderHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ResizeFrameHorizontalBorderHeight])
                {
                    _cacheValid[(int)CacheSlot.ResizeFrameHorizontalBorderHeight] = true;
                    _resizeFrameHorizontalBorderHeight =
                        ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXSIZEFRAME));
                }
            }

            return _resizeFrameHorizontalBorderHeight;
        }
    }

    public static double ResizeFrameVerticalBorderWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ResizeFrameVerticalBorderWidth])
                {
                    _cacheValid[(int)CacheSlot.ResizeFrameVerticalBorderWidth] = true;
                    _resizeFrameVerticalBorderWidth =
                        ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYSIZEFRAME));
                }
            }

            return _resizeFrameVerticalBorderWidth;
        }
    }

    public static double SmallIconWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.SmallIconWidth])
                {
                    _cacheValid[(int)CacheSlot.SmallIconWidth] = true;
                    _smallIconWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXSMICON));
                }
            }

            return _smallIconWidth;
        }
    }

    public static double SmallIconHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.SmallIconHeight])
                {
                    _cacheValid[(int)CacheSlot.SmallIconHeight] = true;
                    _smallIconHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYSMICON));
                }
            }

            return _smallIconHeight;
        }
    }

    public static double SmallWindowCaptionButtonWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.SmallWindowCaptionButtonWidth])
                {
                    _cacheValid[(int)CacheSlot.SmallWindowCaptionButtonWidth] = true;
                    _smallWindowCaptionButtonWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXSMSIZE));
                }
            }

            return _smallWindowCaptionButtonWidth;
        }
    }

    public static double SmallWindowCaptionButtonHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.SmallWindowCaptionButtonHeight])
                {
                    _cacheValid[(int)CacheSlot.SmallWindowCaptionButtonHeight] = true;
                    _smallWindowCaptionButtonHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYSMSIZE));
                }
            }

            return _smallWindowCaptionButtonHeight;
        }
    }

    public static double VirtualScreenWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.VirtualScreenWidth])
                {
                    _cacheValid[(int)CacheSlot.VirtualScreenWidth] = true;
                    _virtualScreenWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXVIRTUALSCREEN));
                }
            }

            return _virtualScreenWidth;
        }
    }

    public static double VirtualScreenHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.VirtualScreenHeight])
                {
                    _cacheValid[(int)CacheSlot.VirtualScreenHeight] = true;
                    _virtualScreenHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYVIRTUALSCREEN));
                }
            }

            return _virtualScreenHeight;
        }
    }

    public static double VerticalScrollBarWidth
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.VerticalScrollBarWidth])
                {
                    _cacheValid[(int)CacheSlot.VerticalScrollBarWidth] = true;
                    _verticalScrollBarWidth = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CXVSCROLL));
                }
            }

            return _verticalScrollBarWidth;
        }
    }

    public static double VerticalScrollBarButtonHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.VerticalScrollBarButtonHeight])
                {
                    _cacheValid[(int)CacheSlot.VerticalScrollBarButtonHeight] = true;
                    _verticalScrollBarButtonHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYVSCROLL));
                }
            }

            return _verticalScrollBarButtonHeight;
        }
    }

    public static double WindowCaptionHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.WindowCaptionHeight])
                {
                    _cacheValid[(int)CacheSlot.WindowCaptionHeight] = true;
                    _windowCaptionHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYCAPTION));
                }
            }

            return _windowCaptionHeight;
        }
    }

    public static double KanjiWindowHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.KanjiWindowHeight])
                {
                    _cacheValid[(int)CacheSlot.KanjiWindowHeight] = true;
                    _kanjiWindowHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYKANJIWINDOW));
                }
            }

            return _kanjiWindowHeight;
        }
    }

    public static double MenuBarHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.MenuBarHeight])
                {
                    _cacheValid[(int)CacheSlot.MenuBarHeight] = true;
                    _menuBarHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYMENU));
                }
            }

            return _menuBarHeight;
        }
    }

    public static double VerticalScrollBarThumbHeight
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.VerticalScrollBarThumbHeight])
                {
                    _cacheValid[(int)CacheSlot.VerticalScrollBarThumbHeight] = true;
                    _verticalScrollBarThumbHeight = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.CYVTHUMB));
                }
            }

            return _verticalScrollBarThumbHeight;
        }
    }

    public static bool IsImmEnabled
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IsImmEnabled])
                {
                    _cacheValid[(int)CacheSlot.IsImmEnabled] = true;
                    _isImmEnabled = UnsafeNativeMethods.GetSystemMetrics(SM.IMMENABLED) != 0;
                }
            }

            return _isImmEnabled;
        }
    }

    public static bool IsMediaCenter
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IsMediaCenter])
                {
                    _cacheValid[(int)CacheSlot.IsMediaCenter] = true;
                    _isMediaCenter = UnsafeNativeMethods.GetSystemMetrics(SM.MEDIACENTER) != 0;
                }
            }

            return _isMediaCenter;
        }
    }

    public static bool IsMenuDropRightAligned
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IsMenuDropRightAligned])
                {
                    _cacheValid[(int)CacheSlot.IsMenuDropRightAligned] = true;
                    _isMenuDropRightAligned = UnsafeNativeMethods.GetSystemMetrics(SM.MENUDROPALIGNMENT) != 0;
                }
            }

            return _isMenuDropRightAligned;
        }
    }

    public static bool IsMiddleEastEnabled
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IsMiddleEastEnabled])
                {
                    _cacheValid[(int)CacheSlot.IsMiddleEastEnabled] = true;
                    _isMiddleEastEnabled = UnsafeNativeMethods.GetSystemMetrics(SM.MIDEASTENABLED) != 0;
                }
            }

            return _isMiddleEastEnabled;
        }
    }

    public static bool IsMousePresent
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IsMousePresent])
                {
                    _cacheValid[(int)CacheSlot.IsMousePresent] = true;
                    _isMousePresent = UnsafeNativeMethods.GetSystemMetrics(SM.MOUSEPRESENT) != 0;
                }
            }

            return _isMousePresent;
        }
    }

    public static bool IsMouseWheelPresent
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IsMouseWheelPresent])
                {
                    _cacheValid[(int)CacheSlot.IsMouseWheelPresent] = true;
                    _isMouseWheelPresent = UnsafeNativeMethods.GetSystemMetrics(SM.MOUSEWHEELPRESENT) != 0;
                }
            }

            return _isMouseWheelPresent;
        }
    }

    public static bool IsPenWindows
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IsPenWindows])
                {
                    _cacheValid[(int)CacheSlot.IsPenWindows] = true;
                    _isPenWindows = UnsafeNativeMethods.GetSystemMetrics(SM.PENWINDOWS) != 0;
                }
            }

            return _isPenWindows;
        }
    }

    public static bool IsRemotelyControlled
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IsRemotelyControlled])
                {
                    _cacheValid[(int)CacheSlot.IsRemotelyControlled] = true;
                    _isRemotelyControlled = UnsafeNativeMethods.GetSystemMetrics(SM.REMOTECONTROL) != 0;
                }
            }

            return _isRemotelyControlled;
        }
    }

    public static bool IsRemoteSession
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IsRemoteSession])
                {
                    _cacheValid[(int)CacheSlot.IsRemoteSession] = true;
                    _isRemoteSession = UnsafeNativeMethods.GetSystemMetrics(SM.REMOTESESSION) != 0;
                }
            }

            return _isRemoteSession;
        }
    }

    public static bool ShowSounds
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.ShowSounds])
                {
                    _cacheValid[(int)CacheSlot.ShowSounds] = true;
                    _showSounds = UnsafeNativeMethods.GetSystemMetrics(SM.SHOWSOUNDS) != 0;
                }
            }

            return _showSounds;
        }
    }

    public static bool IsSlowMachine
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IsSlowMachine])
                {
                    _cacheValid[(int)CacheSlot.IsSlowMachine] = true;
                    _isSlowMachine = UnsafeNativeMethods.GetSystemMetrics(SM.SLOWMACHINE) != 0;
                }
            }

            return _isSlowMachine;
        }
    }

    public static bool SwapButtons
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.SwapButtons])
                {
                    _cacheValid[(int)CacheSlot.SwapButtons] = true;
                    _swapButtons = UnsafeNativeMethods.GetSystemMetrics(SM.SWAPBUTTON) != 0;
                }
            }

            return _swapButtons;
        }
    }

    public static bool IsTabletPC
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IsTabletPC])
                {
                    _cacheValid[(int)CacheSlot.IsTabletPC] = true;
                    _isTabletPC = UnsafeNativeMethods.GetSystemMetrics(SM.TABLETPC) != 0;
                }
            }

            return _isTabletPC;
        }
    }

    public static double VirtualScreenLeft
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.VirtualScreenLeft])
                {
                    _cacheValid[(int)CacheSlot.VirtualScreenLeft] = true;
                    _virtualScreenLeft = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.XVIRTUALSCREEN));
                }
            }

            return _virtualScreenLeft;
        }
    }

    public static double VirtualScreenTop
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.VirtualScreenTop])
                {
                    _cacheValid[(int)CacheSlot.VirtualScreenTop] = true;
                    _virtualScreenTop = ConvertPixel(UnsafeNativeMethods.GetSystemMetrics(SM.YVIRTUALSCREEN));
                }
            }

            return _virtualScreenTop;
        }
    }


    public static ResourceKey ThinHorizontalBorderHeightKey
    {
        get
        {
            _cacheThinHorizontalBorderHeight ??= CreateInstance(SystemResourceKeyID.ThinHorizontalBorderHeight);

            return _cacheThinHorizontalBorderHeight;
        }
    }

    public static ResourceKey ThinVerticalBorderWidthKey
    {
        get
        {
            _cacheThinVerticalBorderWidth ??= CreateInstance(SystemResourceKeyID.ThinVerticalBorderWidth);

            return _cacheThinVerticalBorderWidth;
        }
    }

    public static ResourceKey CursorWidthKey
    {
        get
        {
            _cacheCursorWidth ??= CreateInstance(SystemResourceKeyID.CursorWidth);

            return _cacheCursorWidth;
        }
    }

    public static ResourceKey CursorHeightKey
    {
        get
        {
            _cacheCursorHeight ??= CreateInstance(SystemResourceKeyID.CursorHeight);

            return _cacheCursorHeight;
        }
    }

    public static ResourceKey ThickHorizontalBorderHeightKey
    {
        get
        {
            _cacheThickHorizontalBorderHeight ??= CreateInstance(SystemResourceKeyID.ThickHorizontalBorderHeight);

            return _cacheThickHorizontalBorderHeight;
        }
    }

    public static ResourceKey ThickVerticalBorderWidthKey
    {
        get
        {
            _cacheThickVerticalBorderWidth ??= CreateInstance(SystemResourceKeyID.ThickVerticalBorderWidth);

            return _cacheThickVerticalBorderWidth;
        }
    }

    public static ResourceKey FixedFrameHorizontalBorderHeightKey
    {
        get
        {
            _cacheFixedFrameHorizontalBorderHeight ??=
                CreateInstance(SystemResourceKeyID.FixedFrameHorizontalBorderHeight);

            return _cacheFixedFrameHorizontalBorderHeight;
        }
    }

    public static ResourceKey FixedFrameVerticalBorderWidthKey
    {
        get
        {
            _cacheFixedFrameVerticalBorderWidth ??= CreateInstance(SystemResourceKeyID.FixedFrameVerticalBorderWidth);

            return _cacheFixedFrameVerticalBorderWidth;
        }
    }

    public static ResourceKey FocusHorizontalBorderHeightKey
    {
        get
        {
            _cacheFocusHorizontalBorderHeight ??= CreateInstance(SystemResourceKeyID.FocusHorizontalBorderHeight);

            return _cacheFocusHorizontalBorderHeight;
        }
    }

    public static ResourceKey FocusVerticalBorderWidthKey
    {
        get
        {
            _cacheFocusVerticalBorderWidth ??= CreateInstance(SystemResourceKeyID.FocusVerticalBorderWidth);

            return _cacheFocusVerticalBorderWidth;
        }
    }

    public static ResourceKey FullPrimaryScreenWidthKey
    {
        get
        {
            _cacheFullPrimaryScreenWidth ??= CreateInstance(SystemResourceKeyID.FullPrimaryScreenWidth);

            return _cacheFullPrimaryScreenWidth;
        }
    }

    public static ResourceKey FullPrimaryScreenHeightKey
    {
        get
        {
            _cacheFullPrimaryScreenHeight ??= CreateInstance(SystemResourceKeyID.FullPrimaryScreenHeight);

            return _cacheFullPrimaryScreenHeight;
        }
    }

    public static ResourceKey HorizontalScrollBarButtonWidthKey
    {
        get
        {
            _cacheHorizontalScrollBarButtonWidth ??= CreateInstance(SystemResourceKeyID.HorizontalScrollBarButtonWidth);

            return _cacheHorizontalScrollBarButtonWidth;
        }
    }

    public static ResourceKey HorizontalScrollBarHeightKey
    {
        get
        {
            _cacheHorizontalScrollBarHeight ??= CreateInstance(SystemResourceKeyID.HorizontalScrollBarHeight);

            return _cacheHorizontalScrollBarHeight;
        }
    }

    public static ResourceKey HorizontalScrollBarThumbWidthKey
    {
        get
        {
            _cacheHorizontalScrollBarThumbWidth ??= CreateInstance(SystemResourceKeyID.HorizontalScrollBarThumbWidth);

            return _cacheHorizontalScrollBarThumbWidth;
        }
    }

    public static ResourceKey IconWidthKey
    {
        get
        {
            _cacheIconWidth ??= CreateInstance(SystemResourceKeyID.IconWidth);

            return _cacheIconWidth;
        }
    }

    public static ResourceKey IconHeightKey
    {
        get
        {
            _cacheIconHeight ??= CreateInstance(SystemResourceKeyID.IconHeight);

            return _cacheIconHeight;
        }
    }

    public static ResourceKey IconGridWidthKey
    {
        get
        {
            _cacheIconGridWidth ??= CreateInstance(SystemResourceKeyID.IconGridWidth);

            return _cacheIconGridWidth;
        }
    }

    public static ResourceKey IconGridHeightKey
    {
        get
        {
            _cacheIconGridHeight ??= CreateInstance(SystemResourceKeyID.IconGridHeight);

            return _cacheIconGridHeight;
        }
    }

    public static ResourceKey MaximizedPrimaryScreenWidthKey
    {
        get
        {
            _cacheMaximizedPrimaryScreenWidth ??= CreateInstance(SystemResourceKeyID.MaximizedPrimaryScreenWidth);

            return _cacheMaximizedPrimaryScreenWidth;
        }
    }

    public static ResourceKey MaximizedPrimaryScreenHeightKey
    {
        get
        {
            _cacheMaximizedPrimaryScreenHeight ??= CreateInstance(SystemResourceKeyID.MaximizedPrimaryScreenHeight);

            return _cacheMaximizedPrimaryScreenHeight;
        }
    }

    public static ResourceKey MaximumWindowTrackWidthKey
    {
        get
        {
            _cacheMaximumWindowTrackWidth ??= CreateInstance(SystemResourceKeyID.MaximumWindowTrackWidth);

            return _cacheMaximumWindowTrackWidth;
        }
    }

    public static ResourceKey MaximumWindowTrackHeightKey
    {
        get
        {
            _cacheMaximumWindowTrackHeight ??= CreateInstance(SystemResourceKeyID.MaximumWindowTrackHeight);

            return _cacheMaximumWindowTrackHeight;
        }
    }

    public static ResourceKey MenuCheckmarkWidthKey
    {
        get
        {
            _cacheMenuCheckmarkWidth ??= CreateInstance(SystemResourceKeyID.MenuCheckmarkWidth);

            return _cacheMenuCheckmarkWidth;
        }
    }

    public static ResourceKey MenuCheckmarkHeightKey
    {
        get
        {
            _cacheMenuCheckmarkHeight ??= CreateInstance(SystemResourceKeyID.MenuCheckmarkHeight);

            return _cacheMenuCheckmarkHeight;
        }
    }

    public static ResourceKey MenuButtonWidthKey
    {
        get
        {
            _cacheMenuButtonWidth ??= CreateInstance(SystemResourceKeyID.MenuButtonWidth);

            return _cacheMenuButtonWidth;
        }
    }

    public static ResourceKey MenuButtonHeightKey
    {
        get
        {
            _cacheMenuButtonHeight ??= CreateInstance(SystemResourceKeyID.MenuButtonHeight);

            return _cacheMenuButtonHeight;
        }
    }

    public static ResourceKey MinimumWindowWidthKey
    {
        get
        {
            _cacheMinimumWindowWidth ??= CreateInstance(SystemResourceKeyID.MinimumWindowWidth);

            return _cacheMinimumWindowWidth;
        }
    }

    public static ResourceKey MinimumWindowHeightKey
    {
        get
        {
            _cacheMinimumWindowHeight ??= CreateInstance(SystemResourceKeyID.MinimumWindowHeight);

            return _cacheMinimumWindowHeight;
        }
    }

    public static ResourceKey MinimizedWindowWidthKey
    {
        get
        {
            _cacheMinimizedWindowWidth ??= CreateInstance(SystemResourceKeyID.MinimizedWindowWidth);

            return _cacheMinimizedWindowWidth;
        }
    }

    public static ResourceKey MinimizedWindowHeightKey
    {
        get
        {
            _cacheMinimizedWindowHeight ??= CreateInstance(SystemResourceKeyID.MinimizedWindowHeight);

            return _cacheMinimizedWindowHeight;
        }
    }

    public static ResourceKey MinimizedGridWidthKey
    {
        get
        {
            _cacheMinimizedGridWidth ??= CreateInstance(SystemResourceKeyID.MinimizedGridWidth);

            return _cacheMinimizedGridWidth;
        }
    }

    public static ResourceKey MinimizedGridHeightKey
    {
        get
        {
            _cacheMinimizedGridHeight ??= CreateInstance(SystemResourceKeyID.MinimizedGridHeight);

            return _cacheMinimizedGridHeight;
        }
    }

    public static ResourceKey MinimumWindowTrackWidthKey
    {
        get
        {
            _cacheMinimumWindowTrackWidth ??= CreateInstance(SystemResourceKeyID.MinimumWindowTrackWidth);

            return _cacheMinimumWindowTrackWidth;
        }
    }

    public static ResourceKey MinimumWindowTrackHeightKey
    {
        get
        {
            _cacheMinimumWindowTrackHeight ??= CreateInstance(SystemResourceKeyID.MinimumWindowTrackHeight);

            return _cacheMinimumWindowTrackHeight;
        }
    }

    public static ResourceKey PrimaryScreenWidthKey
    {
        get
        {
            _cachePrimaryScreenWidth ??= CreateInstance(SystemResourceKeyID.PrimaryScreenWidth);

            return _cachePrimaryScreenWidth;
        }
    }

    public static ResourceKey PrimaryScreenHeightKey
    {
        get
        {
            _cachePrimaryScreenHeight ??= CreateInstance(SystemResourceKeyID.PrimaryScreenHeight);

            return _cachePrimaryScreenHeight;
        }
    }

    public static ResourceKey WindowCaptionButtonWidthKey
    {
        get
        {
            _cacheWindowCaptionButtonWidth ??= CreateInstance(SystemResourceKeyID.WindowCaptionButtonWidth);

            return _cacheWindowCaptionButtonWidth;
        }
    }

    public static ResourceKey WindowCaptionButtonHeightKey
    {
        get
        {
            _cacheWindowCaptionButtonHeight ??= CreateInstance(SystemResourceKeyID.WindowCaptionButtonHeight);

            return _cacheWindowCaptionButtonHeight;
        }
    }

    public static ResourceKey ResizeFrameHorizontalBorderHeightKey
    {
        get
        {
            _cacheResizeFrameHorizontalBorderHeight ??=
                CreateInstance(SystemResourceKeyID.ResizeFrameHorizontalBorderHeight);

            return _cacheResizeFrameHorizontalBorderHeight;
        }
    }

    public static ResourceKey ResizeFrameVerticalBorderWidthKey
    {
        get
        {
            _cacheResizeFrameVerticalBorderWidth ??= CreateInstance(SystemResourceKeyID.ResizeFrameVerticalBorderWidth);

            return _cacheResizeFrameVerticalBorderWidth;
        }
    }

    public static ResourceKey SmallIconWidthKey
    {
        get
        {
            _cacheSmallIconWidth ??= CreateInstance(SystemResourceKeyID.SmallIconWidth);

            return _cacheSmallIconWidth;
        }
    }

    public static ResourceKey SmallIconHeightKey
    {
        get
        {
            _cacheSmallIconHeight ??= CreateInstance(SystemResourceKeyID.SmallIconHeight);

            return _cacheSmallIconHeight;
        }
    }

    public static ResourceKey SmallWindowCaptionButtonWidthKey
    {
        get
        {
            _cacheSmallWindowCaptionButtonWidth ??= CreateInstance(SystemResourceKeyID.SmallWindowCaptionButtonWidth);

            return _cacheSmallWindowCaptionButtonWidth;
        }
    }

    public static ResourceKey SmallWindowCaptionButtonHeightKey
    {
        get
        {
            _cacheSmallWindowCaptionButtonHeight ??= CreateInstance(SystemResourceKeyID.SmallWindowCaptionButtonHeight);

            return _cacheSmallWindowCaptionButtonHeight;
        }
    }

    public static ResourceKey VirtualScreenWidthKey
    {
        get
        {
            _cacheVirtualScreenWidth ??= CreateInstance(SystemResourceKeyID.VirtualScreenWidth);

            return _cacheVirtualScreenWidth;
        }
    }

    public static ResourceKey VirtualScreenHeightKey
    {
        get
        {
            _cacheVirtualScreenHeight ??= CreateInstance(SystemResourceKeyID.VirtualScreenHeight);

            return _cacheVirtualScreenHeight;
        }
    }

    public static ResourceKey VerticalScrollBarWidthKey
    {
        get
        {
            _cacheVerticalScrollBarWidth ??= CreateInstance(SystemResourceKeyID.VerticalScrollBarWidth);

            return _cacheVerticalScrollBarWidth;
        }
    }

    public static ResourceKey VerticalScrollBarButtonHeightKey
    {
        get
        {
            _cacheVerticalScrollBarButtonHeight ??= CreateInstance(SystemResourceKeyID.VerticalScrollBarButtonHeight);

            return _cacheVerticalScrollBarButtonHeight;
        }
    }

    public static ResourceKey WindowCaptionHeightKey
    {
        get
        {
            _cacheWindowCaptionHeight ??= CreateInstance(SystemResourceKeyID.WindowCaptionHeight);

            return _cacheWindowCaptionHeight;
        }
    }

    public static ResourceKey KanjiWindowHeightKey
    {
        get
        {
            _cacheKanjiWindowHeight ??= CreateInstance(SystemResourceKeyID.KanjiWindowHeight);

            return _cacheKanjiWindowHeight;
        }
    }

    public static ResourceKey MenuBarHeightKey
    {
        get
        {
            _cacheMenuBarHeight ??= CreateInstance(SystemResourceKeyID.MenuBarHeight);

            return _cacheMenuBarHeight;
        }
    }

    public static ResourceKey SmallCaptionHeightKey
    {
        get
        {
            _cacheSmallCaptionHeight ??= CreateInstance(SystemResourceKeyID.SmallCaptionHeight);

            return _cacheSmallCaptionHeight;
        }
    }

    public static ResourceKey VerticalScrollBarThumbHeightKey
    {
        get
        {
            _cacheVerticalScrollBarThumbHeight ??= CreateInstance(SystemResourceKeyID.VerticalScrollBarThumbHeight);

            return _cacheVerticalScrollBarThumbHeight;
        }
    }

    public static ResourceKey IsImmEnabledKey
    {
        get
        {
            _cacheIsImmEnabled ??= CreateInstance(SystemResourceKeyID.IsImmEnabled);

            return _cacheIsImmEnabled;
        }
    }

    public static ResourceKey IsMediaCenterKey
    {
        get
        {
            _cacheIsMediaCenter ??= CreateInstance(SystemResourceKeyID.IsMediaCenter);

            return _cacheIsMediaCenter;
        }
    }

    public static ResourceKey IsMenuDropRightAlignedKey
    {
        get
        {
            _cacheIsMenuDropRightAligned ??= CreateInstance(SystemResourceKeyID.IsMenuDropRightAligned);

            return _cacheIsMenuDropRightAligned;
        }
    }

    public static ResourceKey IsMiddleEastEnabledKey
    {
        get
        {
            _cacheIsMiddleEastEnabled ??= CreateInstance(SystemResourceKeyID.IsMiddleEastEnabled);

            return _cacheIsMiddleEastEnabled;
        }
    }

    public static ResourceKey IsMousePresentKey
    {
        get
        {
            _cacheIsMousePresent ??= CreateInstance(SystemResourceKeyID.IsMousePresent);

            return _cacheIsMousePresent;
        }
    }

    public static ResourceKey IsMouseWheelPresentKey
    {
        get
        {
            _cacheIsMouseWheelPresent ??= CreateInstance(SystemResourceKeyID.IsMouseWheelPresent);

            return _cacheIsMouseWheelPresent;
        }
    }

    public static ResourceKey IsPenWindowsKey
    {
        get
        {
            _cacheIsPenWindows ??= CreateInstance(SystemResourceKeyID.IsPenWindows);

            return _cacheIsPenWindows;
        }
    }

    public static ResourceKey IsRemotelyControlledKey
    {
        get
        {
            _cacheIsRemotelyControlled ??= CreateInstance(SystemResourceKeyID.IsRemotelyControlled);

            return _cacheIsRemotelyControlled;
        }
    }

    public static ResourceKey IsRemoteSessionKey
    {
        get
        {
            _cacheIsRemoteSession ??= CreateInstance(SystemResourceKeyID.IsRemoteSession);

            return _cacheIsRemoteSession;
        }
    }

    public static ResourceKey ShowSoundsKey
    {
        get
        {
            _cacheShowSounds ??= CreateInstance(SystemResourceKeyID.ShowSounds);

            return _cacheShowSounds;
        }
    }

    public static ResourceKey IsSlowMachineKey
    {
        get
        {
            _cacheIsSlowMachine ??= CreateInstance(SystemResourceKeyID.IsSlowMachine);

            return _cacheIsSlowMachine;
        }
    }

    public static ResourceKey SwapButtonsKey
    {
        get
        {
            _cacheSwapButtons ??= CreateInstance(SystemResourceKeyID.SwapButtons);

            return _cacheSwapButtons;
        }
    }

    public static ResourceKey IsTabletPCKey
    {
        get
        {
            _cacheIsTabletPC ??= CreateInstance(SystemResourceKeyID.IsTabletPC);

            return _cacheIsTabletPC;
        }
    }

    public static ResourceKey VirtualScreenLeftKey
    {
        get
        {
            _cacheVirtualScreenLeft ??= CreateInstance(SystemResourceKeyID.VirtualScreenLeft);

            return _cacheVirtualScreenLeft;
        }
    }

    public static ResourceKey VirtualScreenTopKey
    {
        get
        {
            _cacheVirtualScreenTop ??= CreateInstance(SystemResourceKeyID.VirtualScreenTop);

            return _cacheVirtualScreenTop;
        }
    }


    public static ResourceKey FocusVisualStyleKey
    {
        get
        {
            _cacheFocusVisualStyle ??= new SystemThemeKey(SystemResourceKeyID.FocusVisualStyle);

            return _cacheFocusVisualStyle;
        }
    }

    public static ResourceKey NavigationChromeStyleKey
    {
        get
        {
            _cacheNavigationChromeStyle ??= new SystemThemeKey(SystemResourceKeyID.NavigationChromeStyle);

            return _cacheNavigationChromeStyle;
        }
    }

    public static ResourceKey NavigationChromeDownLevelStyleKey
    {
        get
        {
            _cacheNavigationChromeDownLevelStyle ??=
                new SystemThemeKey(SystemResourceKeyID.NavigationChromeDownLevelStyle);

            return _cacheNavigationChromeDownLevelStyle;
        }
    }


    public static PowerLineStatus PowerLineStatus
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.PowerLineStatus])
                {
                    _cacheValid[(int)CacheSlot.PowerLineStatus] = true;

                    NativeMethods.SYSTEM_POWER_STATUS status = new();
                    if (UnsafeNativeMethods.GetSystemPowerStatus(ref status))
                    {
                        _powerLineStatus = (PowerLineStatus)status.ACLineStatus;
                    }
                    else
                    {
                        _cacheValid[(int)CacheSlot.PowerLineStatus] = false;
                        throw new Win32Exception();
                    }
                }
            }

            return _powerLineStatus;
        }
    }

    public static ResourceKey PowerLineStatusKey
    {
        get
        {
            _cachePowerLineStatus ??= CreateInstance(SystemResourceKeyID.PowerLineStatus);

            return _cachePowerLineStatus;
        }
    }

    public static bool IsGlassEnabled
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.IsGlassEnabled])
                {
                    _cacheValid[(int)CacheSlot.IsGlassEnabled] = true;
                    _isGlassEnabled = Standard.NativeMethods.DwmIsCompositionEnabled();
                }
            }

            return _isGlassEnabled;
        }
    }

    [SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly", MessageId = "Ux")]
    [SuppressMessage("Microsoft.Naming", "CA1704:IdentifiersShouldBeSpelledCorrectly", MessageId = "Ux")]
    public static string UxThemeName
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.UxThemeName])
                {
                    _cacheValid[(int)CacheSlot.UxThemeName] = true;

                    if (!Standard.NativeMethods.IsThemeActive())
                    {
                        _uxThemeName = "Classic";
                    }
                    else
                    {
                        Standard.NativeMethods.GetCurrentThemeName(out var name, out var color, out var size);
                        _uxThemeName = Path.GetFileNameWithoutExtension(name);
                    }
                }
            }

            return _uxThemeName;
        }
    }

    [SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly", MessageId = "Ux")]
    [SuppressMessage("Microsoft.Naming", "CA1704:IdentifiersShouldBeSpelledCorrectly", MessageId = "Ux")]
    public static string UxThemeColor
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.UxThemeColor])
                {
                    _cacheValid[(int)CacheSlot.UxThemeColor] = true;

                    if (!Standard.NativeMethods.IsThemeActive())
                    {
                        _uxThemeColor = "";
                    }
                    else
                    {
                        Standard.NativeMethods.GetCurrentThemeName(out var name, out var color, out var size);
                        _uxThemeColor = color;
                    }
                }
            }

            return _uxThemeColor;
        }
    }

    public static CornerRadius WindowCornerRadius
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.WindowCornerRadius])
                {
                    _cacheValid[(int)CacheSlot.WindowCornerRadius] = true;

                    Assert.IsNeitherNullNorEmpty(UxThemeName);

                    // These radii are approximate.  The way WPF does rounding is different than how
                    //     rounded-rectangle HRGNs are created, which is also different than the actual
                    //     round corners on themed Windows.  For now we're not exposing anything to
                    //     mitigate the differences.
                    CornerRadius cornerRadius = default;

                    // This list is known to be incomplete and very much not future-proof.
                    // On XP there are at least a couple of shipped themes that this won't catch,
                    // "Zune" and "Royale", but WPF doesn't know about these either.
                    // If a new theme was to replace Aero, then this will fall back on "classic" behaviors.
                    // This isn't ideal, but it's not the end of the world.  WPF will generally have problems anyways.
                    switch (UxThemeName.ToUpperInvariant())
                    {
                        case "LUNA":
                            cornerRadius = new CornerRadius(6, 6, 0, 0);
                            break;
                        case "AERO":
                            // Aero has two cases.  One with glass and one without...
                            if (Standard.NativeMethods.DwmIsCompositionEnabled())
                                cornerRadius = new CornerRadius(8);
                            else
                                cornerRadius = new CornerRadius(6, 6, 0, 0);
                            break;
                        case "CLASSIC":
                        case "ZUNE":
                        case "ROYALE":
                        default:
                            cornerRadius = new CornerRadius(0);
                            break;
                    }

                    _windowCornerRadius = cornerRadius;
                }
            }

            return _windowCornerRadius;
        }
    }

    public static Color WindowGlassColor
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.WindowGlassColor])
                {
                    _cacheValid[(int)CacheSlot.WindowGlassColor] = true;

                    Standard.NativeMethods.DwmGetColorizationColor(out var color, out var isOpaque);
                    color |= isOpaque ? 0xFF000000 : 0;

                    _windowGlassColor = Utility.ColorFromArgbDword(color);
                }
            }

            return _windowGlassColor;
        }
    }

    public static Brush WindowGlassBrush
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.WindowGlassBrush])
                {
                    _cacheValid[(int)CacheSlot.WindowGlassBrush] = true;

                    var glassBrush = new SolidColorBrush(WindowGlassColor);
                    glassBrush.Freeze();

                    _windowGlassBrush = glassBrush;
                }
            }

            return _windowGlassBrush;
        }
    }

    public static Thickness WindowResizeBorderThickness
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.WindowResizeBorderThickness])
                {
                    _cacheValid[(int)CacheSlot.WindowResizeBorderThickness] = true;

                    Size frameSize = new(Standard.NativeMethods.GetSystemMetrics(Standard.SM.CXSIZEFRAME),
                        Standard.NativeMethods.GetSystemMetrics(Standard.SM.CYSIZEFRAME));
                    var frameSizeInDips = DpiHelper.DeviceSizeToLogical(frameSize, DpiX / 96.0, Dpi / 96.0);

                    _windowResizeBorderThickness = new Thickness(frameSizeInDips.Width, frameSizeInDips.Height,
                        frameSizeInDips.Width, frameSizeInDips.Height);
                }
            }

            return _windowResizeBorderThickness;
        }
    }

    public static Thickness WindowNonClientFrameThickness
    {
        get
        {
            lock (_cacheValid)
            {
                while (!_cacheValid[(int)CacheSlot.WindowNonClientFrameThickness])
                {
                    _cacheValid[(int)CacheSlot.WindowNonClientFrameThickness] = true;

                    Size frameSize = new(Standard.NativeMethods.GetSystemMetrics(Standard.SM.CXSIZEFRAME),
                        Standard.NativeMethods.GetSystemMetrics(Standard.SM.CYSIZEFRAME));
                    var frameSizeInDips = DpiHelper.DeviceSizeToLogical(frameSize, DpiX / 96.0, Dpi / 96.0);
                    var captionHeight = Standard.NativeMethods.GetSystemMetrics(Standard.SM.CYCAPTION);
                    var captionHeightInDips = DpiHelper
                        .DevicePixelsToLogical(new Point(0, captionHeight), DpiX / 96.0, Dpi / 96.0).Y;
                    _windowNonClientFrameThickness = new Thickness(frameSizeInDips.Width,
                        frameSizeInDips.Height + captionHeightInDips, frameSizeInDips.Width, frameSizeInDips.Height);
                }
            }

            return _windowNonClientFrameThickness;
        }
    }

    internal static int Dpi => Util.Dpi;

    internal static int DpiX
    {
        get
        {
            if (_setDpiX)
                lock (_cacheValid)
                {
                    if (_setDpiX)
                    {
                        _setDpiX = false;
                        HandleRef desktopWnd = new(null, IntPtr.Zero);

                        // Win32Exception will get the Win32 error code so we don't have to
                        IntPtr dc = UnsafeNativeMethods.GetDC(desktopWnd);

                        if (dc == IntPtr.Zero) throw new Win32Exception();

                        try
                        {
                            _dpiX = UnsafeNativeMethods.GetDeviceCaps(new HandleRef(null, dc),
                                NativeMethods.LOGPIXELSX);
                            _cacheValid[(int)CacheSlot.DpiX] = true;
                        }
                        finally
                        {
                            UnsafeNativeMethods.ReleaseDC(desktopWnd, new HandleRef(null, dc));
                        }
                    }
                }

            return _dpiX;
        }
    }

    public static event PropertyChangedEventHandler StaticPropertyChanged;

    private static void OnPropertiesChanged(params ReadOnlySpan<string> propertyNames)
    {
        var handler = StaticPropertyChanged;
        if (handler is not null)
            foreach (var propertyName in propertyNames)
                handler.Invoke(null, new PropertyChangedEventArgs(propertyName));
    }

    private static bool InvalidateProperty(int slot, string name)
    {
        if (!SystemResources.ClearSlot(_cacheValid, slot))
            return false;

        OnPropertiesChanged(name);
        return true;
    }


    [MethodImpl(MethodImplOptions.NoInlining)]
    private static SystemResourceKey CreateInstance(SystemResourceKeyID KeyId)
    {
        return new SystemResourceKey(KeyId);
    }


    internal static void InvalidateCache()
    {
        // Invalidate all Parameters
        int[] param =
        [
            NativeMethods.SPI_SETFOCUSBORDERWIDTH,
            NativeMethods.SPI_SETFOCUSBORDERHEIGHT,
            NativeMethods.SPI_SETHIGHCONTRAST,
            NativeMethods.SPI_SETMOUSEVANISH,
            NativeMethods.SPI_SETDROPSHADOW,
            NativeMethods.SPI_SETFLATMENU,
            NativeMethods.SPI_SETWORKAREA,
            NativeMethods.SPI_SETICONMETRICS,
            NativeMethods.SPI_SETKEYBOARDCUES,
            NativeMethods.SPI_SETKEYBOARDDELAY,
            NativeMethods.SPI_SETKEYBOARDPREF,
            NativeMethods.SPI_SETKEYBOARDSPEED,
            NativeMethods.SPI_SETSNAPTODEFBUTTON,
            NativeMethods.SPI_SETWHEELSCROLLLINES,
            NativeMethods.SPI_SETMOUSEHOVERTIME,
            NativeMethods.SPI_SETMOUSEHOVERHEIGHT,
            NativeMethods.SPI_SETMOUSEHOVERWIDTH,
            NativeMethods.SPI_SETMENUDROPALIGNMENT,
            NativeMethods.SPI_SETMENUFADE,
            NativeMethods.SPI_SETMENUSHOWDELAY,
            NativeMethods.SPI_SETCOMBOBOXANIMATION,
            NativeMethods.SPI_SETCLIENTAREAANIMATION,
            NativeMethods.SPI_SETCURSORSHADOW,
            NativeMethods.SPI_SETGRADIENTCAPTIONS,
            NativeMethods.SPI_SETHOTTRACKING,
            NativeMethods.SPI_SETLISTBOXSMOOTHSCROLLING,
            NativeMethods.SPI_SETMENUANIMATION,
            NativeMethods.SPI_SETSELECTIONFADE,
            NativeMethods.SPI_SETSTYLUSHOTTRACKING,
            NativeMethods.SPI_SETTOOLTIPANIMATION,
            NativeMethods.SPI_SETTOOLTIPFADE,
            NativeMethods.SPI_SETUIEFFECTS,
            NativeMethods.SPI_SETANIMATION,
            NativeMethods.SPI_SETCARETWIDTH,
            NativeMethods.SPI_SETFOREGROUNDFLASHCOUNT,
            NativeMethods.SPI_SETDRAGFULLWINDOWS,
            NativeMethods.SPI_SETBORDER,
            NativeMethods.SPI_SETNONCLIENTMETRICS,
            NativeMethods.SPI_SETDRAGWIDTH,
            NativeMethods.SPI_SETDRAGHEIGHT,
            NativeMethods.SPI_SETPENWINDOWS,
            NativeMethods.SPI_SETSHOWSOUNDS,
            NativeMethods.SPI_SETMOUSEBUTTONSWAP
        ];

        for (var i = 0; i < param.Length; i++) InvalidateCache(param[i]);
    }

    internal static bool InvalidateDeviceDependentCache()
    {
        var changed = false;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.IsMousePresent))
            changed |= _isMousePresent != IsMousePresent;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.IsMouseWheelPresent))
            changed |= _isMouseWheelPresent != IsMouseWheelPresent;

        if (changed)
            OnPropertiesChanged("IsMousePresent", "IsMouseWheelPresent");

        return changed;
    }

    internal static bool InvalidateDisplayDependentCache()
    {
        var changed = false;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.WorkAreaInternal))
        {
            var oldRect = _workAreaInternal;
            var newRect = WorkAreaInternal;
            changed |= oldRect.left != newRect.left;
            changed |= oldRect.top != newRect.top;
            changed |= oldRect.right != newRect.right;
            changed |= oldRect.bottom != newRect.bottom;
        }

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.WorkArea))
            changed |= _workArea != WorkArea;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.FullPrimaryScreenWidth))
            changed |= _fullPrimaryScreenWidth != FullPrimaryScreenWidth;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.FullPrimaryScreenHeight))
            changed |= _fullPrimaryScreenHeight != FullPrimaryScreenHeight;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MaximizedPrimaryScreenWidth))
            changed |= _maximizedPrimaryScreenWidth != MaximizedPrimaryScreenWidth;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MaximizedPrimaryScreenHeight))
            changed |= _maximizedPrimaryScreenHeight != MaximizedPrimaryScreenHeight;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.PrimaryScreenWidth))
            changed |= _primaryScreenWidth != PrimaryScreenWidth;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.PrimaryScreenHeight))
            changed |= _primaryScreenHeight != PrimaryScreenHeight;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.VirtualScreenWidth))
            changed |= _virtualScreenWidth != VirtualScreenWidth;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.VirtualScreenHeight))
            changed |= _virtualScreenHeight != VirtualScreenHeight;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.VirtualScreenLeft))
            changed |= _virtualScreenLeft != VirtualScreenLeft;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.VirtualScreenTop))
            changed |= _virtualScreenTop != VirtualScreenTop;


        if (changed)
            OnPropertiesChanged("WorkArea",
                "FullPrimaryScreenWidth", "FullPrimaryScreenHeight",
                "MaximizedPrimaryScreenWidth", "MaximizedPrimaryScreenHeight",
                "PrimaryScreenWidth", "PrimaryScreenHeight",
                "VirtualScreenWidth", "VirtualScreenHeight",
                "VirtualScreenLeft", "VirtualScreenTop");

        return changed;
    }

    internal static bool InvalidatePowerDependentCache()
    {
        var changed = false;

        if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.PowerLineStatus))
            changed |= _powerLineStatus != PowerLineStatus;

        if (changed)
            OnPropertiesChanged("PowerLineStatus");

        return changed;
    }

    internal static bool InvalidateCache(int param)
    {
        // FxCop: Hashtable of callbacks would not be performant, using switch instead

        switch (param)
        {
            case NativeMethods.SPI_SETFOCUSBORDERWIDTH:
            {
                var changed = SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.FocusBorderWidth);

                // Invalidate SystemMetrics
                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.FocusHorizontalBorderHeight))
                    changed |= _focusHorizontalBorderHeight != FocusHorizontalBorderHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.FocusVerticalBorderWidth))
                    changed |= _focusVerticalBorderWidth != FocusVerticalBorderWidth;

                if (changed)
                    OnPropertiesChanged("FocusBorderWidth", "FocusHorizontalBorderHeight", "FocusVerticalBorderWidth");

                return changed;
            }
            case NativeMethods.SPI_SETFOCUSBORDERHEIGHT:
                return InvalidateProperty((int)CacheSlot.FocusBorderHeight, "FocusBorderHeight");
            case NativeMethods.SPI_SETHIGHCONTRAST:
                return InvalidateProperty((int)CacheSlot.HighContrast, "HighContrast");
            case NativeMethods.SPI_SETMOUSEVANISH:
                return InvalidateProperty((int)CacheSlot.MouseVanish, "MouseVanish");

            case NativeMethods.SPI_SETDROPSHADOW:
                return InvalidateProperty((int)CacheSlot.DropShadow, "DropShadow");
            case NativeMethods.SPI_SETFLATMENU:
                return InvalidateProperty((int)CacheSlot.FlatMenu, "FlatMenu");
            case NativeMethods.SPI_SETWORKAREA:
                return InvalidateDisplayDependentCache();

            case NativeMethods.SPI_SETICONMETRICS:
            {
                var changed = SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.IconMetrics);
                if (changed) SystemFonts.InvalidateIconMetrics();

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.IconWidth))
                    changed |= _iconWidth != IconWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.IconHeight))
                    changed |= _iconHeight != IconHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.IconGridWidth))
                    changed |= _iconGridWidth != IconGridWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.IconGridHeight))
                    changed |= _iconGridHeight != IconGridHeight;

                if (changed)
                    OnPropertiesChanged("IconMetrics",
                        "IconWidth", "IconHeight",
                        "IconGridWidth", "IconGridHeight");

                return changed;
            }

            case NativeMethods.SPI_SETKEYBOARDCUES:
                return InvalidateProperty((int)CacheSlot.KeyboardCues, "KeyboardCues");
            case NativeMethods.SPI_SETKEYBOARDDELAY:
                return InvalidateProperty((int)CacheSlot.KeyboardDelay, "KeyboardDelay");
            case NativeMethods.SPI_SETKEYBOARDPREF:
                return InvalidateProperty((int)CacheSlot.KeyboardPreference, "KeyboardPreference");
            case NativeMethods.SPI_SETKEYBOARDSPEED:
                return InvalidateProperty((int)CacheSlot.KeyboardSpeed, "KeyboardSpeed");
            case NativeMethods.SPI_SETSNAPTODEFBUTTON:
                return InvalidateProperty((int)CacheSlot.SnapToDefaultButton, "SnapToDefaultButton");
            case NativeMethods.SPI_SETWHEELSCROLLLINES:
                return InvalidateProperty((int)CacheSlot.WheelScrollLines, "WheelScrollLines");
            case NativeMethods.SPI_SETMOUSEHOVERTIME:
                return InvalidateProperty((int)CacheSlot.MouseHoverTime, "MouseHoverTime");
            case NativeMethods.SPI_SETMOUSEHOVERHEIGHT:
                return InvalidateProperty((int)CacheSlot.MouseHoverHeight, "MouseHoverHeight");
            case NativeMethods.SPI_SETMOUSEHOVERWIDTH:
                return InvalidateProperty((int)CacheSlot.MouseHoverWidth, "MouseHoverWidth");

            case NativeMethods.SPI_SETMENUDROPALIGNMENT:
            {
                var changed = SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MenuDropAlignment);

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.IsMenuDropRightAligned))
                    changed |= _isMenuDropRightAligned != IsMenuDropRightAligned;

                if (changed)
                    OnPropertiesChanged("MenuDropAlignment", "IsMenuDropRightAligned");

                return changed;
            }
            case NativeMethods.SPI_SETMENUFADE:
                return InvalidateProperty((int)CacheSlot.MenuFade, "MenuFade");
            case NativeMethods.SPI_SETMENUSHOWDELAY:
                return InvalidateProperty((int)CacheSlot.MenuShowDelay, "MenuShowDelay");

            case NativeMethods.SPI_SETCOMBOBOXANIMATION:
                return InvalidateProperty((int)CacheSlot.ComboBoxAnimation, "ComboBoxAnimation");
            case NativeMethods.SPI_SETCLIENTAREAANIMATION:
                return InvalidateProperty((int)CacheSlot.ClientAreaAnimation, "ClientAreaAnimation");
            case NativeMethods.SPI_SETCURSORSHADOW:
                return InvalidateProperty((int)CacheSlot.CursorShadow, "CursorShadow");
            case NativeMethods.SPI_SETGRADIENTCAPTIONS:
                return InvalidateProperty((int)CacheSlot.GradientCaptions, "GradientCaptions");
            case NativeMethods.SPI_SETHOTTRACKING:
                return InvalidateProperty((int)CacheSlot.HotTracking, "HotTracking");
            case NativeMethods.SPI_SETLISTBOXSMOOTHSCROLLING:
                return InvalidateProperty((int)CacheSlot.ListBoxSmoothScrolling, "ListBoxSmoothScrolling");
            case NativeMethods.SPI_SETMENUANIMATION:
                return InvalidateProperty((int)CacheSlot.MenuAnimation, "MenuAnimation");
            case NativeMethods.SPI_SETSELECTIONFADE:
                return InvalidateProperty((int)CacheSlot.SelectionFade, "SelectionFade");
            case NativeMethods.SPI_SETSTYLUSHOTTRACKING:
                return InvalidateProperty((int)CacheSlot.StylusHotTracking, "StylusHotTracking");
            case NativeMethods.SPI_SETTOOLTIPANIMATION:
                return InvalidateProperty((int)CacheSlot.ToolTipAnimation, "ToolTipAnimation");
            case NativeMethods.SPI_SETTOOLTIPFADE:
                return InvalidateProperty((int)CacheSlot.ToolTipFade, "ToolTipFade");
            case NativeMethods.SPI_SETUIEFFECTS:
                return InvalidateProperty((int)CacheSlot.UIEffects, "UIEffects");

            case NativeMethods.SPI_SETANIMATION:
                return InvalidateProperty((int)CacheSlot.MinimizeAnimation, "MinimizeAnimation");
            case NativeMethods.SPI_SETCARETWIDTH:
                return InvalidateProperty((int)CacheSlot.CaretWidth, "CaretWidth");
            case NativeMethods.SPI_SETFOREGROUNDFLASHCOUNT:
                return InvalidateProperty((int)CacheSlot.ForegroundFlashCount, "ForegroundFlashCount");
            case NativeMethods.SPI_SETDRAGFULLWINDOWS:
                return InvalidateProperty((int)CacheSlot.DragFullWindows, "DragFullWindows");
            case NativeMethods.SPI_SETBORDER:
            case NativeMethods.SPI_SETNONCLIENTMETRICS:
            {
                var changed = SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.NonClientMetrics);
                if (changed) SystemFonts.InvalidateNonClientMetrics();
                changed |= SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.Border);

                // Invalidate SystemMetrics
                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.ThinHorizontalBorderHeight))
                    changed |= _thinHorizontalBorderHeight != ThinHorizontalBorderHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.ThinVerticalBorderWidth))
                    changed |= _thinVerticalBorderWidth != ThinVerticalBorderWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.CursorWidth))
                    changed |= _cursorWidth != CursorWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.CursorHeight))
                    changed |= _cursorHeight != CursorHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.ThickHorizontalBorderHeight))
                    changed |= _thickHorizontalBorderHeight != ThickHorizontalBorderHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.ThickVerticalBorderWidth))
                    changed |= _thickVerticalBorderWidth != ThickVerticalBorderWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.FixedFrameHorizontalBorderHeight))
                    changed |= _fixedFrameHorizontalBorderHeight != FixedFrameHorizontalBorderHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.FixedFrameVerticalBorderWidth))
                    changed |= _fixedFrameVerticalBorderWidth != FixedFrameVerticalBorderWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.HorizontalScrollBarButtonWidth))
                    changed |= _horizontalScrollBarButtonWidth != HorizontalScrollBarButtonWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.HorizontalScrollBarHeight))
                    changed |= _horizontalScrollBarHeight != HorizontalScrollBarHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.HorizontalScrollBarThumbWidth))
                    changed |= _horizontalScrollBarThumbWidth != HorizontalScrollBarThumbWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.IconWidth))
                    changed |= _iconWidth != IconWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.IconHeight))
                    changed |= _iconHeight != IconHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.IconGridWidth))
                    changed |= _iconGridWidth != IconGridWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.IconGridHeight))
                    changed |= _iconGridHeight != IconGridHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MaximumWindowTrackWidth))
                    changed |= _maximumWindowTrackWidth != MaximumWindowTrackWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MaximumWindowTrackHeight))
                    changed |= _maximumWindowTrackHeight != MaximumWindowTrackHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MenuCheckmarkWidth))
                    changed |= _menuCheckmarkWidth != MenuCheckmarkWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MenuCheckmarkHeight))
                    changed |= _menuCheckmarkHeight != MenuCheckmarkHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MenuButtonWidth))
                    changed |= _menuButtonWidth != MenuButtonWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MenuButtonHeight))
                    changed |= _menuButtonHeight != MenuButtonHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MinimumWindowWidth))
                    changed |= _minimumWindowWidth != MinimumWindowWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MinimumWindowHeight))
                    changed |= _minimumWindowHeight != MinimumWindowHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MinimizedWindowWidth))
                    changed |= _minimizedWindowWidth != MinimizedWindowWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MinimizedWindowHeight))
                    changed |= _minimizedWindowHeight != MinimizedWindowHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MinimizedGridWidth))
                    changed |= _minimizedGridWidth != MinimizedGridWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MinimizedGridHeight))
                    changed |= _minimizedGridHeight != MinimizedGridHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MinimumWindowTrackWidth))
                    changed |= _minimumWindowTrackWidth != MinimumWindowTrackWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MinimumWindowTrackHeight))
                    changed |= _minimumWindowTrackHeight != MinimumWindowTrackHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.WindowCaptionButtonWidth))
                    changed |= _windowCaptionButtonWidth != WindowCaptionButtonWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.WindowCaptionButtonHeight))
                    changed |= _windowCaptionButtonHeight != WindowCaptionButtonHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.ResizeFrameHorizontalBorderHeight))
                    changed |= _resizeFrameHorizontalBorderHeight != ResizeFrameHorizontalBorderHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.ResizeFrameVerticalBorderWidth))
                    changed |= _resizeFrameVerticalBorderWidth != ResizeFrameVerticalBorderWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.SmallIconWidth))
                    changed |= _smallIconWidth != SmallIconWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.SmallIconHeight))
                    changed |= _smallIconHeight != SmallIconHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.SmallWindowCaptionButtonWidth))
                    changed |= _smallWindowCaptionButtonWidth != SmallWindowCaptionButtonWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.SmallWindowCaptionButtonHeight))
                    changed |= _smallWindowCaptionButtonHeight != SmallWindowCaptionButtonHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.VerticalScrollBarWidth))
                    changed |= _verticalScrollBarWidth != VerticalScrollBarWidth;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.VerticalScrollBarButtonHeight))
                    changed |= _verticalScrollBarButtonHeight != VerticalScrollBarButtonHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.WindowCaptionHeight))
                    changed |= _windowCaptionHeight != WindowCaptionHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.MenuBarHeight))
                    changed |= _menuBarHeight != MenuBarHeight;

                if (SystemResources.ClearSlot(_cacheValid, (int)CacheSlot.VerticalScrollBarThumbHeight))
                    changed |= _verticalScrollBarThumbHeight != VerticalScrollBarThumbHeight;

                if (changed)
                    OnPropertiesChanged("NonClientMetrics", "Border",
                        "ThinHorizontalBorderHeight", "ThinVerticalBorderWidth",
                        "CursorWidth", "CursorHeight",
                        "ThickHorizontalBorderHeight", "ThickVerticalBorderWidth",
                        "FixedFrameHorizontalBorderHeight", "FixedFrameVerticalBorderWidth",
                        "HorizontalScrollBarButtonWidth", "HorizontalScrollBarHeight",
                        "HorizontalScrollBarThumbWidth",
                        "IconWidth", "IconHeight", "IconGridWidth", "IconGridHeight",
                        "MaximumWindowTrackWidth", "MaximumWindowTrackHeight",
                        "MenuCheckmarkWidth", "MenuCheckmarkHeight",
                        "MenuButtonWidth", "MenuButtonHeight",
                        "MinimumWindowWidth", "MinimumWindowHeight",
                        "MinimizedWindowWidth", "MinimizedWindowHeight",
                        "MinimizedGridWidth", "MinimizedGridHeight",
                        "MinimumWindowTrackWidth", "MinimumWindowTrackHeight",
                        "WindowCaptionButtonWidth", "WindowCaptionButtonHeight",
                        "ResizeFrameHorizontalBorderHeight", "ResizeFrameVerticalBorderWidth",
                        "SmallIconWidth", "SmallIconHeight",
                        "SmallWindowCaptionButtonWidth", "SmallWindowCaptionButtonHeight",
                        "VerticalScrollBarWidth", "VerticalScrollBarButtonHeight",
                        "MenuBarHeight", "VerticalScrollBarThumbHeight");

                changed |= InvalidateDisplayDependentCache();

                return changed;
            }

            case NativeMethods.SPI_SETDRAGWIDTH:
                return InvalidateProperty((int)CacheSlot.MinimumHorizontalDragDistance,
                    "MinimumHorizontalDragDistance");
            case NativeMethods.SPI_SETDRAGHEIGHT:
                return InvalidateProperty((int)CacheSlot.MinimumVerticalDragDistance, "MinimumVerticalDragDistance");
            case NativeMethods.SPI_SETPENWINDOWS:
                return InvalidateProperty((int)CacheSlot.IsPenWindows, "IsPenWindows");
            case NativeMethods.SPI_SETSHOWSOUNDS:
                return InvalidateProperty((int)CacheSlot.ShowSounds, "ShowSounds");
            case NativeMethods.SPI_SETMOUSEBUTTONSWAP:
                return InvalidateProperty((int)CacheSlot.SwapButtons, "SwapButtons");
        }

        return false;
    }

    internal static bool InvalidateIsGlassEnabled()
    {
        return InvalidateProperty((int)CacheSlot.IsGlassEnabled, "IsGlassEnabled");
    }

    // Several properties exposed here are not true system parameters but emerge
    // as logical properties when the system theme changes.
    internal static void InvalidateDerivedThemeRelatedProperties()
    {
        InvalidateProperty((int)CacheSlot.UxThemeName, "UxThemeName");
        InvalidateProperty((int)CacheSlot.UxThemeColor, "UxThemeColor");
        InvalidateProperty((int)CacheSlot.WindowCornerRadius, "WindowCornerRadius");
    }

    internal static void InvalidateWindowGlassColorizationProperties()
    {
        InvalidateProperty((int)CacheSlot.WindowGlassColor, "WindowGlassColor");
        InvalidateProperty((int)CacheSlot.WindowGlassBrush, "WindowGlassBrush");
    }

    // We could possibly inspect wParam from the WM_SettingChange message and factor this logic into
    // InvalidateCache(wParam), but a separate method is easier for now.
    internal static void InvalidateWindowFrameThicknessProperties()
    {
        InvalidateProperty((int)CacheSlot.WindowNonClientFrameThickness, "WindowNonClientFrameThickness");
        InvalidateProperty((int)CacheSlot.WindowResizeBorderThickness, "WindowResizeBorderThickness");
    }


    internal static double ConvertPixel(int pixel)
    {
        var dpi = Dpi;

        if (dpi != 0) return (double)pixel * 96 / dpi;

        return pixel;
    }

    private enum CacheSlot
    {
        DpiX,

        FocusBorderWidth,
        FocusBorderHeight,
        HighContrast,
        MouseVanish,

        DropShadow,
        FlatMenu,
        WorkAreaInternal,
        WorkArea,

        IconMetrics,

        KeyboardCues,
        KeyboardDelay,
        KeyboardPreference,
        KeyboardSpeed,
        SnapToDefaultButton,
        WheelScrollLines,
        MouseHoverTime,
        MouseHoverHeight,
        MouseHoverWidth,

        MenuDropAlignment,
        MenuFade,
        MenuShowDelay,

        ComboBoxAnimation,
        ClientAreaAnimation,
        CursorShadow,
        GradientCaptions,
        HotTracking,
        ListBoxSmoothScrolling,
        MenuAnimation,
        SelectionFade,
        StylusHotTracking,
        ToolTipAnimation,
        ToolTipFade,
        UIEffects,

        MinimizeAnimation,
        Border,
        CaretWidth,
        ForegroundFlashCount,
        DragFullWindows,
        NonClientMetrics,

        ThinHorizontalBorderHeight,
        ThinVerticalBorderWidth,
        CursorWidth,
        CursorHeight,
        ThickHorizontalBorderHeight,
        ThickVerticalBorderWidth,
        MinimumHorizontalDragDistance,
        MinimumVerticalDragDistance,
        FixedFrameHorizontalBorderHeight,
        FixedFrameVerticalBorderWidth,
        FocusHorizontalBorderHeight,
        FocusVerticalBorderWidth,
        FullPrimaryScreenWidth,
        FullPrimaryScreenHeight,
        HorizontalScrollBarButtonWidth,
        HorizontalScrollBarHeight,
        HorizontalScrollBarThumbWidth,
        IconWidth,
        IconHeight,
        IconGridWidth,
        IconGridHeight,
        MaximizedPrimaryScreenWidth,
        MaximizedPrimaryScreenHeight,
        MaximumWindowTrackWidth,
        MaximumWindowTrackHeight,
        MenuCheckmarkWidth,
        MenuCheckmarkHeight,
        MenuButtonWidth,
        MenuButtonHeight,
        MinimumWindowWidth,
        MinimumWindowHeight,
        MinimizedWindowWidth,
        MinimizedWindowHeight,
        MinimizedGridWidth,
        MinimizedGridHeight,
        MinimumWindowTrackWidth,
        MinimumWindowTrackHeight,
        PrimaryScreenWidth,
        PrimaryScreenHeight,
        WindowCaptionButtonWidth,
        WindowCaptionButtonHeight,
        ResizeFrameHorizontalBorderHeight,
        ResizeFrameVerticalBorderWidth,
        SmallIconWidth,
        SmallIconHeight,
        SmallWindowCaptionButtonWidth,
        SmallWindowCaptionButtonHeight,
        VirtualScreenWidth,
        VirtualScreenHeight,
        VerticalScrollBarWidth,
        VerticalScrollBarButtonHeight,
        WindowCaptionHeight,
        KanjiWindowHeight,
        MenuBarHeight,
        VerticalScrollBarThumbHeight,
        IsImmEnabled,
        IsMediaCenter,
        IsMenuDropRightAligned,
        IsMiddleEastEnabled,
        IsMousePresent,
        IsMouseWheelPresent,
        IsPenWindows,
        IsRemotelyControlled,
        IsRemoteSession,
        ShowSounds,
        IsSlowMachine,
        SwapButtons,
        IsTabletPC,
        VirtualScreenLeft,
        VirtualScreenTop,

        PowerLineStatus,

        IsGlassEnabled,
        UxThemeName,
        UxThemeColor,
        WindowCornerRadius,
        WindowGlassColor,
        WindowGlassBrush,
        WindowNonClientFrameThickness,
        WindowResizeBorderThickness,

        NumSlots
    }
#if WPF_XPLAT
    static SystemParameters()
    {
        InitializeVeloraDefaults();
    }

    static partial void InitializeVeloraDefaults();
#endif
}