// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.



using System;
using System.Windows;

namespace System.Windows.Controls
{
    internal static class CalendarVisualStates
    {
        public const string StateCalendarButtonUnfocused = "CalendarButtonUnfocused";

        public const string StateCalendarButtonFocused = "CalendarButtonFocused";

        public const string GroupCalendarButtonFocus = "CalendarButtonFocusStates";


        public const string StateNormal = "Normal";

        public const string StateMouseOver = "MouseOver";

        public const string StatePressed = "Pressed";

        public const string StateDisabled = "Disabled";

        public const string GroupCommon = "CommonStates";

        public const string StateUnfocused = "Unfocused";

        public const string StateFocused = "Focused";

        public const string GroupFocus = "FocusStates";

        public const string StateSelected = "Selected";

        public const string StateUnselected = "Unselected";

        public const string GroupSelection = "SelectionStates";

        public const string StateActive = "Active";

        public const string StateInactive = "Inactive";

        public const string GroupActive = "ActiveStates";

        public const string StateUnwatermarked = "Unwatermarked";

        public const string StateWatermarked = "Watermarked";

        public const string GroupWatermark = "WatermarkStates";

        public static void GoToState(Control control, bool useTransitions, params string[] stateNames)
        {
            if (control == null)
            {
                throw new ArgumentNullException("control");
            }

            if (stateNames == null)
            {
                return;
            }

            foreach (string name in stateNames)
            {
                if (VisualStateManager.GoToState(control, name, useTransitions))
                {
                    break;
                }
            }
        }
    }
}