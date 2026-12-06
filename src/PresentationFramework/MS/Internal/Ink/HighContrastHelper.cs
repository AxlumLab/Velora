// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      A helper class for tracking the change of the system high contrast setting.
//
// Features:
//


using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace MS.Internal.Ink;

internal abstract class HighContrastCallback
{
    internal abstract Dispatcher Dispatcher { get; }

    internal abstract void TurnHighContrastOn(Color highContrastColor);

    internal abstract void TurnHighContrastOff();
}

internal static class HighContrastHelper
{
    private const int CleanTolerance = 100;


    private static readonly object __lock = new();
    private static readonly List<WeakReference> __highContrastCallbackList;
    private static int __increaseCount;


    static HighContrastHelper()
    {
        __highContrastCallbackList = new List<WeakReference>();
        __increaseCount = 0;
    }


    internal static void RegisterHighContrastCallback(HighContrastCallback highContrastCallback)
    {
        lock (__lock)
        {
            var count = __highContrastCallbackList.Count;
            var i = 0;
            var j = 0;

            // Every 100 items, We go through the list to remove the references
            // which have been collected by GC.
            if (__increaseCount > CleanTolerance)
            {
                while (i < count)
                {
                    var weakRef = __highContrastCallbackList[j];
                    if (weakRef.IsAlive)
                        j++;
                    else
                        // Remove the unavaliable reference from the list
                        __highContrastCallbackList.RemoveAt(j);
                    i++;
                }

                // Reset the count
                __increaseCount = 0;
            }

            __highContrastCallbackList.Add(new WeakReference(highContrastCallback));
            __increaseCount++;
        }
    }

    internal static void OnSettingChanged()
    {
        UpdateHighContrast();
    }


    private static void UpdateHighContrast()
    {
        lock (__lock)
        {
            var count = __highContrastCallbackList.Count;
            var i = 0;
            var j = 0;

            // Now go through the list,
            // And we will notify the alive callbacks 
            // or remove the references which have been collected by GC.
            while (i < count)
            {
                var weakRef = __highContrastCallbackList[j];
                if (weakRef.IsAlive)
                {
                    var highContrastCallback = weakRef.Target as HighContrastCallback;

                    if (highContrastCallback.Dispatcher != null)
                        highContrastCallback.Dispatcher.BeginInvoke(DispatcherPriority.Background,
                            new UpdateHighContrastCallback(OnUpdateHighContrast),
                            highContrastCallback);
                    else
                        OnUpdateHighContrast(highContrastCallback);

                    j++;
                }
                else
                {
                    // Remove the dead ones
                    __highContrastCallbackList.RemoveAt(j);
                }

                i++;
            }

            // Reset the count
            __increaseCount = 0;
        }
    }

    private static void OnUpdateHighContrast(HighContrastCallback highContrastCallback)
    {
        // Get the current setting.
        var isHighContrast = SystemParameters.HighContrast;
        var windowTextColor = SystemColors.WindowTextColor;

        if (isHighContrast)
            highContrastCallback.TurnHighContrastOn(windowTextColor);
        else
            highContrastCallback.TurnHighContrastOff();
    }

    private delegate void UpdateHighContrastCallback(HighContrastCallback highContrastCallback);
}