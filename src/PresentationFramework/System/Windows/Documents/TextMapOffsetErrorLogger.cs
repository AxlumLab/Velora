// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: A trace logging manager for collecting debug information. 
//              See doc comments below for more details. 
//
//              The underlying logging infrastructure does the right thing with
//              respect to user opt-in for CEIP. 
//

using System.Collections;
using System.Diagnostics.Tracing;
using MS.Internal.Telemetry.PresentationFramework;

namespace System.Windows.Documents;

// The main definition for Speller is found in Speller.cs. 
// This file holds only the definition for TextMapOffsetErrorLogger.
internal partial class Speller
{
    private class TextMapOffsetErrorLogger
    {
        public enum CalculationModes
        {
            ContentPosition = 0,
            ContextPosition = 1
        }

        private static readonly string TextMapOffsetError = "TextMapOffsetError";

        private static readonly int UnsetValue = -2;

        private DebugInfo _debugInfo;

        public TextMapOffsetErrorLogger(LogicalDirection direction, TextMap textMap, ArrayList segments,
            int positionInSegmentList, int leftWordBreak, int rightWordBreak, int contentOffset)
        {
            _debugInfo = new DebugInfo
            {
                Direction = direction.ToString(),
                SegmentCount = segments.Count,
                SegmentStartsAndLengths = new SegmentInfo[segments.Count],

                PositionInSegmentList = positionInSegmentList,
                LeftWordBreak = leftWordBreak,
                RightWordBreak = rightWordBreak,

                ContentOffSet = contentOffset,
                ContextOffset = UnsetValue,

                CalculationMode = CalculationModes.ContentPosition,

                TextMapText = string.Join(string.Empty, textMap.Text),
                TextMapTextLength = textMap.TextLength,
                TextMapContentStartOffset = textMap.ContentStartOffset,
                TextMapContentEndOffset = textMap.ContentEndOffset
            };

            for (var i = 0; i < segments.Count; i++)
                if (segments[i] is SpellerInteropBase.ITextRange textSegment)
                    _debugInfo.SegmentStartsAndLengths[i] = new SegmentInfo
                    {
                        Start = textSegment.Start,
                        Length = textSegment.Length
                    };
        }

        public int ContextOffset
        {
            set
            {
                _debugInfo.ContextOffset = value;
                _debugInfo.CalculationMode = CalculationModes.ContextPosition;
            }
        }

        public void LogDebugInfo()
        {
            var offset = _debugInfo.CalculationMode == CalculationModes.ContentPosition
                ? _debugInfo.ContentOffSet
                : _debugInfo.ContextOffset;

            // Error condition occurs when the offsets are outside the valid range.
            // The next call to TextMap.MapOffsetToPosition would fail an Invariant.Assert
            // We log relevant details here.
            if (offset < 0 || offset > _debugInfo.TextMapTextLength)
            {
                var logger = TraceLoggingProvider.GetProvider();

                // The data we are about to log contains text being spell-checked. Although this is 
                // not normally expected to be PII, it might very well contain such information. 
                // We'd want to prevent Part A fields that might allow identification or 
                // cross-correlation would be dropped from the event.
                var eventSourceOptions = new EventSourceOptions
                {
                    Keywords = TelemetryEventSource.MeasuresKeyword,
                    Tags = TelemetryEventSource.DropPii
                };

                logger?.Write(TextMapOffsetError, eventSourceOptions, _debugInfo);
            }
        }

        [EventData]
        private struct DebugInfo
        {
            public string Direction { get; set; }

            public int SegmentCount { get; set; }

            public SegmentInfo[] SegmentStartsAndLengths { get; set; }

            public int PositionInSegmentList { get; set; }

            public int LeftWordBreak { get; set; }

            public int RightWordBreak { get; set; }

            public int ContentOffSet { get; set; }

            public int ContextOffset { get; set; }

            public CalculationModes CalculationMode { get; set; }


            public string TextMapText { get; set; }

            public int TextMapTextLength { get; set; }

            public int TextMapContentStartOffset { get; set; }

            public int TextMapContentEndOffset { get; set; }
        }

        [EventData]
        private struct SegmentInfo
        {
            public int Start { get; set; }
            public int Length { get; set; }
        }
    }
}