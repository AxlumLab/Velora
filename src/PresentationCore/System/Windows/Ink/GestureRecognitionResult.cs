// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
//
// Description:
//      The implementation of GestureRecognitionResult class

namespace System.Windows.Ink;

public class GestureRecognitionResult
{
    internal GestureRecognitionResult(RecognitionConfidence confidence, ApplicationGesture gesture)
    {
        RecognitionConfidence = confidence;
        ApplicationGesture = gesture;
    }


    public RecognitionConfidence RecognitionConfidence { get; }

    public ApplicationGesture ApplicationGesture { get; }
}