// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Globalization;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using MS.Internal;
using MS.Internal.Commands;
using MS.Internal.Documents;
using MS.Win32;
// ArrayList
// ScrollChangedEventArgs
// CharacterCasing, TextBoxBase

// CommandHelpers

namespace System.Windows.Documents;

internal class TextEditor
{
    private const string KeyAltUndo = "Alt+Backspace";
    private const string KeyRedo = "Ctrl+Y";
    private const string KeyUndo = "Ctrl+Z";


    //......................................................
    //
    //  Dependency Properties
    //
    //......................................................


    internal static readonly DependencyProperty IsReadOnlyProperty =
        DependencyProperty.RegisterAttached(
            "IsReadOnly",
            typeof(bool),
            typeof(TextEditor),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.Inherits,
                OnIsReadOnlyChanged));

    internal static readonly DependencyProperty AllowOvertypeProperty =
        DependencyProperty.RegisterAttached(
            "AllowOvertype",
            typeof(bool),
            typeof(TextEditor),
            new FrameworkPropertyMetadata(true));

    internal static readonly DependencyProperty PageHeightProperty =
        DependencyProperty.RegisterAttached(
            "PageHeight",
            typeof(double),
            typeof(TextEditor),
            new FrameworkPropertyMetadata(0d));


    // Attached property used to map FrameworkElement arguments
    // to command handlers back to TextEditor instances.
    private static readonly DependencyProperty InstanceProperty = DependencyProperty.RegisterAttached( //
        "Instance", typeof(TextEditor), typeof(TextEditor), //
        new FrameworkPropertyMetadata((object)null));

    // Register for classes to which we already added static command handlers
    private static readonly ArrayList _registeredEditingTypes = new(4);

#if WPF_XPLAT
    private static readonly bool _immEnabled = false;
#else
    private static readonly bool _immEnabled = SafeSystemMetrics.IsImmEnabled;
#endif

    // Thread local storage for TextEditor and dependent classes.
    private static readonly LocalDataStoreSlot _threadLocalStoreSlot = Thread.AllocateDataSlot();

    // Enables or disables table editing commands.
    // False by default, only enabled via reflection for lexicon.exe in V1.

    // If true, the TextEditor will accept xml markup for paragraphs and inline formatting.
    // Default is true.

    // Content change counter is supposed to be used in various
    // dirty-condition detection scenarios.
    // In particular, it is used in TextEditorMouse.MoveFocusToUiScope to check
    // that there is no side effects happened in content during focus movement

    // Mouse cursor defined in MouseMove handler to be used in OnQueryCursor method
    internal Cursor _cursor;

    //  Remove this member
    internal Dispatcher _dispatcher;

    // An object for storing dragdrop state during dragging
    internal TextEditorDragDrop._DragDropProcess _dragDropProcess;
    internal bool _forceParagraphSelection;

    internal bool _forceWordSelection;

    // ImmComposition implementation, used when _immEnabled.
    private ImmComposition _immComposition;

    // Weak-ref to the most recent ImmComposition - used when detaching
    private WeakReference<ImmComposition> _immCompositionForDetach;

    // Flag that indicates whether the UiScope has a context menu open.
    // This flag is set/reset in ContextMenuOpening/ContextMenuClosing event handlers
    // respectively in TextEditorContextMenu.cs.
    // TextSelection.UpdateCaretAndHighlight() uses this flag to detect the case
    // when the UiScope has a context menu open.

    // If true _nextLineAdvanceMovingPosition represents a position at the head
    // of the document (stored in response to a OnSelectUpByLineCommand).  Otherwise,
    // _nextLineAdvanceMovingPosition represents a position at the tail
    // of the document (stored in response to a OnSelectDownByLineCommand).
    internal bool _isNextLineAdvanceMovingPositionAtDocumentHead;

    // Read-only setting for this level of an editor.
    // This flag is supposed to mask inheritable IsReadOnly property when set to true.
    // When the flag is false we are supposed to get IsReadOnly from UIScope
    private bool _isReadOnly;

    // Flag indicating that MouseDown handler is in progress,
    // to ignore all MouseMoves caused by CaptureMouse call.
    internal bool _mouseCapturingInProgress;

    // Mouse selection support.
    private MouseSelectionState _mouseSelectionState;

    // Cached position used to restore selection moving position
    // after colliding with document start or end handling
    // SelectUp/DownByLine commands.

    // Flag turned true to indicate overtype mode

    // If true, we're waiting for the Dispatcher to dispatch a callback
    // to InitTextStore.
    private bool _pendingTextStoreInit;

    // TextSelection maintained within this _uiScope

    // The speller.  If null, spell check is not enabled.

    // Preserved horizontal position for verical caret movement
    internal double _suggestedX;

    // Resizing operation information for table column
    internal TextRangeEditTables.TableColumnResizeInfo _tableColResizeInfo;

    // TextConatiner representing a text subject to editing

#if !WPF_XPLAT
    // Flag set true after scheduling a callback to InitTextStore.
    private bool _textStoreInitStarted;
