// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 
//
// Description: 
//              AdornerHitTestResult class, used to return the result from
//              a call to AdornerLayer.AdornerHitTest().
//              See spec at: AdornerLayer Spec.htm
// 

using System.Windows.Documents;

namespace System.Windows.Media;

public class AdornerHitTestResult : PointHitTestResult
{
    internal AdornerHitTestResult(Visual visual, Point pt, Adorner adorner) : base(visual, pt)
    {
        Adorner = adorner;
    }

    public Adorner Adorner { get; }
}