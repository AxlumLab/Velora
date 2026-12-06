// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

//
//
// 
//
// Description: 
//              AdornerHitTestResult class, used to return the result from
//              a call to AdornerLayer.AdornerHitTest().
//              See spec at: http://avalon/uis/Specs/AdornerLayer%20Spec.htm
// 
//  


using System;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Collections;
using MS.Internal;
using System.Windows.Documents;

namespace System.Windows.Media
{
	public class AdornerHitTestResult : PointHitTestResult
	{
		private readonly Adorner _adorner;

		internal AdornerHitTestResult(Visual visual, Point pt, Adorner adorner) : base(visual, pt)
		{
			_adorner = adorner;
		}

		public Adorner Adorner
		{
			get
			{
				return _adorner;
			}
		}
	}
}
