// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: An interface representing the presentation of an ITextContainer.
//

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Media;
// AsyncCompletedEventArgs
// ReadOnlyCollection

// GlyphRun

namespace System.Windows.Documents;

internal interface ITextView
{
    UIElement RenderScope { get; }

    ITextContainer TextContainer { get; }

    bool IsValid { get; }

    bool RendersOwnSelection { get; }

    ReadOnlyCollection<TextSegment> TextSegments { get; }


    ITextPointer GetTextPositionFromPoint(Point point, bool snapToText);

    Rect GetRectangleFromTextPosition(ITextPointer position);

    Rect GetRawRectangleFromTextPosition(ITextPointer position, out Transform transform);

    Geometry GetTightBoundingGeometryFromTextPositions(ITextPointer startPosition, ITextPointer endPosition);

    ITextPointer GetPositionAtNextLine(ITextPointer position, double suggestedX, int count, out double newSuggestedX,
        out int linesMoved);

    ITextPointer GetPositionAtNextPage(ITextPointer position, Point suggestedOffset, int count,
        out Point newSuggestedOffset, out int pagesMoved);

    bool IsAtCaretUnitBoundary(ITextPointer position);

    ITextPointer GetNextCaretUnitPosition(ITextPointer position, LogicalDirection direction);

    ITextPointer GetBackspaceCaretUnitPosition(ITextPointer position);

    TextSegment GetLineRange(ITextPointer position);

    ReadOnlyCollection<GlyphRun> GetGlyphRuns(ITextPointer start, ITextPointer end);

    bool Contains(ITextPointer position);

    void BringPositionIntoViewAsync(ITextPointer position, object userState);

    void BringPointIntoViewAsync(Point point, object userState);

    void BringLineIntoViewAsync(ITextPointer position, double suggestedX, int count, object userState);

    void BringPageIntoViewAsync(ITextPointer position, Point suggestedOffset, int count, object userState);

    void CancelAsync(object userState);

    bool Validate();

    bool Validate(Point point);

    bool Validate(ITextPointer position);

    void ThrottleBackgroundTasksForUserInput();


    event BringPositionIntoViewCompletedEventHandler BringPositionIntoViewCompleted;

    event BringPointIntoViewCompletedEventHandler BringPointIntoViewCompleted;

    event BringLineIntoViewCompletedEventHandler BringLineIntoViewCompleted;

    event BringPageIntoViewCompletedEventHandler BringPageIntoViewCompleted;

    event EventHandler Updated;
}

internal delegate void BringPositionIntoViewCompletedEventHandler(object sender,
    BringPositionIntoViewCompletedEventArgs e);

internal delegate void BringPointIntoViewCompletedEventHandler(object sender, BringPointIntoViewCompletedEventArgs e);

internal delegate void BringLineIntoViewCompletedEventHandler(object sender, BringLineIntoViewCompletedEventArgs e);

internal delegate void BringPageIntoViewCompletedEventHandler(object sender, BringPageIntoViewCompletedEventArgs e);

internal class BringPositionIntoViewCompletedEventArgs : AsyncCompletedEventArgs
{
    public BringPositionIntoViewCompletedEventArgs(ITextPointer position, bool succeeded, Exception error,
        bool cancelled, object userState)
        : base(error, cancelled, userState)
    {
        //_position = position;
        //_succeeded = succeeded;
    }

    // Position of an object/character.
    //private readonly ITextPointer _position;

    // Whether operation was successful.
    //private readonly bool _succeeded;
}

internal class BringPointIntoViewCompletedEventArgs : AsyncCompletedEventArgs
{
    private readonly Point _point;

    private readonly ITextPointer _position;

    public BringPointIntoViewCompletedEventArgs(Point point, ITextPointer position, bool succeeded, Exception error,
        bool cancelled, object userState)
        : base(error, cancelled, userState)
    {
        _point = point;
        _position = position;
        //_succeeded = succeeded;
    }

    public Point Point
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _point;
        }
    }

    public ITextPointer Position
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _position;
        }
    }

    // Whether operation was successful.
    //private readonly bool _succeeded;
}

internal class BringLineIntoViewCompletedEventArgs : AsyncCompletedEventArgs
{
    // The suggestedX parameter is the suggested X offset, in pixels, of 
    // the TextPointer on the destination line.
    //private readonly double _suggestedX;

    private readonly int _count;

    private readonly ITextPointer _newPosition;

    private readonly double _newSuggestedX;

    private readonly ITextPointer _position;

    public BringLineIntoViewCompletedEventArgs(ITextPointer position, double suggestedX, int count,
        ITextPointer newPosition, double newSuggestedX, int linesMoved, bool succeeded, Exception error, bool cancelled,
        object userState)
        : base(error, cancelled, userState)
    {
        _position = position;
        //_suggestedX = suggestedX;
        _count = count;
        _newPosition = newPosition;
        _newSuggestedX = newSuggestedX;
        //_linesMoved = linesMoved;
        //_succeeded = succeeded;
    }

    public ITextPointer Position
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _position;
        }
    }

    public int Count
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _count;
        }
    }

    public ITextPointer NewPosition
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _newPosition;
        }
    }

    public double NewSuggestedX
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _newSuggestedX;
        }
    }

    // Indicates the number of lines moved, which may be less than count if there is no more content.
    //private readonly int _linesMoved;

    // Whether operation was successful.
    //private readonly bool _succeeded;
}

internal class BringPageIntoViewCompletedEventArgs : AsyncCompletedEventArgs
{
    // The suggestedX parameter is the suggested X offset, in pixels, of 
    // the TextPointer on the destination line.
    //private readonly double _suggestedX;

    private readonly int _count;

    private readonly ITextPointer _newPosition;

    private readonly Point _newSuggestedOffset;

    private readonly ITextPointer _position;

    public BringPageIntoViewCompletedEventArgs(ITextPointer position, Point suggestedOffset, int count,
        ITextPointer newPosition, Point newSuggestedOffset, int pagesMoved, bool succeeded, Exception error,
        bool cancelled, object userState)
        : base(error, cancelled, userState)
    {
        _position = position;
        //_suggestedX = suggestedX;
        _count = count;
        _newPosition = newPosition;
        _newSuggestedOffset = newSuggestedOffset;
        //_linesMoved = linesMoved;
        //_succeeded = succeeded;
    }

    public ITextPointer Position
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _position;
        }
    }

    public int Count
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _count;
        }
    }

    public ITextPointer NewPosition
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _newPosition;
        }
    }

    public Point NewSuggestedOffset
    {
        get
        {
            // Raise an exception if the operation failed or was cancelled.
            RaiseExceptionIfNecessary();
            return _newSuggestedOffset;
        }
    }

    // Indicates the number of lines moved, which may be less than count if there is no more content.
    //private readonly int _linesMoved;

    // Whether operation was successful.
    //private readonly bool _succeeded;
}