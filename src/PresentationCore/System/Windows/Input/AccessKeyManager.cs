// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Globalization;
using System.Windows.Interop;
using MS.Internal;

namespace System.Windows.Input;

public sealed class AccessKeyManager
{
    public static readonly RoutedEvent AccessKeyPressedEvent = EventManager.RegisterRoutedEvent(
        "AccessKeyPressed", RoutingStrategy.Bubble, typeof(AccessKeyPressedEventHandler), typeof(AccessKeyManager));


    // Overview: Algorithm to look up access key from the element for which it is a target.
    //           
    //     When the AccessKeyCharacter for an element is requested we see if there
    //     is a corresponding AccessKeyElement stashed on the element.  If there is,
    //     raise the AccessKeyPressed event on it to see if that element is  still the 
    //     target for it.  If not, go through all registered accesskeys and get their 
    //     targets until we find the desired element.  The "primary" access key character
    //     is the first one we find.
    //     
    //     Note: The algorithm ends up being O(n) for each request for AccessKeyCharacter 
    //     because there is no mapping from AccessKeyElement to its "primary" character.
    //     Maintaining this would require storing a hash from AccessKeyElement to character
    //     or requiring that each element registered implement an interface or some other
    //     kind of contract.  Because we don't keep track of this or enforce this, to find 
    //     the "primary" character we must go through all registered pairs of 
    //     (character, element) to find the character -- O(n).
    //
    //     This ends up being just fine, because in any given context there shouldn't be
    //     so many elements registered that this cost is at all noticable.
    //

    private static readonly DependencyProperty AccessKeyElementProperty =
        DependencyProperty.RegisterAttached("AccessKeyElement", typeof(WeakReference), typeof(AccessKeyManager));

    [ThreadStatic] private static AccessKeyManager _accessKeyManager;


    // Map: string -> ArrayList of WeakReferences to IInputElements
    private readonly Hashtable _keyToElements = new(10);


    private AccessKeyManager()
    {
        InputManager.Current.PostProcessInput += PostProcessInput;
    }


    private static AccessKeyManager Current
    {
        get
        {
            _accessKeyManager ??= new AccessKeyManager();
            return _accessKeyManager;
        }
    }

    public static void Register(string key, IInputElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        key = NormalizeKey(key);

        var akm = Current;

        lock (akm._keyToElements)
        {
            var elements = (ArrayList)akm._keyToElements[key];

            if (elements == null)
            {
                elements = new ArrayList(1);
                akm._keyToElements[key] = elements;
            }
            else
            {
                // There were some elements there, remove dead ones
                PurgeDead(elements, null);
            }

            elements.Add(new WeakReference(element));
        }
    }

    public static void Unregister(string key, IInputElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        key = NormalizeKey(key);

        var akm = Current;

        lock (akm._keyToElements)
        {
            // Get all elements bound to this key and remove this element
            var elements = (ArrayList)akm._keyToElements[key];

            if (elements != null)
            {
                PurgeDead(elements, element);
                if (elements.Count == 0) akm._keyToElements.Remove(key);
            }
        }
    }

    public static bool IsKeyRegistered(object scope, string key)
    {
        key = NormalizeKey(key);

        var akm = Current;
        var targets = akm.GetTargetsForScope(scope, key, null, AccessKeyInformation.Empty);
        return targets != null && targets.Count > 0;
    }

    public static bool ProcessKey(object scope, string key, bool isMultiple)
    {
        key = NormalizeKey(key);

        var akm = Current;
        return akm.ProcessKeyForScope(scope, key, isMultiple, false) == ProcessKeyResult.MoreMatches;
    }

    private static string NormalizeKey(string key)
    {
        ArgumentNullException.ThrowIfNull(key);

        var firstCharacter = StringInfo.GetNextTextElement(key);

        if (key != firstCharacter)
            throw new ArgumentException(SR.Format(SR.AccessKeyManager_NotAUnicodeCharacter, "key"));

        return firstCharacter.ToUpperInvariant();
    }

    public static void AddAccessKeyPressedHandler(DependencyObject element, AccessKeyPressedEventHandler handler)
    {
        UIElement.AddHandler(element, AccessKeyPressedEvent, handler);
    }

    public static void RemoveAccessKeyPressedHandler(DependencyObject element, AccessKeyPressedEventHandler handler)
    {
        UIElement.RemoveHandler(element, AccessKeyPressedEvent, handler);
    }