#endif
    private ITextView _textView;

    // ITextStoreACP implementation, used when text services (IMEs, etc.)
    // are available.

    // Merged typing undo unit.
    // Undo unit creation is nontrivial here:
    // It requires a logic for merging consequtive typing.
    // For that purpose we store a unit created by typing and reopen it
    // when next typing occurs.
    // We should however discard this unit each time when selection
    // moves to another position.
    //  could we just check the top of the undo stack
    // for an unlocked TextParentUndoUnit instead of caching here?
    internal IParentUndoUnit _typingUndoUnit;

    // Control to which this editor is attached

    // Tracking whether or not a given change is part of an undo or redo

    // We need to an event handler for Dispatcher's Dispose but we don't want to have
    // a strong referrence fromDispatcher. So TextEditorShutDownListener wraps this.
    private TextEditorShutDownListener _weakThis;


    internal TextEditor(ITextContainer textContainer, FrameworkElement uiScope, bool isUndoEnabled)
    {
        // Validate parameters
        Invariant.Assert(uiScope != null);

        // Set non-zero property defaults.
        AcceptsRichContent = true;

        // Attach the editor  instance to the scope
        TextContainer = textContainer;
        UiScope = uiScope;

        // Enable undo manager for this uiScope
        if (isUndoEnabled && TextContainer is TextContainer) ((TextContainer)TextContainer).EnableUndo(UiScope);

        // Create TextSelection and link it to text container
        Selection = new TextSelection(this);
        textContainer.TextSelection = Selection;

        // Create DragDropProcess
        //  Consider creating this object by demand. Avoid allocating this memory per each textbox
        // or at least make it global, because anyway, dragdrop process is only one in the system.
        _dragDropProcess = new TextEditorDragDrop._DragDropProcess(this);

        // By default we use IBeam cursor
        _cursor = Cursors.IBeam;

        // Add InputLanguageChanged event handler
        TextEditorTyping._AddInputLanguageChangedEventHandler(this);

        // Listen to both TextContainer.EndChanging and TextContainer.Changed events
        TextContainer.Changed += OnTextContainerChanged;

        // Add IsEnabled event handler for cleaning the caret element when uiScope is disabled
        UiScope.IsEnabledChanged += OnIsEnabledChanged;

        // Attach this instance of text editor to its uiScope
        UiScope.SetValue(InstanceProperty, this);

        // The IsSpellerEnabled property might have been set before this
        // TextEditor was instantiated -- check if we need to rev
        // up speller support.
        if ((bool)UiScope.GetValue(SpellCheck.IsEnabledProperty))
        {
            SetSpellCheckEnabled(true);
            SetCustomDictionaries(true);
        }

        // If no IME/TextServices are installed, we have no native reasources
        // to clean up at Finalizer.
#if WPF_XPLAT
        GC.SuppressFinalize(this);
#else
        if (!TextServicesLoader.ServicesInstalled) GC.SuppressFinalize(this);
#endif
    }


    //......................................................
    //
    //  Properties - Relations With Other Components
    //
    //......................................................


    // The content TextContainer.
    internal ITextContainer TextContainer { get; private set; }

    internal FrameworkElement UiScope { get; private set; }

    internal ITextView TextView
    {
        get => _textView;
        set
        {
            if (value != _textView)
            {
                if (_textView != null)
                {
                    // Remove layout updated handler.
                    _textView.Updated -= OnTextViewUpdated;

                    _textView = null;

                    // Make sure that caret is destroyed for this text view (if any)
                    // This must be called after clearing _textView
                    Selection.UpdateCaretAndHighlight();
                }

                if (value != null)
                {
                    _textView = value;

                    // Init a layout invalidation listener.
                    _textView.Updated += OnTextViewUpdated;

                    // Make sure that caret is present for this text view
                    Selection.UpdateCaretAndHighlight();
                }
            }
        }
    }

    internal ITextSelection Selection { get; private set; }

    // TextStore - needed in TextSelection to notify it about movements
    //  Instead TextStore should subscribe for TextSelection Moved event
    internal TextStore TextStore { get; private set; }

    internal ImmComposition ImmComposition => _immEnabled ? _immComposition : null;


    //......................................................
    //
    //  Properties - Text Editor Behavior Parameterization
    //
    //......................................................


    internal bool AcceptsReturn =>
        UiScope == null ? true : (bool)UiScope.GetValue(KeyboardNavigation.AcceptsReturnProperty);

    internal bool AcceptsTab
    {
        get => UiScope == null ? true : (bool)UiScope.GetValue(TextBoxBase.AcceptsTabProperty);
        set
        {
            Invariant.Assert(UiScope != null);
            if (AcceptsTab != value) UiScope.SetValue(TextBoxBase.AcceptsTabProperty, value);
        }
    }

    internal bool IsReadOnly
    {
        get
        {
            // We use local flag _isReadOnly for masking inheritable setting of IsReadOnly
            if (_isReadOnly) return true;

            return UiScope == null ? false : (bool)UiScope.GetValue(IsReadOnlyProperty);
        }
        set =>
            // This setting does not affect logical tree setting;
            // it only applies to this particular editor.
            // Nested editors be in editable or non-editable state
            // independently on this flag.
            _isReadOnly = value;
    }

    internal bool IsSpellCheckEnabled
    {
        get => UiScope == null ? false : (bool)UiScope.GetValue(SpellCheck.IsEnabledProperty);
        set
        {
            Invariant.Assert(UiScope != null);
            UiScope.SetValue(SpellCheck.IsEnabledProperty, value);
        }
    }

    internal bool AcceptsRichContent { get; set; }

    internal bool AllowOvertype => UiScope == null ? true : (bool)UiScope.GetValue(AllowOvertypeProperty);

    internal int MaxLength => UiScope == null ? 0 : (int)UiScope.GetValue(TextBox.MaxLengthProperty);

    internal CharacterCasing CharacterCasing => UiScope == null
        ? CharacterCasing.Normal
        : (CharacterCasing)UiScope.GetValue(TextBox.CharacterCasingProperty);

    internal bool AutoWordSelection =>
        UiScope == null ? false : (bool)UiScope.GetValue(RichTextBox.AutoWordSelectionProperty);

    internal bool IsReadOnlyCaretVisible =>
        UiScope == null ? false : (bool)UiScope.GetValue(TextBoxBase.IsReadOnlyCaretVisibleProperty);


    // A property exposing our current undo context.
    //
    // UndoState.Undo while inside OnUndo or
    // UndoState.Redo while inside OnRedo or
    // UndoState.Normal otherwise.
    internal UndoState UndoState { get; private set; } = UndoState.Normal;

    // Flag that indicates whether the UiScope has a context menu open.
    internal bool IsContextMenuOpen { get; set; }

    // Speller instance for TextEditorSpelling.
    internal Speller Speller { get; private set; }


    internal bool _IsEnabled => UiScope == null ? false : UiScope.IsEnabled;

    internal bool _OvertypeMode { get; set; }

    // Find the scroller from the render scope of TextEdior
    internal FrameworkElement _Scroller
    {
        get
        {
            var scroller = TextView == null ? null : TextView.RenderScope as FrameworkElement;

            while (scroller != null && scroller != UiScope)
            {
                scroller = FrameworkElement.GetFrameworkParent(scroller) as FrameworkElement;

                if (scroller is ScrollViewer or ScrollContentPresenter) return scroller;
            }

            return null;
        }
    }

    // TLS for TextEditor and dependent classes.
    //
    // Note we demand allocate, but then never clear the TLS slot.
    // This means we will leak one TextEditorThreadLocalStore per
    // thread if TextEditors are allocated then freed on the thread.
    // The alternative, ref counting the TLS, would require a finalizer
    // which is at least as expensive as one object per thread, and
    // much more complicated.
    internal static TextEditorThreadLocalStore _ThreadLocalStore
    {
        get
        {
            TextEditorThreadLocalStore store;

            store = (TextEditorThreadLocalStore)Thread.GetData(_threadLocalStoreSlot);

            if (store == null)
            {
                store = new TextEditorThreadLocalStore();
                Thread.SetData(_threadLocalStoreSlot, store);
            }

            return store;
        }
    }

    // Content change counter
    internal long _ContentChangeCounter { get; private set; }

    // Enables or disables table editing commands.
    // False by default, only enabled via reflection for lexicon.exe in V1.
    internal static bool IsTableEditingEnabled { get; set; }

    // Cached position used to restore selection moving position
    // after colliding with document start or end handling
    // SelectUp/DownByLine commands.
    internal ITextPointer _NextLineAdvanceMovingPosition { get; set; }

    // If true _nextLineAdvanceMovingPosition represents a position at the head
    // of the document (stored in response to a OnSelectUpByLineCommand).  Otherwise,
    // _nextLineAdvanceMovingPosition represents a position at the tail
    // of the document (stored in response to a OnSelectDownByLineCommand).
    internal bool _IsNextLineAdvanceMovingPositionAtDocumentHead
    {
        get => _isNextLineAdvanceMovingPositionAtDocumentHead;

        set => _isNextLineAdvanceMovingPositionAtDocumentHead = value;
    }


    ~TextEditor()
    {
        // Detach TextStore that TextStore will be unregisted from Cicero.
        // And clean all reference of the native resources.
        DetachTextStore(true /* finalizer */);
    }


    internal void OnDetach()
    {
        Invariant.Assert(TextContainer != null);

        // Make sure the speller is shut down.
        SetSpellCheckEnabled(false);

        // Delete UndoManager
        var undoManager = UndoManager.GetUndoManager(UiScope);
        if (undoManager != null)
        {
            if (TextContainer is TextContainer)
                ((TextContainer)TextContainer).DisableUndo(UiScope);
            else
                UndoManager.DetachUndoManager(UiScope);
        }

        // Release TextContainer
        TextContainer.TextSelection = null;

        // Remove InputLanguageChanged event handler
        TextEditorTyping._RemoveInputLanguageChangedEventHandler(this);

        // Remove both TextContainer.Changed event handlers
        TextContainer.Changed -= OnTextContainerChanged;

        // Remove IsEnabled event handler that use for cleaning the caret element when uiScope is disabled
        UiScope.IsEnabledChanged -= OnIsEnabledChanged;

        // Cancel any pending InitTextStore callback that might still
        // be in the queue.
        _pendingTextStoreInit = false;

        // Shut down the Cicero.
        DetachTextStore(false /* finalizer */);

        // Shut down IMM32.
        if (_immCompositionForDetach != null)
        {
            if (_immCompositionForDetach.TryGetTarget(out var immComposition))
                // _immComposition comes from getting of the focus on the editor with the enabled IMM.
                // _immComposition.OnDetach will remove the events handler and then detach editor.
                immComposition.OnDetach(this);
            _immComposition = null;
            _immCompositionForDetach = null;
        }

        // detach fromm textview
        TextView = null;

        // Delete selection object, caret and highlight
        Selection.OnDetach();
        Selection = null;

        UiScope.ClearValue(InstanceProperty);
        UiScope = null;

        TextContainer = null;
    }

    private void DetachTextStore(bool finalizer)
    {
        // We don't need this TextStore any more.
        // TextStore needs to be unregisted from Cicero so clean all reference
        // of the native resources.
        TextStore?.OnDetach(finalizer);
        TextStore = null;

        _weakThis?.StopListening();
        _weakThis = null;

        if (!finalizer)
            // Cicero's resources have been released.
            // We don't have to get Finalizer called now.
            GC.SuppressFinalize(this);
    }

    // Worker method for set_IsSpellCheckEnabled.
    // Note that enabling the spell checker is also gated on the IsReadOnly
    // and IsEnabled properties of the current UiScope.
    internal void SetSpellCheckEnabled(bool value)
    {
        value = value && !IsReadOnly && _IsEnabled;

        if (value && Speller == null)
        {
            // Start up the speller.
            Speller = new Speller(this);
        }
        else if (!value && Speller != null)
        {
            // Shut down the speller.
            Speller.Detach();
            Speller = null;
        }
    }


    internal void SetCustomDictionaries(bool add)
    {
        // We want CustomDictionaries to take effect only on TextBoxBase derived classes.
        if (UiScope is not TextBoxBase textBoxBase) return;

        if (Speller != null)
        {
            var dictionarySources = (CustomDictionarySources)SpellCheck.GetCustomDictionaries(textBoxBase);
            Speller.SetCustomDictionaries(dictionarySources, add);
        }
    }

    // Forwards a spelling reform property change off to the speller.
    internal void SetSpellingReform(SpellingReform spellingReform)
    {
        Speller?.SetSpellingReform(spellingReform);
    }

    // Queries a FrameworkElement for its TextView
    internal static ITextView GetTextView(UIElement scope)
    {
        return scope is IServiceProvider serviceProvider
            ? serviceProvider.GetService(typeof(ITextView)) as ITextView
            : null;
    }

    // Maps a FrameworkElement to its TextSelection, if any.
    internal static ITextSelection GetTextSelection(FrameworkElement frameworkElement)
    {
        var textEditor = _GetTextEditor(frameworkElement);

        return textEditor?.Selection;
    }

    // Registers all text editing command handlers for a given control type
    //
    // If registerEventListeners is false, caller is responsible for calling OnXXXEvent methods on TextEditor from
    // UIElement and FrameworkElement virtual overrides (piggy backing on the
    // UIElement/FrameworkElement class listeners).  If true, TextEditor will register
    // its own class listener for events it needs.
    //
    // This method will always register private command listeners.
    internal static void RegisterCommandHandlers(Type controlType, bool acceptsRichContent, bool readOnly,
        bool registerEventListeners)
    {
        // Check if we already registered handlers for this type
        Invariant.Assert(_registeredEditingTypes != null);
        lock (_registeredEditingTypes)
        {
            for (var i = 0; i < _registeredEditingTypes.Count; i++)
            {
                // If controlType is or derives from some already registered class - we are done
                if (((Type)_registeredEditingTypes[i]).IsAssignableFrom(controlType)) return;

                // Check if controlType is not a superclass of some registered class.
                // This is erroneus condition, which must be avoided.
                // Otherwise the same handlers will be attached to some class twice.
                if (controlType.IsAssignableFrom((Type)_registeredEditingTypes[i]))
                    throw new InvalidOperationException(
                        SR.Format(SR.TextEditorCanNotRegisterCommandHandler, ((Type)_registeredEditingTypes[i]).Name,
                            controlType.Name));
            }

            // The class was not yet registered. Add it to the list before starting registering handlers.
            _registeredEditingTypes.Add(controlType);
        }

        // Mouse
        TextEditorMouse._RegisterClassHandlers(controlType, registerEventListeners);
        if (!readOnly)
            // Typing
            TextEditorTyping._RegisterClassHandlers(controlType, registerEventListeners);
        // Drag-and-drop
        TextEditorDragDrop._RegisterClassHandlers(controlType, readOnly, registerEventListeners);
        // Cut-Copy-Paste
        TextEditorCopyPaste._RegisterClassHandlers(controlType, acceptsRichContent, readOnly, registerEventListeners);
        // Selection Commands
        TextEditorSelection._RegisterClassHandlers(controlType, registerEventListeners);
        if (!readOnly)
            // Paragraph Formatting
            TextEditorParagraphs._RegisterClassHandlers(controlType, acceptsRichContent, registerEventListeners);
        // ContextMenu
        TextEditorContextMenu._RegisterClassHandlers(controlType, registerEventListeners);
        if (!readOnly)
            // Spelling
            TextEditorSpelling._RegisterClassHandlers(controlType, registerEventListeners);

        if (acceptsRichContent && !readOnly)
        {
            // Character Formatting
            TextEditorCharacters._RegisterClassHandlers(controlType, registerEventListeners);
            // Editing Commands: List Editing
            TextEditorLists._RegisterClassHandlers(controlType, registerEventListeners);
            // Editing Commands: Table Editing
            if (IsTableEditingEnabled) TextEditorTables._RegisterClassHandlers(controlType, registerEventListeners);
        }

        // Focus
        // -----
        if (registerEventListeners)
        {
            EventManager.RegisterClassHandler(controlType, Keyboard.GotKeyboardFocusEvent,
                new KeyboardFocusChangedEventHandler(OnGotKeyboardFocus));
            EventManager.RegisterClassHandler(controlType, Keyboard.LostKeyboardFocusEvent,
                new KeyboardFocusChangedEventHandler(OnLostKeyboardFocus));
            EventManager.RegisterClassHandler(controlType, UIElement.LostFocusEvent,
                new RoutedEventHandler(OnLostFocus));
        }

        // Undo-Redo
        // ---------
        if (!readOnly)
        {
            CommandHelpers.RegisterCommandHandler(controlType, ApplicationCommands.Undo, OnUndo, OnQueryStatusUndo,
                KeyGesture.CreateFromResourceStrings(KeyUndo, SR.KeyUndoDisplayString),
                KeyGesture.CreateFromResourceStrings(KeyAltUndo, SR.KeyAltUndoDisplayString));
            CommandHelpers.RegisterCommandHandler(controlType, ApplicationCommands.Redo, OnRedo, OnQueryStatusRedo,
                KeyGesture.CreateFromResourceStrings(KeyRedo, nameof(SR.KeyRedoDisplayString)));
        }
    }

    // Worker for TextBox/RichTextBox.GetSpellingErrorAtPosition.
    internal SpellingError GetSpellingErrorAtPosition(ITextPointer position, LogicalDirection direction)
    {
        return TextEditorSpelling.GetSpellingErrorAtPosition(this, position, direction);
    }

    // Returns the error (if any) at the current selection.
    internal SpellingError GetSpellingErrorAtSelection()
    {
        return TextEditorSpelling.GetSpellingErrorAtSelection(this);
    }

    // Worker for TextBox/RichTextBox.GetNextSpellingErrorPosition.
    internal ITextPointer GetNextSpellingErrorPosition(ITextPointer position, LogicalDirection direction)
    {
        return TextEditorSpelling.GetNextSpellingErrorPosition(this, position, direction);
    }

    // Replaces a TextRange's content with a string.
    // Applies LanguageProperty based on current input language.
    // consider renaming this SetCulturedText(CultureInfo, string)
    // and moving it to TextRange.
    internal void SetText(ITextRange range, string text, CultureInfo cultureInfo)
    {
        // Input text
        range.Text = text;

        // mark the range with the current input language on the start position.
        if (range is TextRange) MarkCultureProperty((TextRange)range, cultureInfo);
    }

    // Replaces the current selection with a string.
    // Applies any springloaded properties to the text.
    // Applies LanguageProperty based on current input language.
    // Clears the cached caret X offset.
    // consider renaming this SetCulturedText(CultureInfo, string)
    // and moving it to TextSelection.
    internal void SetSelectedText(string text, CultureInfo cultureInfo)
    {
        // Insert the text and tag it with culture property.
        SetText(Selection, text, cultureInfo);

        // Apply springload formatting
        ((TextSelection)Selection).ApplySpringloadFormatting();

        // Forget previously suggested caret horizontal position.
        TextEditorSelection._ClearSuggestedX(this);
    }

    internal void MarkCultureProperty(TextRange range, CultureInfo inputCultureInfo)
    {
        //  This method needs some clean-up. It may be perf problem because of repeated element applying - markup fragmentation etc.
        Invariant.Assert(UiScope != null);

        if (!AcceptsRichContent) return;

        // Get the current culture infomation to mark the input culture information
        var language = (XmlLanguage)((ITextPointer)range.Start).GetValue(FrameworkElement.LanguageProperty);

        Invariant.Assert(language != null);

        // Compare the culture info between the current position and the input culture.
        // Set the input culture info if the current has the different culture info with input.
        if (!string.Equals(inputCultureInfo.IetfLanguageTag, language.IetfLanguageTag,
                StringComparison.OrdinalIgnoreCase))
            range.ApplyPropertyValue(FrameworkElement.LanguageProperty,
                XmlLanguage.GetLanguage(inputCultureInfo.IetfLanguageTag));

        // Get the input language's flow direction
        FlowDirection inputFlowDirection;
        if (inputCultureInfo.TextInfo.IsRightToLeft)
            inputFlowDirection = FlowDirection.RightToLeft;
        else
            inputFlowDirection = FlowDirection.LeftToRight;

        // Get the current flow direction
        var currentFlowDirection =
            (FlowDirection)((ITextPointer)range.Start).GetValue(FrameworkElement.FlowDirectionProperty);

        // Set the FlowDirection property properly if the input language's flow direction
        // doesn't match with the current flow direction.
        if (currentFlowDirection != inputFlowDirection)
            range.ApplyPropertyValue(FrameworkElement.FlowDirectionProperty, inputFlowDirection);
    }

    internal void RequestExtendSelection(Point point)
    {
        if (_mouseSelectionState == null)
        {
            _mouseSelectionState = new MouseSelectionState
            {
                Timer = new DispatcherTimer(DispatcherPriority.Normal)
            };
            _mouseSelectionState.Timer.Tick += HandleMouseSelectionTick;
            // 400ms is the default value for MenuShowDelay. Creating timer with smaller value may
            // cause Dispatcher queue starvation.
            _mouseSelectionState.Timer.Interval =
                TimeSpan.FromMilliseconds(Math.Max(SystemParameters.MenuShowDelay, 200));
            _mouseSelectionState.Timer.Start();
            _mouseSelectionState.Point = point;
            // Simulate the first Tick
            HandleMouseSelectionTick(_mouseSelectionState.Timer, EventArgs.Empty);
        }
        else
        {
            _mouseSelectionState.Point = point;
        }
    }

    internal void CancelExtendSelection()
    {
        if (_mouseSelectionState != null)
        {
            _mouseSelectionState.Timer.Stop();
            _mouseSelectionState.Timer.Tick -= HandleMouseSelectionTick;
            _mouseSelectionState = null;
        }
    }

    internal void CloseToolTip()
    {
        PopupControlService.Current.DismissToolTipsForOwner(UiScope);
    }

    internal void Undo()
    {
        TextEditorTyping._FlushPendingInputItems(this);

        // Complete the composition string before undo
        CompleteComposition();

        UndoState = UndoState.Undo;

        var forceLayoutUpdate = Selection.CoversEntireContent;

        try
        {
            // REVIEW:benwest: Ideally all the code below should shrink down
            // to:
            //
            // undoManager.Undo(1);
            //
            // The BeginChangeNoUndo, ClearSuggestedX, etc.
            // all belong inside in UndoManager.Undo.

            Selection.BeginChangeNoUndo();
            try
            {
                var undoManager = _GetUndoManager();
                if (undoManager != null && undoManager.UndoCount > undoManager.MinUndoStackCount) undoManager.Undo(1);

                // Forget previously suggested horizontal position
                // _suggestedX should be part of undo record
                TextEditorSelection._ClearSuggestedX(this);

                // Break typing merge for undo
                TextEditorTyping._BreakTypingSequence(this);

                // Clear springload formatting
                if (Selection is TextSelection) ((TextSelection)Selection).ClearSpringloadFormatting();
            }
            finally
            {
                Selection.EndChange();
            }
        }
        finally
        {
            UndoState = UndoState.Normal;
        }

        // If we replaced the entire document content, background layout will
        // kick in.  Force it to complete now.
        if (forceLayoutUpdate) Selection.ValidateLayout();
    }

    internal void Redo()
    {
        TextEditorTyping._FlushPendingInputItems(this);

        UndoState = UndoState.Redo;

        var forceLayoutUpdate = Selection.CoversEntireContent;

        try
        {
            Selection.BeginChangeNoUndo();
            try
            {
                var undoManager = _GetUndoManager();
                if (undoManager != null && undoManager.RedoCount > 0) undoManager.Redo(1);

                // Forget previously suggested horizontal position
                // _suggestedX should be part of undo record
                TextEditorSelection._ClearSuggestedX(this);

                // Break typing merge for undo
                TextEditorTyping._BreakTypingSequence(this);

                // Clear springload formatting
                if (Selection is TextSelection) ((TextSelection)Selection).ClearSpringloadFormatting();
            }
            finally
            {
                Selection.EndChange();
            }
        }
        finally
        {
            UndoState = UndoState.Normal;
        }

        // If we replaced the entire document content, background layout will
        // kick in.  Force it to complete now.
        if (forceLayoutUpdate) Selection.ValidateLayout();
    }

    internal void OnPreviewKeyDown(KeyEventArgs e)
    {
        TextEditorTyping.OnPreviewKeyDown(UiScope, e);
    }

    internal void OnKeyDown(KeyEventArgs e)
    {
        TextEditorTyping.OnKeyDown(UiScope, e);
    }

    internal void OnKeyUp(KeyEventArgs e)
    {
        TextEditorTyping.OnKeyUp(UiScope, e);
    }

    internal void OnTextInput(TextCompositionEventArgs e)
    {
        TextEditorTyping.OnTextInput(UiScope, e);
    }

    internal void OnMouseDown(MouseButtonEventArgs e)
    {
        TextEditorMouse.OnMouseDown(UiScope, e);
    }

    internal void OnMouseMove(MouseEventArgs e)
    {
        TextEditorMouse.OnMouseMove(UiScope, e);
    }

    internal void OnMouseUp(MouseButtonEventArgs e)
    {
        TextEditorMouse.OnMouseUp(UiScope, e);
    }

    internal void OnQueryCursor(QueryCursorEventArgs e)
    {
        TextEditorMouse.OnQueryCursor(UiScope, e);
    }

    internal void OnQueryContinueDrag(QueryContinueDragEventArgs e)
    {
        TextEditorDragDrop.OnQueryContinueDrag(UiScope, e);
    }

    internal void OnGiveFeedback(GiveFeedbackEventArgs e)
    {
        TextEditorDragDrop.OnGiveFeedback(UiScope, e);
    }

    internal void OnDragEnter(DragEventArgs e)
    {
        TextEditorDragDrop.OnDragEnter(UiScope, e);
    }

    internal void OnDragOver(DragEventArgs e)
    {
        TextEditorDragDrop.OnDragOver(UiScope, e);
    }

    internal void OnDragLeave(DragEventArgs e)
    {
        TextEditorDragDrop.OnDragLeave(UiScope, e);
    }

    internal void OnDrop(DragEventArgs e)
    {
        TextEditorDragDrop.OnDrop(UiScope, e);
    }

    internal void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        TextEditorContextMenu.OnContextMenuOpening(UiScope, e);
    }

    internal void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        OnGotKeyboardFocus(UiScope, e);
    }

    internal void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        OnLostKeyboardFocus(UiScope, e);
    }

    internal void OnLostFocus(RoutedEventArgs e)
    {
        OnLostFocus(UiScope, e);
    }


    // Maps a FrameworkElement to its TextEditor, if any.
    internal static TextEditor _GetTextEditor(object element)
    {
        return element is DependencyObject
            ? ((DependencyObject)element).ReadLocalValue(InstanceProperty) as TextEditor
            : null;
    }

    internal UndoManager _GetUndoManager()
    {
        UndoManager undoManager = null;

        if (TextContainer is TextContainer) undoManager = ((TextContainer)TextContainer).UndoManager;

        return undoManager;
    }

    internal string _FilterText(string textData, ITextRange range)
    {
        return _FilterText(textData, range.Start.GetOffsetToPosition(range.End));
    }

    internal string _FilterText(string textData, int charsToReplaceCount)
    {
        return _FilterText(textData, charsToReplaceCount, true);
    }

    internal string _FilterText(string textData, ITextRange range, bool filterMaxLength)
    {
        return _FilterText(textData, range.Start.GetOffsetToPosition(range.End), filterMaxLength);
    }

    internal string _FilterText(string textData, int charsToReplaceCount, bool filterMaxLength)
    {
        // We only filter text for plain text content
        if (!AcceptsRichContent)
        {
            if (filterMaxLength && MaxLength > 0)
            {
                var textContainer = TextContainer;
                var currentLength = textContainer.SymbolCount - charsToReplaceCount;

                var extraCharsAllowed = Math.Max(0, MaxLength - currentLength);

                // Is there room to insert text?
                if (extraCharsAllowed == 0) return string.Empty;

                // Does textData length exceed allowed char length?
                if (textData.Length > extraCharsAllowed)
                {
                    var splitPosition = extraCharsAllowed;
                    if (IsBadSplitPosition(textData, splitPosition)) splitPosition--;
                    textData = textData[..splitPosition];
                }

                // Is there room for low surrogate?
                if (textData.Length == extraCharsAllowed && char.IsHighSurrogate(textData, extraCharsAllowed - 1))
                    textData = textData[..(extraCharsAllowed - 1)];
                // Does the starting low surrogate have a matching high surrogate in the previously inserted content?
                if (!string.IsNullOrEmpty(textData) && char.IsLowSurrogate(textData, 0))
                {
                    var textAdjacent =
                        textContainer.TextSelection.AnchorPosition.GetTextInRun(LogicalDirection.Backward);
                    if (string.IsNullOrEmpty(textAdjacent) ||
                        !char.IsHighSurrogate(textAdjacent, textAdjacent.Length - 1)) return string.Empty;
                }
            }

            if (string.IsNullOrEmpty(textData)) return textData;

            if (CharacterCasing == CharacterCasing.Upper)
                // Get CultureInfo from the current input language for ToUpper/ToLower.
                textData = textData.ToUpper(InputLanguageManager.Current.CurrentInputLanguage);
            else if (CharacterCasing == CharacterCasing.Lower)
                // Get CultureInfo from the current input language for ToUpper/ToLower.
                textData = textData.ToLower(InputLanguageManager.Current.CurrentInputLanguage);

            if (!AcceptsReturn)
            {
                var endOfFirstLine = textData.IndexOf(Environment.NewLine, StringComparison.Ordinal);
                if (endOfFirstLine >= 0) textData = textData[..endOfFirstLine];
                endOfFirstLine = textData.AsSpan().IndexOfAny(TextPointerBase.NextLineCharacters);
                if (endOfFirstLine >= 0) textData = textData[..endOfFirstLine];
            }

            if (!AcceptsTab) textData = textData.Replace('\t', ' ');
        }

        return textData;
    }

    // This checks if the source is in UiScope or its style.
    // The key events or text input events should not be handled if the source is out side of
    // element (or style).
    // For example, when focus elment is UiScope's context menu,
    // TextEditor should ignore those events.
    internal bool _IsSourceInScope(object source)
    {
        if (source == UiScope) return true;

        if (source is FrameworkElement && ((FrameworkElement)source).TemplatedParent == UiScope) return true;

        return false;
    }

    internal void CompleteComposition()
    {
        TextStore?.CompleteComposition();

        ImmComposition?.CompleteComposition();
    }


    //......................................................
    //
    //  Misceleneous
    //
    //......................................................

    private bool IsBadSplitPosition(string text, int position)
    {
        //Need to handle more cases for international input such as combining, GB18030, composite characters.
        if ((text[position - 1] == '\r' && text[position] == '\n')
            ||
            (char.IsHighSurrogate(text, position - 1) && char.IsLowSurrogate(text, position)))
            return true;

        return false;
    }

    private void HandleMouseSelectionTick(object sender, EventArgs e)
    {
        if (_mouseSelectionState != null && !_mouseSelectionState.BringIntoViewInProgress &&
            TextView != null && TextView.IsValid && TextEditorSelection.IsPaginated(TextView))
        {
            _mouseSelectionState.BringIntoViewInProgress = true;
            TextView.BringPointIntoViewCompleted += HandleBringPointIntoViewCompleted;
            TextView.BringPointIntoViewAsync(_mouseSelectionState.Point, this);
        }
    }

    private void HandleBringPointIntoViewCompleted(object sender, BringPointIntoViewCompletedEventArgs e)
    {
        ITextPointer cursorPosition;
        Rect lastCharacterRect;

        Invariant.Assert(sender is ITextView);
        ((ITextView)sender).BringPointIntoViewCompleted -= HandleBringPointIntoViewCompleted;

        // If the mouse selection state is not available, it means that the mouse was
        // already released. It may happen when there is delay in view transitions
        // (i.e. page transition in DocumentViewerBase).
        // In such case ignore this event.
        if (_mouseSelectionState == null) return;
        _mouseSelectionState.BringIntoViewInProgress = false;

        if (e != null && !e.Cancelled && e.Error == null)
        {
            Invariant.Assert(e.UserState == this && TextView == sender);

            cursorPosition = e.Position;

            if (cursorPosition != null)
            {
                // Check end-of-container condition
                if (cursorPosition.GetNextInsertionPosition(LogicalDirection.Forward) == null &&
                    cursorPosition.ParentType !=
                    null) //  This check is a work around of bug that Parent can be null for some text boxes.
                {
                    // We are at the end of text container. Check whether mouse is farther than a last character
                    lastCharacterRect = cursorPosition.GetCharacterRect(LogicalDirection.Backward);
                    if (e.Point.X > lastCharacterRect.X + lastCharacterRect.Width) cursorPosition = TextContainer.End;
                }

                // Move the caret/selection to match the cursor position.
                Selection.ExtendSelectionByMouse(cursorPosition, _forceWordSelection, _forceParagraphSelection);
            }
            else
            {
                CancelExtendSelection();
            }
        }
        else
        {
            CancelExtendSelection();
        }
    }

    // This method is called asynchronously after the first layout update.
    private object InitTextStore(object o)
    {
        // We might have been detached before this callback got dispatched.
        if (!_pendingTextStoreInit) return null;

        // Init a TSF TextStore if any TIPs/IMEs are installed.
        if (TextContainer is TextContainer && TextServicesHost.Current != null)
        {
            // We need to make sure we get back a valid thread manager first since it's possible for
            // TextServicesLoader.ServicesInstalled to return true without TSF being usable.
            UnsafeNativeMethods.ITfThreadMgr threadManager = TextServicesLoader.Load();
            if (threadManager != null)
            {
                // Demand create the TextStore.
                if (TextStore == null)
                {
                    TextStore = new TextStore(this);
                    _weakThis = new TextEditorShutDownListener(this);
                }

                TextStore.OnAttach();
#if !WPF_XPLAT
                Marshal.ReleaseComObject(threadManager);
#endif
            }
        }

        _pendingTextStoreInit = false;

        return null;
    }


    // ................................................................
    //
    // Event Handlers: Internal Events
    //
    // ................................................................

    private void OnTextContainerChanged(object sender, TextContainerChangedEventArgs e)
    {
        // Set short short-term dirty indicator to true.
        // The indicator is used in TextEditorMouse.MoveFocusToUiScope to check
        // that there is no side effects happened in content during focus movement
        _ContentChangeCounter++;
    }

    // TextView.Updated event handler.
    private void OnTextViewUpdated(object sender, EventArgs e)
    {
        // The TextSelection needs to know about the change now.
        Selection.OnTextViewUpdated();

        // The TextView calls this method synchronously, before it finishes its Arrange
        // pass, so defer the remaining work until the TextView is valid.
        UiScope.Dispatcher.BeginInvoke(DispatcherPriority.Normal,
            new DispatcherOperationCallback(OnTextViewUpdatedWorker), EventArgs.Empty);

#if !WPF_XPLAT
        if (!_textStoreInitStarted)
        {
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,
                new DispatcherOperationCallback(InitTextStore), null);
            _pendingTextStoreInit = true;
            _textStoreInitStarted = true;
        }
