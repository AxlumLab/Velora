// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Windows.Media;
using MS.Win32;

namespace System.Windows;

public static partial class SystemParameters
{
    static partial void InitializeVeloraDefaults()
    {
        static NativeMethods.LOGFONT CreateDefaultLogFont()
        {
            return new NativeMethods.LOGFONT
            {
                lfHeight = -12,
                lfWeight = 400,
                lfCharSet = 1,
                lfFaceName = "sans-serif"
            };
        }

        _dpiX = 96;
        _setDpiX = false;

        _isGlassEnabled = false;
        _uxThemeName = "Classic";
        _uxThemeColor = string.Empty;
        _windowCornerRadius = new CornerRadius(0);
        _windowGlassColor = Color.FromArgb(255, 185, 209, 234);
        var glassBrush = new SolidColorBrush(_windowGlassColor);
        glassBrush.Freeze();
        _windowGlassBrush = glassBrush;
        _windowNonClientFrameThickness = new Thickness(0);
        _windowResizeBorderThickness = new Thickness(0);

        _focusBorderWidth = 1.0;
        _focusBorderHeight = 1.0;
        _highContrast = false;
        _mouseVanish = false;

        _dropShadow = true;
        _flatMenu = true;
        _workAreaInternal = new NativeMethods.RECT { left = 0, top = 0, right = 1920, bottom = 1040 };
        _workArea = new Rect(0, 0, 1920, 1040);

        _iconMetrics = new NativeMethods.ICONMETRICS
        {
            iHorzSpacing = 75,
            iVertSpacing = 75,
            iTitleWrap = 1,
            lfFont = CreateDefaultLogFont()
        };

        _keyboardCues = false;
        _keyboardDelay = 1;
        _keyboardPref = false;
        _keyboardSpeed = 31;
        _snapToDefButton = false;
        _wheelScrollLines = 3;
        _mouseHoverTime = 400;
        _mouseHoverHeight = 4.0;
        _mouseHoverWidth = 4.0;

        _menuDropAlignment = false;
        _menuFade = false;
        _menuShowDelay = 400;

        _comboBoxAnimation = false;
        _clientAreaAnimation = false;
        _cursorShadow = false;
        _gradientCaptions = false;
        _hotTracking = true;
        _listBoxSmoothScrolling = true;
        _menuAnimation = false;
        _selectionFade = false;
        _stylusHotTracking = false;
        _toolTipAnimation = false;
        _tooltipFade = false;
        _uiEffects = false;

        _minAnimation = false;
        _border = 1;
        _caretWidth = 1.0;
        _dragFullWindows = true;
        _foregroundFlashCount = 3;

        _ncm = new NativeMethods.NONCLIENTMETRICS
        {
            iBorderWidth = 1,
            iScrollWidth = 17,
            iScrollHeight = 17,
            iCaptionWidth = 32,
            iCaptionHeight = 22,
            lfCaptionFont = CreateDefaultLogFont(),
            iSmCaptionWidth = 22,
            iSmCaptionHeight = 22,
            lfSmCaptionFont = CreateDefaultLogFont(),
            iMenuWidth = 19,
            iMenuHeight = 19,
            lfMenuFont = CreateDefaultLogFont(),
            lfStatusFont = CreateDefaultLogFont(),
            lfMessageFont = CreateDefaultLogFont()
        };

        _thinHorizontalBorderHeight = 1.0;
        _thinVerticalBorderWidth = 1.0;
        _cursorWidth = 32.0;
        _cursorHeight = 32.0;
        _thickHorizontalBorderHeight = 4.0;
        _thickVerticalBorderWidth = 4.0;
        _minimumHorizontalDragDistance = 4.0;
        _minimumVerticalDragDistance = 4.0;
        _fixedFrameHorizontalBorderHeight = 3.0;
        _fixedFrameVerticalBorderWidth = 3.0;
        _focusHorizontalBorderHeight = 1.0;
        _focusVerticalBorderWidth = 1.0;
        _fullPrimaryScreenWidth = 1920.0;
        _fullPrimaryScreenHeight = 1040.0;
        _horizontalScrollBarHeight = 17.0;
        _horizontalScrollBarButtonWidth = 17.0;
        _horizontalScrollBarThumbWidth = 17.0;
        _iconWidth = 32.0;
        _iconHeight = 32.0;
        _iconGridWidth = 75.0;
        _iconGridHeight = 75.0;
        _maximizedPrimaryScreenWidth = 1920.0;
        _maximizedPrimaryScreenHeight = 1040.0;
        _maximumWindowTrackWidth = 1920.0;
        _maximumWindowTrackHeight = 1080.0;
        _menuCheckmarkWidth = 15.0;
        _menuCheckmarkHeight = 15.0;
        _menuButtonWidth = 19.0;
        _menuButtonHeight = 19.0;
        _minimumWindowWidth = 136.0;
        _minimumWindowHeight = 39.0;
        _minimizedWindowWidth = 160.0;
        _minimizedWindowHeight = 28.0;
        _minimizedGridWidth = 160.0;
        _minimizedGridHeight = 28.0;
        _minimumWindowTrackWidth = 136.0;
        _minimumWindowTrackHeight = 39.0;
        _primaryScreenWidth = 1920.0;
        _primaryScreenHeight = 1080.0;
        _windowCaptionButtonWidth = 32.0;
        _windowCaptionButtonHeight = 22.0;
        _resizeFrameHorizontalBorderHeight = 4.0;
        _resizeFrameVerticalBorderWidth = 4.0;
        _smallIconWidth = 16.0;
        _smallIconHeight = 16.0;
        _smallWindowCaptionButtonWidth = 22.0;
        _smallWindowCaptionButtonHeight = 22.0;
        _virtualScreenWidth = 1920.0;
        _virtualScreenHeight = 1080.0;
        _verticalScrollBarWidth = 17.0;
        _verticalScrollBarButtonHeight = 17.0;
        _windowCaptionHeight = 22.0;
        _kanjiWindowHeight = 0.0;
        _menuBarHeight = 19.0;
        _verticalScrollBarThumbHeight = 17.0;
        _isImmEnabled = false;
        _isMediaCenter = false;
        _isMenuDropRightAligned = false;
        _isMiddleEastEnabled = false;
        _isMousePresent = true;
        _isMouseWheelPresent = true;
        _isPenWindows = false;
        _isRemotelyControlled = false;
        _isRemoteSession = false;
        _showSounds = false;
        _isSlowMachine = false;
        _swapButtons = false;
        _isTabletPC = false;
        _virtualScreenLeft = 0.0;
        _virtualScreenTop = 0.0;
        _powerLineStatus = PowerLineStatus.Online;

        _cacheValid.SetAll(true);
    }
}