    private void PostProcessInput(object sender, ProcessInputEventArgs e)
    {
        if (e.StagingItem.Input.Handled) return;

        if (e.StagingItem.Input.RoutedEvent == Keyboard.KeyDownEvent)
            OnKeyDown((KeyEventArgs)e.StagingItem.Input);
        else if (e.StagingItem.Input.RoutedEvent == TextCompositionManager.TextInputEvent)
            OnText((TextCompositionEventArgs)e.StagingItem.Input);
    }

    // Assumes key is already a single unicode character
    private ProcessKeyResult ProcessKeyForSender(object sender, string key, bool existsElsewhere, bool userInitiated)
    {
        // This comes from OnKeyDown or OnText and though it is a single character it might not be uppercased.
        key = key.ToUpperInvariant();

        var inputElementSender = sender as IInputElement;
        var targets = GetTargetsForSender(inputElementSender, key);

        return ProcessKey(targets, key, existsElsewhere, userInitiated);
    }

    // Assumes key is already a single unicode character AND is uppercased
    private ProcessKeyResult ProcessKeyForScope(object scope, string key, bool existsElsewhere, bool userInitiated)
    {
        var targets = GetTargetsForScope(scope, key, null, AccessKeyInformation.Empty);

        return ProcessKey(targets, key, existsElsewhere, userInitiated);
    }

    private ProcessKeyResult ProcessKey(List<IInputElement> targets, string key, bool existsElsewhere,
        bool userInitiated)
    {
        if (targets != null)
        {
            var oneUIElement = true;
            UIElement invokeUIElement = null;
            var lastWasAccessed = false;

            var chosenIndex = 0;
            for (var i = 0; i < targets.Count; i++)
            {
                var target = targets[i] as UIElement;
                Debug.Assert(target != null, "Targets should only be UIElements");
                if (!target.IsEnabled)
                    continue;

                if (invokeUIElement == null)
                {
                    invokeUIElement = target;
                    chosenIndex = i;
                }
                else
                {
                    if (lastWasAccessed)
                    {
                        invokeUIElement = target;
                        chosenIndex = i;
                    }

                    oneUIElement = false;
                }

                // 
                lastWasAccessed = target.HasEffectiveKeyboardFocus;
            }

            if (invokeUIElement != null)
            {
                AccessKeyEventArgs args = new(key, !oneUIElement || existsElsewhere, userInitiated);
                try
                {
                    invokeUIElement.InvokeAccessKey(args);
                }
                finally
                {
                    args.ClearUserInitiated();
                }

                return chosenIndex == targets.Count - 1 ? ProcessKeyResult.LastMatch : ProcessKeyResult.MoreMatches;
            }
        }

        return ProcessKeyResult.NoMatch;
    }

    private void OnText(TextCompositionEventArgs e)
    {
        // AccessKeyManager handles both text and system text.
        var text = e.Text;
        if (text == null || text.Length == 0) text = e.SystemText;

        if (text != null && text.Length > 0)
            if (ProcessKeyForSender(e.OriginalSource, text, false, e.UserInitiated) != ProcessKeyResult.NoMatch)
                e.Handled = true;
    }

    private void OnKeyDown(KeyEventArgs e)
    {
        var keyboard = (KeyboardDevice)e.Device;

        string text = null;
        switch (e.RealKey)
        {
            case Key.Enter:
                text = "\x000D";
                break;

            case Key.Escape:
                text = "\x001B";
                break;
        }

        if (text != null)
            if (ProcessKeyForSender(e.OriginalSource, text, false, e.UserInitiated) != ProcessKeyResult.NoMatch)
                e.Handled = true;
    }

    private List<IInputElement> GetTargetsForSender(IInputElement sender, string key)
    {
        // Find the scope for the sender -- will be matched against the possible targets' scopes
        var senderInfo = GetInfoForElement(sender, key);

        return GetTargetsForScope(senderInfo.Scope, key, sender, senderInfo);
    }

