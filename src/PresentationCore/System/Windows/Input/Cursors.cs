// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Input;

public static class Cursors
{
    private static readonly int _cursorTypeCount = (int)CursorType.ArrowCD + 1;

    private static readonly Cursor[] _stockCursors = new Cursor[_cursorTypeCount]; //CursorType.ArrowCD = 27
    public static Cursor None => EnsureCursor(CursorType.None);

    public static Cursor No => EnsureCursor(CursorType.No);

    public static Cursor Arrow => EnsureCursor(CursorType.Arrow);

    public static Cursor AppStarting => EnsureCursor(CursorType.AppStarting);

    public static Cursor Cross => EnsureCursor(CursorType.Cross);

    public static Cursor Help => EnsureCursor(CursorType.Help);

    public static Cursor IBeam => EnsureCursor(CursorType.IBeam);

    public static Cursor SizeAll => EnsureCursor(CursorType.SizeAll);

    public static Cursor SizeNESW => EnsureCursor(CursorType.SizeNESW);

    public static Cursor SizeNS => EnsureCursor(CursorType.SizeNS);

    public static Cursor SizeNWSE => EnsureCursor(CursorType.SizeNWSE);

    public static Cursor SizeWE => EnsureCursor(CursorType.SizeWE);

    public static Cursor UpArrow => EnsureCursor(CursorType.UpArrow);

    public static Cursor Wait => EnsureCursor(CursorType.Wait);

    public static Cursor Hand => EnsureCursor(CursorType.Hand);

    public static Cursor Pen => EnsureCursor(CursorType.Pen);

    public static Cursor ScrollNS => EnsureCursor(CursorType.ScrollNS);

    public static Cursor ScrollWE => EnsureCursor(CursorType.ScrollWE);

    public static Cursor ScrollAll => EnsureCursor(CursorType.ScrollAll);

    public static Cursor ScrollN => EnsureCursor(CursorType.ScrollN);

    public static Cursor ScrollS => EnsureCursor(CursorType.ScrollS);

    public static Cursor ScrollW => EnsureCursor(CursorType.ScrollW);

    public static Cursor ScrollE => EnsureCursor(CursorType.ScrollE);

    public static Cursor ScrollNW => EnsureCursor(CursorType.ScrollNW);

    public static Cursor ScrollNE => EnsureCursor(CursorType.ScrollNE);

    public static Cursor ScrollSW => EnsureCursor(CursorType.ScrollSW);

    public static Cursor ScrollSE => EnsureCursor(CursorType.ScrollSE);

    public static Cursor ArrowCD => EnsureCursor(CursorType.ArrowCD);

    internal static Cursor EnsureCursor(CursorType cursorType)
    {
        if (_stockCursors[(int)cursorType] == null) _stockCursors[(int)cursorType] = new Cursor(cursorType);
        return _stockCursors[(int)cursorType];
    }
}