#endif
    }

    // Responds to OnTextViewUpdated calls.
    private object OnTextViewUpdatedWorker(object o)
    {
        // Ignore the event if the editor has been detached from its scope
        if (TextView == null) return null;

        TextStore?.OnLayoutUpdated();

        // IMM32's OnLostFocus handler. Clean the composition string if it exists.
        if (_immEnabled) _immComposition?.OnLayoutUpdated();

        return null;
    }

    // IsEnabledChanged event handler for cleaning the caret element when uiScope is disabled.
    private static void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        var This = _GetTextEditor((FrameworkElement)sender);

        if (This == null) return;

        This.Selection.UpdateCaretAndHighlight();

        // Update the speller checker status.
        This.SetSpellCheckEnabled(This.IsSpellCheckEnabled);
        This.SetCustomDictionaries(This.IsSpellCheckEnabled);
    }

    // Callback for chagnes to the IsReadOnly property.
    private static void OnIsReadOnlyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not FrameworkElement frameworkElement) return;

        var This = _GetTextEditor(frameworkElement);
        if (This == null) return;

        // Update the spell check status.
        This.SetSpellCheckEnabled(This.IsSpellCheckEnabled);

        // Finalize any active IME composition when transitioning to true.
        if ((bool)e.NewValue && This.TextStore != null) This.TextStore.CompleteCompositionAsync();
    }

    // ................................................................
    //
    // Focus
    //
    // ................................................................

    // GotKeyboardFocusEvent handler.
    private static void OnGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        // Ignore the event if the sender is not new focus element.
        if (sender != e.NewFocus) return;

        var This = _GetTextEditor((FrameworkElement)sender);

        if (This == null) return;

        // Ignore the event if the editor has been detached from its scope
        // or if the element getting focus isn't our uiScope (in which case, it's our child)
        if (!This._IsEnabled) return;

        // Cicero's OnGotKeyboardFocus handler. It updates the focus DIM.
        This.TextStore?.OnGotFocus();

        // IMM32's OnGotFocus handler. Ready for the composition string.
        if (_immEnabled)
        {
            This._immComposition = ImmComposition.GetImmComposition(This.UiScope);

            if (This._immComposition != null)
            {
                This._immCompositionForDetach = new WeakReference<ImmComposition>(This._immComposition);
                This._immComposition.OnGotFocus(This);
            }
            else
            {
                This._immCompositionForDetach = null;
            }
        }

        // Redraw the caret to show the BiDi/normal caret.
        This.Selection.RefreshCaret();

        // Make selection visible
        // Note: Do not scroll to bring caret into view upon GotKeyboardFocus.
        This.Selection.UpdateCaretAndHighlight();
    }

    // LostKeyboardFocusEvent handler
    //
    // Stop the caret from blinking
    private static void OnLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        // Ignore the event if the sender is not old focus element.
        if (sender != e.OldFocus) return;

        var This = _GetTextEditor((FrameworkElement)sender);

        if (This == null) return;

        // Ignore the event if the editor has been detached from its scope
        // or the element losing focus isn't our uiScope (in which case, it's our child)
        if (!This._IsEnabled) return;

        // Note: Do not scroll to bring caret into view upon LostKeyboardFocus.
        This.Selection.UpdateCaretAndHighlight();

        // Call the TextStore's OnLostfocus handler.  Finalizes the curernt composition, if any.
        This.TextStore?.OnLostFocus();

        // IMM32's OnLostFocus handler. Clean the composition string if it exists.
        if (_immEnabled)
        {
            // Call ImmComposition OnLostFocus to clean up the event handler(SelectionChanged).
            This._immComposition?.OnLostFocus();

            // Set _immComposition as null not to access it until get new from the getting focus.
            This._immComposition = null;
        }
    }

    // LostFocusedElementEvent handler.
    private static void OnLostFocus(object sender, RoutedEventArgs e)
    {
        var This = _GetTextEditor((FrameworkElement)sender);

        if (This == null) return;

        // Un-vanish the cursor.
        TextEditorTyping._ShowCursor();

        // Ignore the event if the editor has been detached from its scope
        // or the element losing focus isn't our uiScope (in which case, it's our child)
        if (!This._IsEnabled) return;

        // Flush input queue and complete typing undo unit
        TextEditorTyping._FlushPendingInputItems(This);
        TextEditorTyping._BreakTypingSequence(This);

        // Release column resizing adorner, and interrupt table resising process (if any)
        This._tableColResizeInfo?.DisposeAdorner();
        This._tableColResizeInfo = null;

        // Hide selection
        This.Selection.UpdateCaretAndHighlight();
    }

    // ................................................................
    //
    // Undo-Redo
    //
    // ................................................................

    private static void OnUndo(object target, ExecutedRoutedEventArgs args)
    {
        var This = _GetTextEditor((FrameworkElement)target);

        if (This == null) return;

        // Ignore the event if the editor has been detached from its scope
        if (!This._IsEnabled) return;

        if (This.IsReadOnly) return;

        This.Undo();
    }

    private static void OnRedo(object target, ExecutedRoutedEventArgs args)
    {
        var This = _GetTextEditor((FrameworkElement)target);

        if (This == null) return;

        // Ignore the event if the editor has been detached from its scope
        if (!This._IsEnabled) return;

        if (This.IsReadOnly) return;

        This.Redo();
    }

    private static void OnQueryStatusUndo(object sender, CanExecuteRoutedEventArgs args)
    {
        var This = _GetTextEditor((FrameworkElement)sender);

        if (This == null) return;

        var undoManager = This._GetUndoManager();

        if (undoManager != null && undoManager.UndoCount > undoManager.MinUndoStackCount) args.CanExecute = true;
    }

    private static void OnQueryStatusRedo(object sender, CanExecuteRoutedEventArgs args)
    {
        var This = _GetTextEditor((FrameworkElement)sender);

        if (This == null) return;

        var undoManager = This._GetUndoManager();

        if (undoManager != null && undoManager.RedoCount > 0) args.CanExecute = true;
    }


    // We need to an event handler for Dispatcher's Dispose but we don't want to have
    // a strong referrence fromDispatcher. So TextEditorShutDownListener wraps this.
    private sealed class TextEditorShutDownListener : ShutDownListener
    {
        public TextEditorShutDownListener(TextEditor target)
            : base(target, ShutDownEvents.DomainUnload | ShutDownEvents.DispatcherShutdown)
        {
        }

        internal override void OnShutDown(object target, object sender, EventArgs e)
        {
            var editor = (TextEditor)target;
            editor.DetachTextStore(false /* finalizer */);
        }
    }

    private class MouseSelectionState
    {
        internal bool BringIntoViewInProgress;
        internal Point Point;
        internal DispatcherTimer Timer;
    }
}