    private List<IInputElement> GetTargetsForScope(object scope, string key, IInputElement sender,
        AccessKeyInformation senderInfo)
    {
        // null scope defaults to the active window
        if (scope == null)
        {
            scope = CriticalGetActiveSource();

            // if there is no active scope then give up
            if (scope == null) return null;
        }

        if (CoreCompatibilityPreferences.GetIsAltKeyRequiredInAccessKeyDefaultScope() &&
            scope is PresentationSource && (Keyboard.Modifiers & ModifierKeys.Alt) != ModifierKeys.Alt)
            // If AltKey is required and it isnt pressed then dont match against any targets
            return null;

        //Scoping:
        //    1) When key is pressed, find matching AKs -> S
        //    3) find scope for keyevent.Source
        //    4) find scope for everything in S. throw away those that don't match.
        //    5) Final selection uses S.  yay!
        // 
        // 
        List<IInputElement> possibleElements;
        lock (_keyToElements)
        {
            possibleElements = CopyAndPurgeDead(_keyToElements[key] as ArrayList);
        }

        if (possibleElements == null) return null;

        List<IInputElement> finalTargets = new(1);

        // Go through all the possible elements, find the interesting candidates
        for (var i = 0; i < possibleElements.Count; i++)
        {
            var element = possibleElements[i];
            if (element != sender)
            {
                if (IsTargetable(element))
                {
                    var elementInfo = GetInfoForElement(element, key);

                    if (elementInfo.target == null) continue;

                    if (scope == elementInfo.Scope) finalTargets.Add(elementInfo.target);
                }
            }
            else
            {
                // This is the same element that sent the event so it must be in the same scope.  
                // Just add it to the final targets
                if (senderInfo.target != null) finalTargets.Add(senderInfo.target);
            }
        }

        return finalTargets;
    }

    private AccessKeyInformation GetInfoForElement(IInputElement element, string key)
    {
        AccessKeyInformation info = new();
        if (element != null)
        {
            AccessKeyPressedEventArgs args = new(key);

            element.RaiseEvent(args);
            info.Scope = args.Scope;
            info.target = args.Target;
            info.Scope ??= GetSourceForElement(element);
        }
        else
        {
            info.Scope = CriticalGetActiveSource();
        }

        return info;
    }

    private PresentationSource GetSourceForElement(IInputElement element)
    {
        PresentationSource source = null;

        // Use internal helpers to try to find the source of the element.
        // Because IInputElements can move around without notification we need to
        // look up the source every time.
        if (element is DependencyObject elementDO)
        {
            var containingVisual = InputElement.GetContainingVisual(elementDO);

            if (containingVisual != null) source = PresentationSource.CriticalFromVisual(containingVisual);
        }

        // NOTE: source can be null but IsTargetable(element) == true if the
        // element is in an orphaned tree but the tree has not yet been garbage collected.  
        return source;
    }

    private PresentationSource GetActiveSource()
    {
        IntPtr hwnd = MS.Win32.UnsafeNativeMethods.GetActiveWindow();
        if (hwnd != IntPtr.Zero)
            return HwndSource.FromHwnd(hwnd);

        return null;
    }

    private PresentationSource CriticalGetActiveSource()
    {
        IntPtr hwnd = MS.Win32.UnsafeNativeMethods.GetActiveWindow();
        if (hwnd != IntPtr.Zero)
            return HwndSource.CriticalFromHwnd(hwnd);

        return null;
    }


    private bool IsTargetable(IInputElement element)
    {
        var uielement = InputElement.GetContainingUIElement((DependencyObject)element);

        // For an element to be a valid target it must be visible and enabled
        if (uielement != null
            && IsVisible(uielement)
            && IsEnabled(uielement))
            return true;

        return false;
    }

    private static bool IsVisible(DependencyObject element)
    {
        while (element != null)
        {
            Visibility visibility;
            var uiElem3D = element as UIElement3D;

            if (element is UIElement uiElem)
                visibility = uiElem.Visibility;
            else
                visibility = uiElem3D.Visibility;

            if (visibility != Visibility.Visible) return false;

            element = UIElementHelper.GetUIParent(element);
        }

        return true;
    }

    // returns whether the given DO is enabled or not
    private static bool IsEnabled(DependencyObject element)
    {
        return (bool)element.GetValue(UIElement.IsEnabledProperty);
    }

    private static void PurgeDead(ArrayList elements, object elementToRemove)
    {
        for (var i = 0; i < elements.Count;)
        {
            var weakReference = (WeakReference)elements[i];
            var element = weakReference.Target;

            if (element == null || element == elementToRemove)
                elements.RemoveAt(i);
            else
                i++;
        }
    }

