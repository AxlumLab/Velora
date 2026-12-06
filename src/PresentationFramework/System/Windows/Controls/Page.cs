// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: Implements the Avalon Page class
//

using System.Collections;
using System.ComponentModel;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Navigation;
using MS.Internal;
using MS.Internal.KnownBoxes;

namespace System.Windows.Controls;

[ContentProperty("Content")]
public class Page : FrameworkElement, IWindowService, IAddChild
{
    public static readonly DependencyProperty ContentProperty =
        ContentControl.ContentProperty.AddOwner(
            typeof(Page),
            new FrameworkPropertyMetadata(OnContentChanged));

    public static readonly DependencyProperty BackgroundProperty =
        Panel.BackgroundProperty.AddOwner(
            typeof(Page),
            new FrameworkPropertyMetadata(
                Panel.BackgroundProperty.GetDefaultValue(typeof(Panel)),
                FrameworkPropertyMetadataOptions.None));


    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            "Title", typeof(string), typeof(Page),
            new FrameworkPropertyMetadata(null, OnTitleChanged));

    public static readonly DependencyProperty KeepAliveProperty =
        JournalEntry.KeepAliveProperty.AddOwner(typeof(Page));

    public static readonly DependencyProperty ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner(typeof(Page));

    public static readonly DependencyProperty FontFamilyProperty =
        TextElement.FontFamilyProperty.AddOwner(typeof(Page));

    public static readonly DependencyProperty FontSizeProperty =
        TextElement.FontSizeProperty.AddOwner(typeof(Page));

    public static readonly DependencyProperty TemplateProperty =
        Control.TemplateProperty.AddOwner(
            typeof(Page),
            new FrameworkPropertyMetadata(
                null, // default value
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                OnTemplateChanged));

    private static readonly DependencyObjectType _dType;


    private bool _isTopLevel;
    private PageHelperObject _pho;
    private SetPropertyFlags _setPropertyFlags = SetPropertyFlags.None;
    private ControlTemplate _templateCache;

    static Page()
    {
        // We use IWindowService change notifications to propagate the cached values to the Window
        Window.IWindowServiceProperty.OverrideMetadata(
            typeof(Page),
            new FrameworkPropertyMetadata(_OnWindowServiceChanged));

        // (Window/NavigationWindow and Page should not be focusable)
        // This makes Page non-focusable.  If FocusedElement is set on the Page, focus would
        // go to that element, otherwise, it will be null.  Page taking focus doesn't make 
        // sense, instead, it should be forwared to some more meaningful element in the tree.
        FocusableProperty.OverrideMetadata(typeof(Page), new FrameworkPropertyMetadata(BooleanBoxes.FalseBox));

        DefaultStyleKeyProperty.OverrideMetadata(typeof(Page), new FrameworkPropertyMetadata(typeof(Page)));
        _dType = DependencyObjectType.FromSystemTypeInternal(typeof(Page));
    }

    public Page()
    {
        // Initialize the _templateCache to the default value for TemplateProperty. 
        // If the default value is non-null then wire it to the current instance.
        var metadata = TemplateProperty.GetMetadata(DependencyObjectType);
        var defaultValue = (ControlTemplate)metadata.DefaultValue;
        if (defaultValue != null)
            OnTemplateChanged(this,
                new DependencyPropertyChangedEventArgs(TemplateProperty, metadata, null, defaultValue));
    }

    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            VerifyAccess();
            return new SingleChildEnumerator(Content);
        }
    }

    public object Content
    {
        get
        {
            VerifyAccess();
            return GetValue(ContentProperty);
        }
        set
        {
            VerifyAccess();
            SetValue(ContentProperty, value);
        }
    }

    [Localizability(LocalizationCategory.Title)]
    public string WindowTitle
    {
        get
        {
            VerifyAccess();
            return ((IWindowService)this).Title;
        }

        set
        {
            VerifyAccess();
            ((IWindowService)this).Title = value;
        }
    }

    public double WindowHeight
    {
        get
        {
            VerifyAccess();
            return ((IWindowService)this).Height;
        }

        set
        {
            VerifyAccess();
            ((IWindowService)this).Height = value;
        }
    }

    public double WindowWidth
    {
        get
        {
            VerifyAccess();
            return ((IWindowService)this).Width;
        }

        set
        {
            VerifyAccess();
            ((IWindowService)this).Width = value;
        }
    }

    [Category("Appearance")]
    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public bool ShowsNavigationUI
    {
        get
        {
            VerifyAccess();
            if (WindowService == null)
                throw new InvalidOperationException(SR.CannotQueryPropertiesWhenPageNotInTreeWithWindow);

            // Return false if it is not NavigationWindow.
            if (WindowService is NavigationWindow navWin) return navWin.ShowsNavigationUI;

            return false;
        }

        set
        {
            VerifyAccess();
            if (WindowService == null)
            {
                PageHelperObject._showsNavigationUI = value;
                PropertyIsSet(SetPropertyFlags.ShowsNavigationUI);
            }
            else if (_isTopLevel) // only top level page can set this property
            {
                SetShowsNavigationUI(value);
                PropertyIsSet(SetPropertyFlags.ShowsNavigationUI);
            }
        }
    }

    public bool KeepAlive
    {
        get => JournalEntry.GetKeepAlive(this);

        set => JournalEntry.SetKeepAlive(this, value);
    }

    public NavigationService NavigationService => NavigationService.GetNavigationService(this);

    [Bindable(true)]
    [Category("Appearance")]
    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    [Bindable(true)]
    [Category("Appearance")]
    [Localizability(
        LocalizationCategory.Font,
        Modifiability = Modifiability.Unmodifiable
    )]
    public FontFamily FontFamily
    {
        get => (FontFamily)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    [TypeConverter(typeof(FontSizeConverter))]
    [Bindable(true)]
    [Category("Appearance")]
    [Localizability(LocalizationCategory.None)] // FontSize is localizable        
    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }


    public ControlTemplate Template
    {
        get => _templateCache;
        set => SetValue(TemplateProperty, value);
    }

    // Internal Helper so the FrameworkElement could see this property
    internal override FrameworkTemplate TemplateInternal => Template;

    // Internal Helper so the FrameworkElement could see the template cache
    internal override FrameworkTemplate TemplateCache
    {
        get => _templateCache;
        set => _templateCache = (ControlTemplate)value;
    }


    private IWindowService WindowService { get; set; }

    private PageHelperObject PageHelperObject
    {
        get
        {
            _pho ??= new PageHelperObject();
            return _pho;
        }
    }

    //
    //  This property
    //  1. Finds the correct initial size for the _effectiveValues store on the current DependencyObject
    //  2. This is a performance optimization
    //
    internal override int EffectiveValuesInitialSize => 19;


    // Returns the DependencyObjectType for the registered ThemeStyleKey's default 
    // value. Controls will override this method to return approriate types.
    internal override DependencyObjectType DTypeThemeStyleKey => _dType;

    void IAddChild.AddChild(object obj)
    {
        VerifyAccess();

        // if content is the first child or being cleared, set directly
        if (Content == null || obj == null)
            Content = obj;
        else
            throw new InvalidOperationException(SR.PageCannotHaveMultipleContent);
    }

    void IAddChild.AddText(string str)
    {
        XamlSerializerUtil.ThrowIfNonWhiteSpaceInAddText(str, this);
    }

    // All these properties are implemented
    // as "bound" to the window service.  For 
    // example, getting WindowTitle will return Window.Title,
    // setting WindowTitle will set Window.Title. 
    //

    string IWindowService.Title
    {
        get
        {
            VerifyAccess();
            if (WindowService == null)
                throw new InvalidOperationException(SR.CannotQueryPropertiesWhenPageNotInTreeWithWindow);
            return WindowService.Title;
        }

        set
        {
            VerifyAccess();
            if (WindowService == null)
            {
                PageHelperObject._windowTitle = value;
                PropertyIsSet(SetPropertyFlags.WindowTitle);
            }
            else if (_isTopLevel) // only top level page can set this property
            {
                WindowService.Title = value;
                PropertyIsSet(SetPropertyFlags.WindowTitle);
            }
        }
    }

    double IWindowService.Height
    {
        get
        {
            VerifyAccess();
            if (WindowService == null)
                throw new InvalidOperationException(SR.CannotQueryPropertiesWhenPageNotInTreeWithWindow);
            return WindowService.Height;
        }

        set
        {
            VerifyAccess();
            if (WindowService == null)
            {
                PageHelperObject._windowHeight = value;
                PropertyIsSet(SetPropertyFlags.WindowHeight);
            }
            else if (_isTopLevel) // only top level page can set this property
            {
                if (!WindowService.UserResized) WindowService.Height = value;
                PropertyIsSet(SetPropertyFlags.WindowHeight);
            }
        }
    }

    double IWindowService.Width
    {
        get
        {
            VerifyAccess();
            if (WindowService == null)
                throw new InvalidOperationException(SR.CannotQueryPropertiesWhenPageNotInTreeWithWindow);
            return WindowService.Width;
        }

        set
        {
            VerifyAccess();
            if (WindowService == null)
            {
                PageHelperObject._windowWidth = value;
                PropertyIsSet(SetPropertyFlags.WindowWidth);
            }
            else if (_isTopLevel) // only top level page can set this property
            {
                if (!WindowService.UserResized) WindowService.Width = value;
                PropertyIsSet(SetPropertyFlags.WindowWidth);
            }
        }
    }

    bool IWindowService.UserResized
    {
        get
        {
            Invariant.Assert(WindowService != null, "_currentIws cannot be null here.");
            return WindowService.UserResized;
        }
    }

    internal bool ShouldJournalWindowTitle()
    {
        return IsPropertySet(SetPropertyFlags.WindowTitle);
    }

    // If the Title has changed we want to set the flag.
    private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Page)d).PropertyIsSet(SetPropertyFlags.Title);
    }

    // Internal helper so FrameworkElement could see call the template changed virtual
    internal override void OnTemplateChangedInternal(FrameworkTemplate oldTemplate, FrameworkTemplate newTemplate)
    {
        OnTemplateChanged((ControlTemplate)oldTemplate, (ControlTemplate)newTemplate);
    }

    // Property invalidation callback invoked when TemplateProperty is changed
    private static void OnTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var p = (Page)d;
        StyleHelper.UpdateTemplateCache(p, (FrameworkTemplate)e.OldValue, (FrameworkTemplate)e.NewValue,
            TemplateProperty);
    }

    protected virtual void OnTemplateChanged(
        ControlTemplate oldTemplate, ControlTemplate newTemplate)
    {
    }


    protected override Size MeasureOverride(Size constraint)
    {
        VerifyAccess();
        var count = VisualChildrenCount;


        if (count > 0)
            if (GetVisualChild(0) is UIElement child)
            {
                child.Measure(constraint);
                return child.DesiredSize;
            }

        return new Size(0, 0);
    }

    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        VerifyAccess();
        var count = VisualChildrenCount;

        if (count > 0)
        {
            var child = GetVisualChild(0) as UIElement;

            child?.Arrange(new Rect(new Point(), arrangeBounds));
        }

        return arrangeBounds;
    }

    protected internal sealed override void OnVisualParentChanged(DependencyObject oldParent)
    {
        VerifyAccess();
        base.OnVisualParentChanged(oldParent);

        // When Page is added to a tree, it can only be the root element of Window's or Frame's Content. 
        // In code, it means you can only add Page to a tree via Window.Content = Page, Frame.Content = Page, 
        // or equivalent such as navigation.
        // So we only allow a Page to be parented by a Visual (parent) in the following
        // cases:
        // 1. The visual parent is null.
        // 2. The logical parent is Window (Frame's Content is not its logical child).
        // 3. When the logical parent is not Window, it can only be the case of Page inside of a Frame. We can verify that
        //    by checking the Content of the Page's NavigationService is the Page itself. 
        //    The NavigationService dp and its Content property both are set before logical and/or visual Parent change.
        // 4. Exception should be thrown in any other situations, except for the v1 compatibility case below.


        // Need to check whether visual parent is null first, because if the app caught the exception as a result of setting illegal parent, 
        // and it removes the Page from the wrongly set parent, the visual link is removed first before the logical link. 
        // As a result when OnVisualParentChanged is fired, visualParent is null while the logical Parent is still the old one; Parent getter
        // here will return the illegal one. 

        if (VisualTreeHelper.GetParent(this) is not Visual visualParent ||
            Parent is Window ||
            (NavigationService != null && NavigationService.Content == this))
            return;

        // NOTE (Huwang 03/09/2007): The code below walks up the TemplatedParent chain until it finds the first Frame or Window. It does not 
        // check whether Window.Content or Frame.Content is Page. So it allows the scenario where Page can be in any element’s template and 
        // be parented by any element as long as the template is nested inside a Window or Frame, as demoed below
        //
        // <Window>
        //    <Window.Template>
        //         ...
        //         <Button>
        //            <Button.Template>
        //               ...
        //              <DockPanel>
        //               ...
        //               <Page>
        //         ...
        //
        // This is not what we intend to establish and support. But we discovered this after shipping V1. We need to maintain this behavior until
        // V4.0 when we will have an opportunity to do BC. Will file a bug for V4.0.

        var isParentValid = false;
        // Don't worry about FCE since FCE is not a visual
        if (visualParent is FrameworkElement feParent)
        {
            var parent = feParent as DependencyObject;

            // walk the StyledParent chain
            while (feParent != null && feParent.TemplatedParent != null)
            {
                parent = feParent.TemplatedParent;
                // don't care if this cast fails to null b/c StyledParent
                // are supposed to be FE or FCE and FCE is not part of the
                // visual tree.
                feParent = parent as FrameworkElement;

                // (Page throws InvalidOperationException when 
                // navigated to by a Frame which is part of the style visual 
                // tree of an element)

                // We need this here for the case when Frame is in the style 
                // of an element
                if (feParent is Frame) break;
            }

            if (parent is Window or Frame) isParentValid = true;
        }

        if (!isParentValid) throw new InvalidOperationException(SR.ParentOfPageMustBeWindowOrFrame);
    }


    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var page = (Page)d;
        page.OnContentChanged(e.OldValue, e.NewValue);
    }

    private void OnContentChanged(object oldContent, object newContent)
    {
        RemoveLogicalChild(oldContent);
        AddLogicalChild(newContent);
    }

    private static void _OnWindowServiceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var p = d as Page;
        Debug.Assert(p != null, "DependencyObject must be of type Page.");

        p.OnWindowServiceChanged(e.NewValue as IWindowService);
    }

    private void OnWindowServiceChanged(IWindowService iws)
    {
        WindowService = iws;
        DetermineTopLevel();

        if (WindowService != null)
            if (_isTopLevel)
                PropagateProperties();
    }

    private void DetermineTopLevel()
    {
        if (Parent is FrameworkElement feParent && feParent.InheritanceBehavior == InheritanceBehavior.Default)
            _isTopLevel = true;
        else
            _isTopLevel = false;
    }

    private void PropagateProperties()
    {
        Debug.Assert(WindowService != null, "_currentIws cannot be null here. Caller should always verify it");

        if (_pho == null) return;

        if (IsPropertySet(SetPropertyFlags.WindowTitle)) WindowService.Title = PageHelperObject._windowTitle;
        if (IsPropertySet(SetPropertyFlags.WindowHeight) && !WindowService.UserResized)
            WindowService.Height = PageHelperObject._windowHeight;

        if (IsPropertySet(SetPropertyFlags.WindowWidth) && !WindowService.UserResized)
            WindowService.Width = PageHelperObject._windowWidth;

        if (IsPropertySet(SetPropertyFlags.ShowsNavigationUI))
            SetShowsNavigationUI(PageHelperObject._showsNavigationUI);
    }

    private void SetShowsNavigationUI(bool showsNavigationUI)
    {
        var navWin = WindowService as NavigationWindow;
        navWin?.ShowsNavigationUI = showsNavigationUI;
    }

    private bool IsPropertySet(SetPropertyFlags property)
    {
        return (_setPropertyFlags & property) != 0;
    }

    private void PropertyIsSet(SetPropertyFlags property)
    {
        _setPropertyFlags |= property;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeWindowTitle()
    {
        return IsPropertySet(SetPropertyFlags.WindowTitle);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeWindowHeight()
    {
        return IsPropertySet(SetPropertyFlags.WindowHeight);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeWindowWidth()
    {
        return IsPropertySet(SetPropertyFlags.WindowWidth);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeTitle()
    {
        return IsPropertySet(SetPropertyFlags.Title);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeShowsNavigationUI()
    {
        return IsPropertySet(SetPropertyFlags.ShowsNavigationUI);
    }
}

internal class PageHelperObject
{
    internal bool _showsNavigationUI;

    //we start to cache these properties because the window is not necessarly available 
    //when the values are set. Also we need to be able to tell whether a property has been
    //set per property so that we will know which one is set. We have a bool variable per property 
    //for that purpose. 
    internal string _text;
    internal double _windowHeight;
    internal string _windowTitle;
    internal double _windowWidth;
}

[Flags]
internal enum SetPropertyFlags : byte
{
    WindowTitle = 0x01,
    WindowHeight = 0x02,
    WindowWidth = 0x04,
    Title = 0x08,
    ShowsNavigationUI = 0x10,

    None = 0x00
}