public static partial class SystemColors
{
    static partial void InitializeVeloraDefaults()
    {
        static void SetSlot(CacheSlot slot, byte r, byte g, byte b)
        {
            var color = Color.FromRgb(r, g, b);
            _colorCache[(int)slot] = color;
            _colorCacheValid[(int)slot] = true;

            var brush = new SolidColorBrush(color);
            brush.Freeze();
            _brushCache[(int)slot] = brush;
            _brushCacheValid[(int)slot] = true;
        }

        SetSlot(CacheSlot.ActiveBorder, 180, 180, 180);
        SetSlot(CacheSlot.ActiveCaption, 153, 180, 209);
        SetSlot(CacheSlot.ActiveCaptionText, 0, 0, 0);
        SetSlot(CacheSlot.AppWorkspace, 171, 171, 171);
        SetSlot(CacheSlot.Control, 240, 240, 240);
        SetSlot(CacheSlot.ControlDark, 160, 160, 160);
        SetSlot(CacheSlot.ControlDarkDark, 105, 105, 105);
        SetSlot(CacheSlot.ControlLight, 227, 227, 227);
        SetSlot(CacheSlot.ControlLightLight, 255, 255, 255);
        SetSlot(CacheSlot.ControlText, 0, 0, 0);
        SetSlot(CacheSlot.Desktop, 0, 0, 0);
        SetSlot(CacheSlot.GradientActiveCaption, 185, 209, 234);
        SetSlot(CacheSlot.GradientInactiveCaption, 215, 228, 242);
        SetSlot(CacheSlot.GrayText, 109, 109, 109);
        SetSlot(CacheSlot.Highlight, 0, 120, 215);
        SetSlot(CacheSlot.HighlightText, 255, 255, 255);
        SetSlot(CacheSlot.HotTrack, 0, 102, 204);
        SetSlot(CacheSlot.InactiveBorder, 244, 247, 252);
        SetSlot(CacheSlot.InactiveCaption, 191, 205, 219);
        SetSlot(CacheSlot.InactiveCaptionText, 0, 0, 0);
        SetSlot(CacheSlot.Info, 255, 255, 225);
        SetSlot(CacheSlot.InfoText, 0, 0, 0);
        SetSlot(CacheSlot.Menu, 240, 240, 240);
        SetSlot(CacheSlot.MenuBar, 240, 240, 240);
        SetSlot(CacheSlot.MenuHighlight, 51, 153, 255);
        SetSlot(CacheSlot.MenuText, 0, 0, 0);
        SetSlot(CacheSlot.ScrollBar, 200, 200, 200);
        SetSlot(CacheSlot.Window, 255, 255, 255);
        SetSlot(CacheSlot.WindowFrame, 100, 100, 100);
        SetSlot(CacheSlot.WindowText, 0, 0, 0);
        SetSlot(CacheSlot.AccentColor, 0, 120, 215);
        SetSlot(CacheSlot.AccentColorLight1, 66, 156, 227);
        SetSlot(CacheSlot.AccentColorLight2, 118, 185, 237);
        SetSlot(CacheSlot.AccentColorLight3, 166, 212, 247);
        SetSlot(CacheSlot.AccentColorDark1, 0, 99, 177);
        SetSlot(CacheSlot.AccentColorDark2, 0, 78, 140);
        SetSlot(CacheSlot.AccentColorDark3, 0, 57, 102);
    }
}

#endif