    private static List<IInputElement> CopyAndPurgeDead(ArrayList elements)
    {
        if (elements == null) return null;

        List<IInputElement> copy = new(elements.Count);

        for (var i = 0; i < elements.Count;)
        {
            var weakReference = (WeakReference)elements[i];
            var element = weakReference.Target;

            if (element == null)
            {
                elements.RemoveAt(i);
            }
            else
            {
                Debug.Assert(element is IInputElement,
                    "Element in AccessKeyManager store was not of type IInputElement");
                copy.Add((IInputElement)element);
                i++;
            }
        }

        return copy;
    }


    internal static string InternalGetAccessKeyCharacter(DependencyObject d)
    {
        return Current.GetAccessKeyCharacter(d);
    }

    private string GetAccessKeyCharacter(DependencyObject d)
    {
        // See what the local value for AccessKeyElement is first and start with that.
        var cachedElementWeakRef = (WeakReference)d.GetValue(AccessKeyElementProperty);
        var accessKeyElement = cachedElementWeakRef != null ? (IInputElement)cachedElementWeakRef.Target : null;

        if (accessKeyElement != null)
        {
            // First figure out if the target of accessKeyElement is still "d", then go find
            // the "primary" character for the accessKeyElement.  

            AccessKeyPressedEventArgs accessKeyPressedEventArgs = new();
            accessKeyElement.RaiseEvent(accessKeyPressedEventArgs);
            if (accessKeyPressedEventArgs.Target == d)
                // Because there is no way to get at the access key element's character from the
                // element (there is no interface or anything) we have to go through all registered 
                // access keys and see if this access key element is still registered and what its
                // "primary" character is.
                foreach (DictionaryEntry entry in Current._keyToElements)
                {
                    var elements = (ArrayList)entry.Value;
                    for (var i = 0; i < elements.Count; i++)
                    {
                        // If this element matches accessKeyElement, then return the current character
                        var currentElementWeakRef = (WeakReference)elements[i];

                        if (currentElementWeakRef.Target == accessKeyElement) return (string)entry.Key;
                    }
                }
        }


        // There was no access key stored or it no longer matched.  Clear out the cache and figure it out again.
        d.ClearValue(AccessKeyElementProperty);

        foreach (DictionaryEntry entry in Current._keyToElements)
        {
            var elements = (ArrayList)entry.Value;
            for (var i = 0; i < elements.Count; i++)
            {
                // Determine the target for this element.  Cache the weak reference for the element on the target.
                var currentElementWeakRef = (WeakReference)elements[i];
                var currentElement = (IInputElement)currentElementWeakRef.Target;

                if (currentElement != null)
                {
                    AccessKeyPressedEventArgs accessKeyPressedEventArgs = new();
                    currentElement.RaiseEvent(accessKeyPressedEventArgs);

                    // If the target was non-null, cache the access key element on the target.
                    // if the target matches "d", return the current character.
                    if (accessKeyPressedEventArgs.Target != null)
                    {
                        accessKeyPressedEventArgs.Target.SetValue(AccessKeyElementProperty, currentElementWeakRef);

                        if (accessKeyPressedEventArgs.Target == d) return (string)entry.Key;
                    }
                }
            }
        }


        return string.Empty;
    }


    private enum ProcessKeyResult
    {
        NoMatch,
        MoreMatches,
        LastMatch
    }

    private struct AccessKeyInformation
    {
        public object Scope { get; set; }


        public UIElement target;

        public static AccessKeyInformation Empty { get; } = new();
    }
}

public delegate void AccessKeyPressedEventHandler(object sender, AccessKeyPressedEventArgs e);

public class AccessKeyPressedEventArgs : RoutedEventArgs
{
    public AccessKeyPressedEventArgs()
    {
        RoutedEvent = AccessKeyManager.AccessKeyPressedEvent;
        Key = null;
    }

    public AccessKeyPressedEventArgs(string key) : this()
    {
        Key = key;
    }


    public object Scope { get; set; }

    public UIElement Target { get; set; }

    public string Key { get; }


    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (AccessKeyPressedEventHandler)genericHandler;

        handler(genericTarget, this);
    }
}

public class AccessKeyEventArgs : EventArgs
{
    internal AccessKeyEventArgs(string key, bool isMultiple, bool userInitiated)
    {
        Key = key;
        IsMultiple = isMultiple;
        UserInitiated = userInitiated;
    }

    public string Key { get; }

    public bool IsMultiple { get; }

    internal bool UserInitiated { get; private set; }

    internal void ClearUserInitiated()
    {
        UserInitiated = false;
    }
}