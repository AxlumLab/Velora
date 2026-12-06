// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// 
// Description:
//  The GuidelineSet object represents a set of guidelines
//  used in rendering for better adjusting rendered figures to device pixel grid. 
//

using System.Windows.Media.Animation;
using System.Windows.Media.Composition;

namespace System.Windows.Media;

public partial class GuidelineSet : Animatable, DUCE.IResource
{
    public GuidelineSet()
    {
    }

    internal GuidelineSet(double[] guidelinesX, double[] guidelinesY, bool isDynamic)
    {
        if (guidelinesX != null)
        {
            // Dynamic guideline is defined by a pair of numbers: (coordinate, shift),
            // so the legnth of array should be even.
            Debug.Assert(!isDynamic || guidelinesX.Length % 2 == 0);

            GuidelinesX = new DoubleCollection(guidelinesX);
        }

        if (guidelinesY != null)
        {
            // Dynamic guideline is defined by a pair of numbers: (coordinate, shift),
            // so the legnth of array should be even.
            Debug.Assert(!isDynamic || guidelinesY.Length % 2 == 0);

            GuidelinesY = new DoubleCollection(guidelinesY);
        }

        IsDynamic = isDynamic;
    }

    public GuidelineSet(double[] guidelinesX, double[] guidelinesY)
    {
        if (guidelinesX != null) GuidelinesX = new DoubleCollection(guidelinesX);

        if (guidelinesY != null) GuidelinesY = new DoubleCollection(guidelinesY);
    }
}