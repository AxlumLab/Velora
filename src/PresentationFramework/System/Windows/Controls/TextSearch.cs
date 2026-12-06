// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Data;
using MS.Win32;
// for XmlLanguage

namespace System.Windows.Controls;

// NTUser allows multiple selection while SHIFT is down.  We should consider adopting this behavior (or similar).
//
// We have thoughts about how to give visual feedback about the text you are typing.  This requires locating
//       the actual text element within the object.  This is probably more work than we will be able to do in M8.
//       Need to discuss with MSX before committing to something here.
//
// Win32 listbox also seems to reset TypeSearch when selection changes or focus moves out.
//       This means we need to track SelectionChanged and IsKeyboardFocusWithinChanged (or equivalent).

public sealed class TextSearch : DependencyObject
{
    public static readonly DependencyProperty TextPathProperty
        = DependencyProperty.RegisterAttached("TextPath", typeof(string), typeof(TextSearch),
            new FrameworkPropertyMetadata(string.Empty /* default value */));

    public static readonly DependencyProperty TextProperty
        = DependencyProperty.RegisterAttached("Text", typeof(string), typeof(TextSearch),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));


    private static readonly DependencyProperty CurrentPrefixProperty =
        DependencyProperty.RegisterAttached("CurrentPrefix", typeof(string), typeof(TextSearch),
            new FrameworkPropertyMetadata((string)null));

    private static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.RegisterAttached("IsActive", typeof(bool), typeof(TextSearch),
            new FrameworkPropertyMetadata(false));


    private static readonly DependencyPropertyKey TextSearchInstancePropertyKey =
        DependencyProperty.RegisterAttachedReadOnly("TextSearchInstance", typeof(TextSearch), typeof(TextSearch),
            new FrameworkPropertyMetadata((object)null /* default value */));

    private static readonly DependencyProperty TextSearchInstanceProperty =
        TextSearchInstancePropertyKey.DependencyProperty;


    // used to retrieve the value of an item, according to the TextPath
    private static readonly BindingExpressionUncommonField TextValueBindingExpression = new();

    // Element to which this TextSearch instance is attached.
    private readonly ItemsControl _attachedTo;

    private List<string> _charsEntered;

    private bool _isActive;

    // String of characters matched so far.
    private string _prefix;

    private DispatcherTimer _timeoutTimer;

    private TextSearch(ItemsControl itemsControl)
    {
        ArgumentNullException.ThrowIfNull(itemsControl);

        _attachedTo = itemsControl;

        ResetState();
    }

    private TimeSpan TimeOut =>
        // NOTE: NtUser does the following (file: windows/ntuser/kernel/sysmet.c)
        //     gpsi->dtLBSearch = dtTime * 4;            // dtLBSearch   =  4  * gdtDblClk
        //     gpsi->dtScroll = gpsi->dtLBSearch / 5;  // dtScroll     = 4/5 * gdtDblClk
        //
        // 4 * DoubleClickSpeed seems too slow for the search
        // So for now we'll do 2 * DoubleClickSpeed
        TimeSpan.FromMilliseconds(SafeNativeMethods.GetDoubleClickTime() * 2);


    private string Prefix
    {
        get { return _prefix; }
        set
        {
            _prefix = value;

#if DEBUG
            // Also need to invalidate the property CurrentPrefixProperty on the instance to which we are attached.
            Debug.Assert(_attachedTo != null);

            _attachedTo.SetValue(CurrentPrefixProperty, _prefix);
#endif
        }
    }

    private bool IsActive
    {
        get { return _isActive; }
        set
        {
            _isActive = value;

#if DEBUG
            Debug.Assert(_attachedTo != null);

            _attachedTo.SetValue(IsActiveProperty, _isActive);
#endif
        }
    }

    private int MatchedItemIndex { get; set; }

    internal static TextSearch EnsureInstance(ItemsControl itemsControl)
    {
        var instance = (TextSearch)itemsControl.GetValue(TextSearchInstanceProperty);

        if (instance == null)
        {
            instance = new TextSearch(itemsControl);
            itemsControl.SetValue(TextSearchInstancePropertyKey, instance);
        }

        return instance;
    }

    public static void SetTextPath(DependencyObject element, string path)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(TextPathProperty, path);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static string GetTextPath(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (string)element.GetValue(TextPathProperty);
    }

    public static void SetText(DependencyObject element, string text)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.SetValue(TextProperty, text);
    }

    [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
    public static string GetText(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);

        return (string)element.GetValue(TextProperty);
    }


    internal bool DoSearch(string nextChar)
    {
        var repeatedChar = false;

        var startItemIndex = 0;

        var itemCollection = _attachedTo.Items;

        // If TextSearch is not active, then we should start
        // the search from the beginning.  If it is active, we should
        // start the search from the currently-matched item.
        if (IsActive)
            // ISSUE: This falls victim to duplicate elements being in the view.
            //        To mitigate this, we could remember ItemUI ourselves.
            startItemIndex = MatchedItemIndex;

        // If they pressed the same character as last time, we will do the fallback search.
        //     Fallback search is if they type "bob" and then press "b"
        //     we'll look for "bobb" and when we don't find it we should
        //     find the next item starting with "bob".
        if (_charsEntered.Count > 0 && string.Compare(_charsEntered[^1], nextChar, true, GetCulture(_attachedTo)) == 0)
            repeatedChar = true;

        // Get the primary TextPath from the ItemsControl to which we are attached.
        var primaryTextPath = GetPrimaryTextPath(_attachedTo);

        var wasNewCharUsed = false;

        var matchedItemIndex = FindMatchingPrefix(_attachedTo, primaryTextPath, Prefix,
            nextChar, startItemIndex, repeatedChar, ref wasNewCharUsed);

        // If there was an item that matched, move to that item in the collection
        if (matchedItemIndex != -1)
        {
            // Don't have to move currency if it didn't actually move.
            // startItemIndex is the index of the current item only if IsActive is true,
            // So, we have to move currency when IsActive is false.
            if (!IsActive || matchedItemIndex != startItemIndex)
            {
                var matchedItem = itemCollection[matchedItemIndex];
                // Let the control decide what to do with matched-item
                _attachedTo.NavigateToItem(matchedItem, matchedItemIndex,
                    new ItemsControl.ItemNavigateArgs(Keyboard.PrimaryDevice, ModifierKeys.None));
                // Store current match
                MatchedItemIndex = matchedItemIndex;
            }

            // Update the prefix if it changed
            if (wasNewCharUsed) AddCharToPrefix(nextChar);

            // User has started typing (successfully), so we're active now.
            if (!IsActive) IsActive = true;
        }

        // Reset the timeout and remember this character, but only if we're
        // active -- this is because if we got called but the match failed
        // we don't need to set up a timeout -- no state needs to be reset.
        if (IsActive) ResetTimeout();

        return matchedItemIndex != -1;
    }

    internal bool DeleteLastCharacter()
    {
        if (IsActive)
            // Remove the last character from the prefix string.
            // Get the last character entered and then remove a string of
            // that length off the prefix string.
            if (_charsEntered.Count > 0)
            {
                var lastChar = _charsEntered[^1];
                var prefix = Prefix;

                _charsEntered.RemoveAt(_charsEntered.Count - 1);
                Prefix = prefix[..^lastChar.Length];

                ResetTimeout();

                return true;
            }

        return false;
    }

    private static void GetMatchingPrefixAndRemainingTextLength(string matchedText, string newText,
        CultureInfo cultureInfo,
        bool ignoreCase, out int matchedPrefixLength, out int textExcludingPrefixLength)
    {
        Debug.Assert(!string.IsNullOrEmpty(matchedText), "matchedText cannot be null or empty");
        Debug.Assert(!string.IsNullOrEmpty(newText), "newText cannot be null or empty");
        Debug.Assert(matchedText.StartsWith(newText, ignoreCase, cultureInfo), "matchedText should start with newText");

        matchedPrefixLength = 0;
        textExcludingPrefixLength = 0;

        if (matchedText.Length < newText.Length)
        {
            matchedPrefixLength = matchedText.Length;
            textExcludingPrefixLength = 0;
        }
        else
        {
            // mostly compression or expansion is not involved. So start with length of newText
            var i = newText.Length;
            var j = i + 1;

            var compareInfo = (cultureInfo ?? CultureInfo.CurrentCulture).CompareInfo;
            var options = ignoreCase ? CompareOptions.IgnoreCase : CompareOptions.None;
            do
            {
                ReadOnlySpan<char> temp;

                if (i >= 1)
                {
                    temp = matchedText.AsSpan(0, i);
                    if (compareInfo.Compare(newText, temp, options) == 0)
                    {
                        matchedPrefixLength = i;
                        textExcludingPrefixLength = matchedText.Length - i;
                        break;
                    }
                }

                if (j <= matchedText.Length)
                {
                    temp = matchedText.AsSpan(0, j);
                    if (compareInfo.Compare(newText, temp, options) == 0)
                    {
                        matchedPrefixLength = j;
                        textExcludingPrefixLength = matchedText.Length - j;
                        break;
                    }
                }

                i--;
                j++;
            } while (i >= 1 || j <= matchedText.Length);
        }
    }

    private static int FindMatchingPrefix(ItemsControl itemsControl, string primaryTextPath, string prefix,
        string newChar, int startItemIndex, bool lookForFallbackMatchToo, ref bool wasNewCharUsed)
    {
        var itemCollection = itemsControl.Items;

        // Using indices b/c this is a better way to uniquely
        // identify an element in the collection.
        var matchedItemIndex = -1;
        var fallbackMatchIndex = -1;

        var count = itemCollection.Count;

        // Return immediately with no match if there were no items in the view.
        if (count == 0) return -1;

        var newPrefix = prefix + newChar;

        // With an empty prefix, we'd match anything
        if (string.IsNullOrEmpty(newPrefix)) return -1;

        // Hook up the binding we will apply to each object.  Get the
        // PrimaryTextPath off of the attached instance and then make
        // a binding with that path.

        BindingExpression primaryTextBinding = null;

        var item0 = itemsControl.Items[0];
        var useXml = SystemXmlHelper.IsXmlNode(item0);

        if (useXml || !string.IsNullOrEmpty(primaryTextPath))
        {
            primaryTextBinding = CreateBindingExpression(itemsControl, item0, primaryTextPath);
            TextValueBindingExpression.SetValue(itemsControl, primaryTextBinding);
        }

        var firstItem = true;

        wasNewCharUsed = false;

        var cultureInfo = GetCulture(itemsControl);

        // ISSUE: what about changing the collection while this is running?
        for (var currentIndex = startItemIndex; currentIndex < count;)
        {
            var item = itemCollection[currentIndex];

            if (item != null)
            {
                var itemString = GetPrimaryText(item, primaryTextBinding, itemsControl);
                var isTextSearchCaseSensitive = itemsControl.IsTextSearchCaseSensitive;

                // See if the current item matches the newPrefix, if so we can
                // stop searching and accept this item as the match.
                if (itemString != null && itemString.StartsWith(newPrefix, !isTextSearchCaseSensitive, cultureInfo))
                {
                    // Accept the new prefix as the current prefix.
                    wasNewCharUsed = true;
                    matchedItemIndex = currentIndex;
                    break;
                }

                // Find the next string that matches the last prefix.  This
                // string will be used in the case that the new prefix isn't
                // matched. This enables pressing the last character multiple
                // times and cylcing through the set of items that match that
                // prefix.
                //
                // Unlike the above search, this search must start *after*
                // the currently selected item.  This search also shouldn't
                // happen if there was no previous prefix to match against
                if (lookForFallbackMatchToo)
                {
                    if (!firstItem && prefix != string.Empty)
                    {
                        if (itemString != null)
                            if (fallbackMatchIndex == -1 &&
                                itemString.StartsWith(prefix, !isTextSearchCaseSensitive, cultureInfo))
                                fallbackMatchIndex = currentIndex;
                    }
                    else
                    {
                        firstItem = false;
                    }
                }
            }

            // Move next and wrap-around if we pass the end of the container.
            currentIndex++;
            if (currentIndex >= count) currentIndex = 0;

            // Stop where we started but only after the first pass
            // through the loop -- we should process the startItem.
            if (currentIndex == startItemIndex) break;
        }

        if (primaryTextBinding != null)
            // Clean up the binding for the primary text path.
            TextValueBindingExpression.ClearValue(itemsControl);

        // In the case that the new prefix didn't match anything and
        // there was a fallback match that matched the old prefix, move
        // to that one.
        if (matchedItemIndex == -1 && fallbackMatchIndex != -1) matchedItemIndex = fallbackMatchIndex;

        return matchedItemIndex;
    }

    internal static MatchedTextInfo FindMatchingPrefix(ItemsControl itemsControl, string prefix)
    {
        MatchedTextInfo matchedTextInfo;
        var wasNewCharUsed = false;

        var matchedItemIndex = FindMatchingPrefix(itemsControl, GetPrimaryTextPath(itemsControl), prefix, string.Empty,
            0, false, ref wasNewCharUsed);

        // There could be compressions or expansions in either matched text or inputted text which means
        // length of the prefix in the matched text and length of the inputted text could be different
        // for example: "Grosses" would match for the input text "Groß" where the prefix length in matched text is 5
        // whereas the length of the inputted text is 4. Same matching rule applies for the other way as well with
        // "Groß" in matched text for the inputted text "Gross"
        if (matchedItemIndex >= 0)
        {
            var cultureInfo = GetCulture(itemsControl);
            var ignoreCase = itemsControl.IsTextSearchCaseSensitive;
            var matchedText = GetPrimaryTextFromItem(itemsControl, itemsControl.Items[matchedItemIndex]);

            GetMatchingPrefixAndRemainingTextLength(matchedText, prefix, cultureInfo, !ignoreCase,
                out var matchedPrefixLength, out var textExcludingPrefixLength);
            matchedTextInfo = new MatchedTextInfo(matchedItemIndex, matchedText, matchedPrefixLength,
                textExcludingPrefixLength);
        }
        else
        {
            matchedTextInfo = MatchedTextInfo.NoMatch;
        }

        return matchedTextInfo;
    }

    private void ResetTimeout()
    {
        // Called when we get some input. Start or reset the timer.
        // Queue an inactive priority work item and set its deadline.
        if (_timeoutTimer == null)
        {
            _timeoutTimer = new DispatcherTimer(DispatcherPriority.Normal);
            _timeoutTimer.Tick += OnTimeout;
        }
        else
        {
            _timeoutTimer.Stop();
        }

        // Schedule this operation to happen a certain number of milliseconds from now.
        _timeoutTimer.Interval = TimeOut;
        _timeoutTimer.Start();
    }

    private void AddCharToPrefix(string newChar)
    {
        Prefix += newChar;
        _charsEntered.Add(newChar);
    }

    private static string GetPrimaryTextPath(ItemsControl itemsControl)
    {
        var primaryTextPath = (string)itemsControl.GetValue(TextPathProperty);

        if (string.IsNullOrEmpty(primaryTextPath)) primaryTextPath = itemsControl.DisplayMemberPath;
        return primaryTextPath;
    }

    private static string GetPrimaryText(object item, BindingExpression primaryTextBinding,
        DependencyObject primaryTextBindingHome)
    {
        // Order of precedence for getting Primary Text is as follows:
        //
        // 1) PrimaryText
        // 2) PrimaryTextPath (TextSearch.TextPath or ItemsControl.DisplayMemberPath)
        // 3) GetPlainText()
        // 4) ToString()


        if (item is DependencyObject itemDO)
        {
            var primaryText = (string)itemDO.GetValue(TextProperty);

            if (!string.IsNullOrEmpty(primaryText)) return primaryText;
        }

        // Here hopefully they've supplied a path into their object which we can use.
        if (primaryTextBinding != null && primaryTextBindingHome != null)
        {
            // Take the binding that we hooked up at the beginning of the search
            // and apply it to the current item.  Then, read the value of the
            // ItemPrimaryText property (where the binding actually lives).
            // Try to convert the resulting object to a string.
            primaryTextBinding.Activate(item);

            var primaryText = primaryTextBinding.Value;

            return ConvertToPlainText(primaryText);
        }

        return ConvertToPlainText(item);
    }

    private static string ConvertToPlainText(object o)
    {
        // Try to return FrameworkElement.GetPlainText()
        if (o is FrameworkElement fe)
        {
            var text = fe.GetPlainText();

            if (text != null) return text;
        }

        // Try to convert the item to a string
        return o != null ? o.ToString() : string.Empty;
    }

    internal static string GetPrimaryTextFromItem(ItemsControl itemsControl, object item)
    {
        if (item == null)
            return string.Empty;

        var primaryTextBinding = CreateBindingExpression(itemsControl, item, GetPrimaryTextPath(itemsControl));
        TextValueBindingExpression.SetValue(itemsControl, primaryTextBinding);

        var primaryText = GetPrimaryText(item, primaryTextBinding, itemsControl);

        TextValueBindingExpression.ClearValue(itemsControl);

        return primaryText;
    }

    private static BindingExpression CreateBindingExpression(ItemsControl itemsControl, object item,
        string primaryTextPath)
    {
        Binding binding = new();

        // Use xpath for xmlnodes (See Selector.PrepareItemValueBinding)
        if (SystemXmlHelper.IsXmlNode(item))
        {
            binding.XPath = primaryTextPath;
            binding.Path = new PropertyPath("/InnerText");
        }
        else
        {
            binding.Path = new PropertyPath(primaryTextPath);
        }

        binding.Mode = BindingMode.OneWay;
        binding.Source = null;
        return (BindingExpression)BindingExpression.CreateUntargetedBindingExpression(itemsControl, binding);
    }

    private void OnTimeout(object sender, EventArgs e)
    {
        ResetState();
    }

    private void ResetState()
    {
        // Reset the prefix string back to empty.
        IsActive = false;
        Prefix = string.Empty;
        MatchedItemIndex = -1;
        if (_charsEntered == null)
            _charsEntered = new List<string>(10);
        else
            _charsEntered.Clear();

        _timeoutTimer?.Stop();
        _timeoutTimer = null;
    }


    // Being that this is a time-sensitive operation, it's difficult
    // to get the timing right in a DRT.  I'll leave input testing up to BVTs here
    // but this internal API is for the DRT to do basic coverage.
    private static TextSearch GetInstance(DependencyObject d)
    {
        return EnsureInstance(d as ItemsControl);
    }

    private void TypeAKey(string c)
    {
        DoSearch(c);
    }

    private void CauseTimeOut()
    {
        if (_timeoutTimer != null)
        {
            _timeoutTimer.Stop();
            OnTimeout(_timeoutTimer, EventArgs.Empty);
        }
    }

    internal string GetCurrentPrefix()
    {
        return Prefix;
    }


    internal static string GetPrimaryText(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        var text = (string)element.GetValue(TextProperty);

        if (text != null && text != string.Empty) return text;

        return element.GetPlainText();
    }

    private static CultureInfo GetCulture(DependencyObject element)
    {
        var o = element.GetValue(FrameworkElement.LanguageProperty);
        CultureInfo culture = null;

        if (o != null)
        {
            var language = (XmlLanguage)o;
            try
            {
                culture = language.GetSpecificCulture();
            }
            catch (InvalidOperationException)
            {
            }
        }

        return culture;
    }
}