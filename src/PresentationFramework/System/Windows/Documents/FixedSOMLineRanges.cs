// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++
    Description:
        Internal helper class that can store a set of sorted lines by their start and end indices
--*/

namespace System.Windows.Documents;

internal class FixedSOMLineRanges
{
    private const double _minLineSeparation = 3; // lines closer than this are considered one line
    private List<double> _end; // where lines end.  Invariant: _end[i] < _start[i+1]

    private List<double> _start; // where lines start.  Invariant: _start[i] < _end[i]

    public double Line { get; set; }

    public List<double> Start
    {
        get
        {
            _start ??= new List<double>();
            return _start;
        }
    }

    public List<double> End
    {
        get
        {
            _end ??= new List<double>();
            return _end;
        }
    }

    public int Count => Start.Count;

    public static double MinLineSeparation => _minLineSeparation;

    public void AddRange(double start, double end)
    {
        for (var i = 0; i < Start.Count;)
            if (start > End[i] + _minLineSeparation)
            {
                i++;
            }
            else if (end + _minLineSeparation < Start[i])
            {
                Start.Insert(i, start);
                End.Insert(i, end);
                return;
            }
            else
            {
                // overlap !!
                if (Start[i] < start) start = Start[i];
                if (End[i] > end) end = End[i];
                Start.RemoveAt(i);
                End.RemoveAt(i);
            }

        Start.Add(start);
        End.Add(end);
    }

    public int GetLineAt(double line)
    {
        //use binary search
        var startIndex = 0;
        var endIndex = Start.Count - 1;
        while (endIndex > startIndex)
        {
            var i = (startIndex + endIndex) >> 1;
            // Invariant: i < endIndex
            if (line > End[i])
                startIndex = i + 1;
            else
                endIndex = i;
        }

        if (startIndex == endIndex && line <= End[startIndex] && line >= Start[startIndex]) return startIndex;

        return -1;
    }
}