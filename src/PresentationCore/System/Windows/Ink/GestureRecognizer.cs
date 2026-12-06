// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.ObjectModel;
using MS.Internal.Ink.GestureRecognition;

namespace System.Windows.Ink;

public sealed class GestureRecognizer : DependencyObject, IDisposable
{
    private bool _disposed;


    private ApplicationGesture[] _enabledGestures;
    private NativeRecognizer _nativeRecognizer;


    public GestureRecognizer() : this(new[] { ApplicationGesture.AllGestures })
    {
    }

    public GestureRecognizer(IEnumerable<ApplicationGesture> enabledApplicationGestures)
    {
        _nativeRecognizer = NativeRecognizer.CreateInstance();
        if (_nativeRecognizer == null)
            //just verify the gestures
            NativeRecognizer.GetApplicationGestureArrayAndVerify(enabledApplicationGestures);
        else
            //
            // we only set this if _nativeRecognizer is non null
            // (available) because there is no way to use this state
            // otherwise.
            //
            SetEnabledGestures(enabledApplicationGestures);
    }


    public bool IsRecognizerAvailable
    {
        get
        {
            VerifyAccess();
            VerifyDisposed();

            if (_nativeRecognizer == null) return false;
            return true;
        }
    }


    public void Dispose()
    {
        VerifyAccess();

        // A simple pattern of the dispose implementation.
        // There is no finalizer since the SafeHandle in the NativeRecognizer will release the context properly.
        if (_disposed) return;

        // 
        // Since the constructor might create a null _nativeRecognizer, 
        // here we have to make sure we do have some thing to dispose. 
        // Otherwise just no-op.
        _nativeRecognizer?.Dispose();
        _nativeRecognizer = null;

        _disposed = true;
    }


    public void SetEnabledGestures(IEnumerable<ApplicationGesture> applicationGestures)
    {
        VerifyAccess();
        VerifyDisposed();
        VerifyRecognizerAvailable();
        //don't verfify the gestures, NativeRecognizer.SetEnabledGestures does it
        // since it is the TAS boundary

        //
        // we don't wrap the COM exceptions generated from the Recognizer
        // with our own exception
        //
        var enabledGestures =
            _nativeRecognizer.SetEnabledGestures(applicationGestures);

        //only update the state when SetEnabledGestures succeeds (since it verifies the array)
        _enabledGestures = enabledGestures;
    }

    public ReadOnlyCollection<ApplicationGesture> GetEnabledGestures()
    {
        VerifyAccess();
        VerifyDisposed();
        VerifyRecognizerAvailable();

        //can be null if the call to SetEnabledGestures failed
        _enabledGestures ??= [];
        return new ReadOnlyCollection<ApplicationGesture>(_enabledGestures);
    }

    public ReadOnlyCollection<GestureRecognitionResult> Recognize(StrokeCollection strokes)
    {
        return RecognizeImpl(strokes);
    }

    // Built into Core, also used by Framework.
    internal ReadOnlyCollection<GestureRecognitionResult> CriticalRecognize(StrokeCollection strokes)
    {
        return RecognizeImpl(strokes);
    }

    private ReadOnlyCollection<GestureRecognitionResult> RecognizeImpl(StrokeCollection strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (strokes.Count > 2) throw new ArgumentException(SR.StrokeCollectionCountTooBig, nameof(strokes));
        VerifyAccess();
        VerifyDisposed();
        VerifyRecognizerAvailable();

        return new ReadOnlyCollection<GestureRecognitionResult>(_nativeRecognizer.Recognize(strokes));
    }


    //verify that there is a recognizer available, throw if not
    private void VerifyRecognizerAvailable()
    {
        if (_nativeRecognizer == null) throw new InvalidOperationException(SR.GestureRecognizerNotAvailable);
    }

    // Verify whether this object has been disposed.
    private void VerifyDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, typeof(GestureRecognizer));
    }
}