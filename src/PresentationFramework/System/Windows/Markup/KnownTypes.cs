// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description:
//      Definition of known types in PresentationFramework.dll and
//      PresentationCore.dll and WindowsBase.dll
//
//  THIS FILE HAS BEEN AUTOMATICALLY GENERATED.
//    (See generator code in wcp\tools\KnownTypes\KnownTypesInitializer.cs)
//
//  If you are REMOVING or RENAMING an EXISTING TYPE, then a build error has sent
//  you here because this file no longer compiles.
//  The MINIMAL REQUIRED steps are:
//       you have renamed or removed in Framework, Core or Base
//    2) Update BamlWriterVersion in BamlVersionHeader.cs, incrementing the second number
//    3) Build the WCP compiler.   To do that; (on FRE) build from wcp\build.
//       When it tells you the WCP compiler has changed, install it in the root
//       To do that: cd \nt\tools and run UpdateWcpCompiler.
//       (Don't forget to check in this compiler updates with your WCP changes)
//    4) Build from wcp.  (FRE or CHK) Make certain that wcp builds cleanly.
//    5) Don't forget to check in compiler updates in the root Tools directory
//    Note: There is no need to regenerate from the tool in this case.
//
//  IF you are ADDING NEW TYPES, or you want the new name of a RENAMED TYPE to showup:
//  The OPTIONAL or ADDITIONAL steps (to use perf optimization for your type) are:
//    1) Build the dll(s) that define the new types
//    2) Update BamlWriterVersion in BamlVersionHeader.cs, incrementing the second number
//    3) (On FRE build) Run wcp\tools\buildscripts\UpdateKnownTypes.cmd
//       Or more directly you can run: KnownTypesInitializer.exe
//      Note: You may see other new types that have been have added since the last time
//            this file was generated.
//    4) Build the WCP compiler.   To do that; (on FRE) build from wcp\build.
//       When it tells you the WCP compiler has changed, install it in the root
//       To do that: cd \nt\tools and run UpdateWcpCompiler.
//       (Don't forget to check in this compiler updates with your WCP changes)
//    5) (FRE or CHK) Rebuild everything under wcp to pick up the KnownTypes changes
//    6) Don't forget to check in compiler updates in the root Tools directory
//
//   This file is shared by PresentationFramework.dll and PresentaionBuildTasks.dll.
//
//   The code marked with #if PBTCOMPILER is compiled into PresentationBuildTasks.dll.
//   The code marked with #if !PBTCOMPILER is compiled into PresenationFramework.dll
//   The code without #if flag will be compiled into both dlls.
//

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Converters;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Navigation;
using System.Windows.Resources;
using System.Windows.Shapes;
// TypeConverters
// CultureInfo KnownType

#if PBTCOMPILER
namespace MS.Internal.Markup
#else
namespace System.Windows.Markup;
#endif

// This enum specifies the TypeIds we use for know types in BAML
// The baml files contains the negative of these values
internal enum KnownElements : short
{
    UnknownElement = 0,
    AccessText,
    AdornedElementPlaceholder,
    Adorner,
    AdornerDecorator,
    AdornerLayer,
    AffineTransform3D,
    AmbientLight,
    AnchoredBlock,
    Animatable,
    AnimationClock,
    AnimationTimeline,
    Application,
    ArcSegment,
    ArrayExtension,
    AxisAngleRotation3D,
    BaseIListConverter,
    BeginStoryboard,
    BevelBitmapEffect,
    BezierSegment,
    Binding,
    BindingBase,
    BindingExpression,
    BindingExpressionBase,
    BindingListCollectionView,
    BitmapDecoder,
    BitmapEffect,
    BitmapEffectCollection,
    BitmapEffectGroup,
    BitmapEffectInput,
    BitmapEncoder,
    BitmapFrame,
    BitmapImage,
    BitmapMetadata,
    BitmapPalette,
    BitmapSource,
    Block,
    BlockUIContainer,
    BlurBitmapEffect,
    BmpBitmapDecoder,
    BmpBitmapEncoder,
    Bold,
    BoolIListConverter,
    Boolean,
    BooleanAnimationBase,
    BooleanAnimationUsingKeyFrames,
    BooleanConverter,
    BooleanKeyFrame,
    BooleanKeyFrameCollection,
    BooleanToVisibilityConverter,
    Border,
    BorderGapMaskConverter,
    Brush,
    BrushConverter,
    BulletDecorator,
    Button,
    ButtonBase,
    Byte,
    ByteAnimation,
    ByteAnimationBase,
    ByteAnimationUsingKeyFrames,
    ByteConverter,
    ByteKeyFrame,
    ByteKeyFrameCollection,
    CachedBitmap,
    Camera,
    Canvas,
    Char,
    CharAnimationBase,
    CharAnimationUsingKeyFrames,
    CharConverter,
    CharIListConverter,
    CharKeyFrame,
    CharKeyFrameCollection,
    CheckBox,
    Clock,
    ClockController,
    ClockGroup,
    CollectionContainer,
    CollectionView,
    CollectionViewSource,
    Color,
    ColorAnimation,
    ColorAnimationBase,
    ColorAnimationUsingKeyFrames,
    ColorConvertedBitmap,
    ColorConvertedBitmapExtension,
    ColorConverter,
    ColorKeyFrame,
    ColorKeyFrameCollection,
    ColumnDefinition,
    CombinedGeometry,
    ComboBox,
    ComboBoxItem,
    CommandConverter,
    ComponentResourceKey,
    ComponentResourceKeyConverter,
    CompositionTarget,
    Condition,
    ContainerVisual,
    ContentControl,
    ContentElement,
    ContentPresenter,
    ContentPropertyAttribute,
    ContentWrapperAttribute,
    ContextMenu,
    ContextMenuService,
    Control,
    ControlTemplate,
    ControllableStoryboardAction,
    CornerRadius,
    CornerRadiusConverter,
    CroppedBitmap,
    CultureInfo,
    CultureInfoConverter,
    CultureInfoIetfLanguageTagConverter,
    Cursor,
    CursorConverter,
    DashStyle,
    DataChangedEventManager,
    DataTemplate,
    DataTemplateKey,
    DataTrigger,
    DateTime,
    DateTimeConverter,
    DateTimeConverter2,
    Decimal,
    DecimalAnimation,
    DecimalAnimationBase,
    DecimalAnimationUsingKeyFrames,
    DecimalConverter,
    DecimalKeyFrame,
    DecimalKeyFrameCollection,
    Decorator,
    DefinitionBase,
    DependencyObject,
    DependencyProperty,
    DependencyPropertyConverter,
    DialogResultConverter,
    DiffuseMaterial,
    DirectionalLight,
    DiscreteBooleanKeyFrame,
    DiscreteByteKeyFrame,
    DiscreteCharKeyFrame,
    DiscreteColorKeyFrame,
    DiscreteDecimalKeyFrame,
    DiscreteDoubleKeyFrame,
    DiscreteInt16KeyFrame,
    DiscreteInt32KeyFrame,
    DiscreteInt64KeyFrame,
    DiscreteMatrixKeyFrame,
    DiscreteObjectKeyFrame,
    DiscretePoint3DKeyFrame,
    DiscretePointKeyFrame,
    DiscreteQuaternionKeyFrame,
    DiscreteRectKeyFrame,
    DiscreteRotation3DKeyFrame,
    DiscreteSingleKeyFrame,
    DiscreteSizeKeyFrame,
    DiscreteStringKeyFrame,
    DiscreteThicknessKeyFrame,
    DiscreteVector3DKeyFrame,
    DiscreteVectorKeyFrame,
    DockPanel,
    DocumentPageView,
    DocumentReference,
    DocumentViewer,
    DocumentViewerBase,
    Double,
    DoubleAnimation,
    DoubleAnimationBase,
    DoubleAnimationUsingKeyFrames,
    DoubleAnimationUsingPath,
    DoubleCollection,
    DoubleCollectionConverter,
    DoubleConverter,
    DoubleIListConverter,
    DoubleKeyFrame,
    DoubleKeyFrameCollection,
    Drawing,
    DrawingBrush,
    DrawingCollection,
    DrawingContext,
    DrawingGroup,
    DrawingImage,
    DrawingVisual,
    DropShadowBitmapEffect,
    Duration,
    DurationConverter,
    DynamicResourceExtension,
    DynamicResourceExtensionConverter,
    Ellipse,
    EllipseGeometry,
    EmbossBitmapEffect,
    EmissiveMaterial,
    EnumConverter,
    EventManager,
    EventSetter,
    EventTrigger,
    Expander,
    Expression,
    ExpressionConverter,
    Figure,
    FigureLength,
    FigureLengthConverter,
    FixedDocument,
    FixedDocumentSequence,
    FixedPage,
    Floater,
    FlowDocument,
    FlowDocumentPageViewer,
    FlowDocumentReader,
    FlowDocumentScrollViewer,
    FocusManager,
    FontFamily,
    FontFamilyConverter,
    FontSizeConverter,
    FontStretch,
    FontStretchConverter,
    FontStyle,
    FontStyleConverter,
    FontWeight,
    FontWeightConverter,
    FormatConvertedBitmap,
    Frame,
    FrameworkContentElement,
    FrameworkElement,
    FrameworkElementFactory,
    FrameworkPropertyMetadata,
    FrameworkPropertyMetadataOptions,
    FrameworkRichTextComposition,
    FrameworkTemplate,
    FrameworkTextComposition,
    Freezable,
    GeneralTransform,
    GeneralTransformCollection,
    GeneralTransformGroup,
    Geometry,
    Geometry3D,
    GeometryCollection,
    GeometryConverter,
    GeometryDrawing,
    GeometryGroup,
    GeometryModel3D,
    GestureRecognizer,
    GifBitmapDecoder,
    GifBitmapEncoder,
    GlyphRun,
    GlyphRunDrawing,
    GlyphTypeface,
    Glyphs,
    GradientBrush,
    GradientStop,
    GradientStopCollection,
    Grid,
    GridLength,
    GridLengthConverter,
    GridSplitter,
    GridView,
    GridViewColumn,
    GridViewColumnHeader,
    GridViewHeaderRowPresenter,
    GridViewRowPresenter,
    GridViewRowPresenterBase,
    GroupBox,
    GroupItem,
    Guid,
    GuidConverter,
    GuidelineSet,
    HeaderedContentControl,
    HeaderedItemsControl,
    HierarchicalDataTemplate,
    HostVisual,
    Hyperlink,
    IAddChild,
    IAddChildInternal,
    ICommand,
    IComponentConnector,
    INameScope,
    IStyleConnector,
    IconBitmapDecoder,
    Image,
    ImageBrush,
    ImageDrawing,
    ImageMetadata,
    ImageSource,
    ImageSourceConverter,
    InPlaceBitmapMetadataWriter,
    InkCanvas,
    InkPresenter,
    Inline,
    InlineCollection,
    InlineUIContainer,
    InputBinding,
    InputDevice,
    InputLanguageManager,
    InputManager,
    InputMethod,
    InputScope,
    InputScopeConverter,
    InputScopeName,
    InputScopeNameConverter,
    Int16,
    Int16Animation,
    Int16AnimationBase,
    Int16AnimationUsingKeyFrames,
    Int16Converter,
    Int16KeyFrame,
    Int16KeyFrameCollection,
    Int32,
    Int32Animation,
    Int32AnimationBase,
    Int32AnimationUsingKeyFrames,
    Int32Collection,
    Int32CollectionConverter,
    Int32Converter,
    Int32KeyFrame,
    Int32KeyFrameCollection,
    Int32Rect,
    Int32RectConverter,
    Int64,
    Int64Animation,
    Int64AnimationBase,
    Int64AnimationUsingKeyFrames,
    Int64Converter,
    Int64KeyFrame,
    Int64KeyFrameCollection,
    Italic,
    ItemCollection,
    ItemsControl,
    ItemsPanelTemplate,
    ItemsPresenter,
    JournalEntry,
    JournalEntryListConverter,
    JournalEntryUnifiedViewConverter,
    JpegBitmapDecoder,
    JpegBitmapEncoder,
    KeyBinding,
    KeyConverter,
    KeyGesture,
    KeyGestureConverter,
    KeySpline,
    KeySplineConverter,
    KeyTime,
    KeyTimeConverter,
    KeyboardDevice,
    Label,
    LateBoundBitmapDecoder,
    LengthConverter,
    Light,
    Line,
    LineBreak,
    LineGeometry,
    LineSegment,
    LinearByteKeyFrame,
    LinearColorKeyFrame,
    LinearDecimalKeyFrame,
    LinearDoubleKeyFrame,
    LinearGradientBrush,
    LinearInt16KeyFrame,
    LinearInt32KeyFrame,
    LinearInt64KeyFrame,
    LinearPoint3DKeyFrame,
    LinearPointKeyFrame,
    LinearQuaternionKeyFrame,
    LinearRectKeyFrame,
    LinearRotation3DKeyFrame,
    LinearSingleKeyFrame,
    LinearSizeKeyFrame,
    LinearThicknessKeyFrame,
    LinearVector3DKeyFrame,
    LinearVectorKeyFrame,
    List,
    ListBox,
    ListBoxItem,
    ListCollectionView,
    ListItem,
    ListView,
    ListViewItem,
    Localization,
    LostFocusEventManager,
    MarkupExtension,
    Material,
    MaterialCollection,
    MaterialGroup,
    Matrix,
    Matrix3D,
    Matrix3DConverter,
    MatrixAnimationBase,
    MatrixAnimationUsingKeyFrames,
    MatrixAnimationUsingPath,
    MatrixCamera,
    MatrixConverter,
    MatrixKeyFrame,
    MatrixKeyFrameCollection,
    MatrixTransform,
    MatrixTransform3D,
    MediaClock,
    MediaElement,
    MediaPlayer,
    MediaTimeline,
    Menu,
    MenuBase,
    MenuItem,
    MenuScrollingVisibilityConverter,
    MeshGeometry3D,
    Model3D,
    Model3DCollection,
    Model3DGroup,
    ModelVisual3D,
    ModifierKeysConverter,
    MouseActionConverter,
    MouseBinding,
    MouseDevice,
    MouseGesture,
    MouseGestureConverter,
    MultiBinding,
    MultiBindingExpression,
    MultiDataTrigger,
    MultiTrigger,
    NameScope,
    NavigationWindow,
    NullExtension,
    NullableBoolConverter,
    NullableConverter,
    NumberSubstitution,
    Object,
    ObjectAnimationBase,
    ObjectAnimationUsingKeyFrames,
    ObjectDataProvider,
    ObjectKeyFrame,
    ObjectKeyFrameCollection,
    OrthographicCamera,
    OuterGlowBitmapEffect,
    Page,
    PageContent,
    PageFunctionBase,
    Panel,
    Paragraph,
    ParallelTimeline,
    ParserContext,
    PasswordBox,
    Path,
    PathFigure,
    PathFigureCollection,
    PathFigureCollectionConverter,
    PathGeometry,
    PathSegment,
    PathSegmentCollection,
    PauseStoryboard,
    Pen,
    PerspectiveCamera,
    PixelFormat,
    PixelFormatConverter,
    PngBitmapDecoder,
    PngBitmapEncoder,
    Point,
    Point3D,
    Point3DAnimation,
    Point3DAnimationBase,
    Point3DAnimationUsingKeyFrames,
    Point3DCollection,
    Point3DCollectionConverter,
    Point3DConverter,
    Point3DKeyFrame,
    Point3DKeyFrameCollection,
    Point4D,
    Point4DConverter,
    PointAnimation,
    PointAnimationBase,
    PointAnimationUsingKeyFrames,
    PointAnimationUsingPath,
    PointCollection,
    PointCollectionConverter,
    PointConverter,
    PointIListConverter,
    PointKeyFrame,
    PointKeyFrameCollection,
    PointLight,
    PointLightBase,
    PolyBezierSegment,
    PolyLineSegment,
    PolyQuadraticBezierSegment,
    Polygon,
    Polyline,
    Popup,
    PresentationSource,
    PriorityBinding,
    PriorityBindingExpression,
    ProgressBar,
    ProjectionCamera,
    PropertyPath,
    PropertyPathConverter,
    QuadraticBezierSegment,
    Quaternion,
    QuaternionAnimation,
    QuaternionAnimationBase,
    QuaternionAnimationUsingKeyFrames,
    QuaternionConverter,
    QuaternionKeyFrame,
    QuaternionKeyFrameCollection,
    QuaternionRotation3D,
    RadialGradientBrush,
    RadioButton,
    RangeBase,
    Rect,
    Rect3D,
    Rect3DConverter,
    RectAnimation,
    RectAnimationBase,
    RectAnimationUsingKeyFrames,
    RectConverter,
    RectKeyFrame,
    RectKeyFrameCollection,
    Rectangle,
    RectangleGeometry,
    RelativeSource,
    RemoveStoryboard,
    RenderOptions,
    RenderTargetBitmap,
    RepeatBehavior,
    RepeatBehaviorConverter,
    RepeatButton,
    ResizeGrip,
    ResourceDictionary,
    ResourceKey,
    ResumeStoryboard,
    RichTextBox,
    RotateTransform,
    RotateTransform3D,
    Rotation3D,
    Rotation3DAnimation,
    Rotation3DAnimationBase,
    Rotation3DAnimationUsingKeyFrames,
    Rotation3DKeyFrame,
    Rotation3DKeyFrameCollection,
    RoutedCommand,
    RoutedEvent,
    RoutedEventConverter,
    RoutedUICommand,
    RoutingStrategy,
    RowDefinition,
    Run,
    RuntimeNamePropertyAttribute,
    SByte,
    SByteConverter,
    ScaleTransform,
    ScaleTransform3D,
    ScrollBar,
    ScrollContentPresenter,
    ScrollViewer,
    Section,
    SeekStoryboard,
    Selector,
    Separator,
    SetStoryboardSpeedRatio,
    Setter,
    SetterBase,
    Shape,
    Single,
    SingleAnimation,
    SingleAnimationBase,
    SingleAnimationUsingKeyFrames,
    SingleConverter,
    SingleKeyFrame,
    SingleKeyFrameCollection,
    Size,
    Size3D,
    Size3DConverter,
    SizeAnimation,
    SizeAnimationBase,
    SizeAnimationUsingKeyFrames,
    SizeConverter,
    SizeKeyFrame,
    SizeKeyFrameCollection,
    SkewTransform,
    SkipStoryboardToFill,
    Slider,
    SolidColorBrush,
    SoundPlayerAction,
    Span,
    SpecularMaterial,
    SpellCheck,
    SplineByteKeyFrame,
    SplineColorKeyFrame,
    SplineDecimalKeyFrame,
    SplineDoubleKeyFrame,
    SplineInt16KeyFrame,
    SplineInt32KeyFrame,
    SplineInt64KeyFrame,
    SplinePoint3DKeyFrame,
    SplinePointKeyFrame,
    SplineQuaternionKeyFrame,
    SplineRectKeyFrame,
    SplineRotation3DKeyFrame,
    SplineSingleKeyFrame,
    SplineSizeKeyFrame,
    SplineThicknessKeyFrame,
    SplineVector3DKeyFrame,
    SplineVectorKeyFrame,
    SpotLight,
    StackPanel,
    StaticExtension,
    StaticResourceExtension,
    StatusBar,
    StatusBarItem,
    StickyNoteControl,
    StopStoryboard,
    Storyboard,
    StreamGeometry,
    StreamGeometryContext,
    StreamResourceInfo,
    String,
    StringAnimationBase,
    StringAnimationUsingKeyFrames,
    StringConverter,
    StringKeyFrame,
    StringKeyFrameCollection,
    StrokeCollection,
    StrokeCollectionConverter,
    Style,
    Stylus,
    StylusDevice,
    TabControl,
    TabItem,
    TabPanel,
    Table,
    TableCell,
    TableColumn,
    TableRow,
    TableRowGroup,
    TabletDevice,
    TemplateBindingExpression,
    TemplateBindingExpressionConverter,
    TemplateBindingExtension,
    TemplateBindingExtensionConverter,
    TemplateKey,
    TemplateKeyConverter,
    TextBlock,
    TextBox,
    TextBoxBase,
    TextComposition,
    TextCompositionManager,
    TextDecoration,
    TextDecorationCollection,
    TextDecorationCollectionConverter,
    TextEffect,
    TextEffectCollection,
    TextElement,
    TextSearch,
    ThemeDictionaryExtension,
    Thickness,
    ThicknessAnimation,
    ThicknessAnimationBase,
    ThicknessAnimationUsingKeyFrames,
    ThicknessConverter,
    ThicknessKeyFrame,
    ThicknessKeyFrameCollection,
    Thumb,
    TickBar,
    TiffBitmapDecoder,
    TiffBitmapEncoder,
    TileBrush,
    TimeSpan,
    TimeSpanConverter,
    Timeline,
    TimelineCollection,
    TimelineGroup,
    ToggleButton,
    ToolBar,
    ToolBarOverflowPanel,
    ToolBarPanel,
    ToolBarTray,
    ToolTip,
    ToolTipService,
    Track,
    Transform,
    Transform3D,
    Transform3DCollection,
    Transform3DGroup,
    TransformCollection,
    TransformConverter,
    TransformGroup,
    TransformedBitmap,
    TranslateTransform,
    TranslateTransform3D,
    TreeView,
    TreeViewItem,
    Trigger,
    TriggerAction,
    TriggerBase,
    TypeExtension,
    TypeTypeConverter,
    Typography,
    UIElement,
    UInt16,
    UInt16Converter,
    UInt32,
    UInt32Converter,
    UInt64,
    UInt64Converter,
    UShortIListConverter,
    Underline,
    UniformGrid,
    Uri,
    UriTypeConverter,
    UserControl,
    Validation,
    Vector,
    Vector3D,
    Vector3DAnimation,
    Vector3DAnimationBase,
    Vector3DAnimationUsingKeyFrames,
    Vector3DCollection,
    Vector3DCollectionConverter,
    Vector3DConverter,
    Vector3DKeyFrame,
    Vector3DKeyFrameCollection,
    VectorAnimation,
    VectorAnimationBase,
    VectorAnimationUsingKeyFrames,
    VectorCollection,
    VectorCollectionConverter,
    VectorConverter,
    VectorKeyFrame,
    VectorKeyFrameCollection,
    VideoDrawing,
    ViewBase,
    Viewbox,
    Viewport3D,
    Viewport3DVisual,
    VirtualizingPanel,
    VirtualizingStackPanel,
    Visual,
    Visual3D,
    VisualBrush,
    VisualTarget,
    WeakEventManager,
    WhitespaceSignificantCollectionAttribute,
    Window,
    WmpBitmapDecoder,
    WmpBitmapEncoder,
    WrapPanel,
    WriteableBitmap,
    XamlBrushSerializer,
    XamlInt32CollectionSerializer,
    XamlPathDataSerializer,
    XamlPoint3DCollectionSerializer,
    XamlPointCollectionSerializer,
    XamlReader,
    XamlStyleSerializer,
    XamlTemplateSerializer,
    XamlVector3DCollectionSerializer,
    XamlWriter,
    XmlDataProvider,
    XmlLangPropertyAttribute,
    XmlLanguage,
    XmlLanguageConverter,
    XmlNamespaceMapping,
    ZoomPercentageConverter,
    MaxElement
}

// This enum specifies the IDs we use for known CLR and DP Properties in BAML.
// The baml files contains the negative of these values.
internal enum KnownProperties : short
{
    UnknownProperty = 0,
    AccessText_Text,
    BeginStoryboard_Storyboard,
    BitmapEffectGroup_Children,
    Border_Background,
    Border_BorderBrush,
    Border_BorderThickness,
    ButtonBase_Command,
    ButtonBase_CommandParameter,
    ButtonBase_CommandTarget,
    ButtonBase_IsPressed,
    ColumnDefinition_MaxWidth,
    ColumnDefinition_MinWidth,
    ColumnDefinition_Width,
    ContentControl_Content,
    ContentControl_ContentTemplate,
    ContentControl_ContentTemplateSelector,
    ContentControl_HasContent,
    ContentElement_Focusable,
    ContentPresenter_Content,
    ContentPresenter_ContentSource,
    ContentPresenter_ContentTemplate,
    ContentPresenter_ContentTemplateSelector,
    ContentPresenter_RecognizesAccessKey,
    Control_Background,
    Control_BorderBrush,
    Control_BorderThickness,
    Control_FontFamily,
    Control_FontSize,
    Control_FontStretch,
    Control_FontStyle,
    Control_FontWeight,
    Control_Foreground,
    Control_HorizontalContentAlignment,
    Control_IsTabStop,
    Control_Padding,
    Control_TabIndex,
    Control_Template,
    Control_VerticalContentAlignment,
    DockPanel_Dock,
    DockPanel_LastChildFill,
    DocumentViewerBase_Document,
    DrawingGroup_Children,
    FlowDocumentReader_Document,
    FlowDocumentScrollViewer_Document,
    FrameworkContentElement_Style,
    FrameworkElement_FlowDirection,
    FrameworkElement_Height,
    FrameworkElement_HorizontalAlignment,
    FrameworkElement_Margin,
    FrameworkElement_MaxHeight,
    FrameworkElement_MaxWidth,
    FrameworkElement_MinHeight,
    FrameworkElement_MinWidth,
    FrameworkElement_Name,
    FrameworkElement_Style,
    FrameworkElement_VerticalAlignment,
    FrameworkElement_Width,
    GeneralTransformGroup_Children,
    GeometryGroup_Children,
    GradientBrush_GradientStops,
    Grid_Column,
    Grid_ColumnSpan,
    Grid_Row,
    Grid_RowSpan,
    GridViewColumn_Header,
    HeaderedContentControl_HasHeader,
    HeaderedContentControl_Header,
    HeaderedContentControl_HeaderTemplate,
    HeaderedContentControl_HeaderTemplateSelector,
    HeaderedItemsControl_HasHeader,
    HeaderedItemsControl_Header,
    HeaderedItemsControl_HeaderTemplate,
    HeaderedItemsControl_HeaderTemplateSelector,
    Hyperlink_NavigateUri,
    Image_Source,
    Image_Stretch,
    ItemsControl_ItemContainerStyle,
    ItemsControl_ItemContainerStyleSelector,
    ItemsControl_ItemTemplate,
    ItemsControl_ItemTemplateSelector,
    ItemsControl_ItemsPanel,
    ItemsControl_ItemsSource,
    MaterialGroup_Children,
    Model3DGroup_Children,
    Page_Content,
    Panel_Background,
    Path_Data,
    PathFigure_Segments,
    PathGeometry_Figures,
    Popup_Child,
    Popup_IsOpen,
    Popup_Placement,
    Popup_PopupAnimation,
    RowDefinition_Height,
    RowDefinition_MaxHeight,
    RowDefinition_MinHeight,
    ScrollViewer_CanContentScroll,
    ScrollViewer_HorizontalScrollBarVisibility,
    ScrollViewer_VerticalScrollBarVisibility,
    Shape_Fill,
    Shape_Stroke,
    Shape_StrokeThickness,
    TextBlock_Background,
    TextBlock_FontFamily,
    TextBlock_FontSize,
    TextBlock_FontStretch,
    TextBlock_FontStyle,
    TextBlock_FontWeight,
    TextBlock_Foreground,
    TextBlock_Text,
    TextBlock_TextDecorations,
    TextBlock_TextTrimming,
    TextBlock_TextWrapping,
    TextBox_Text,
    TextElement_Background,
    TextElement_FontFamily,
    TextElement_FontSize,
    TextElement_FontStretch,
    TextElement_FontStyle,
    TextElement_FontWeight,
    TextElement_Foreground,
    TimelineGroup_Children,
    Track_IsDirectionReversed,
    Track_Maximum,
    Track_Minimum,
    Track_Orientation,
    Track_Value,
    Track_ViewportSize,
    Transform3DGroup_Children,
    TransformGroup_Children,
    UIElement_ClipToBounds,
    UIElement_Focusable,
    UIElement_IsEnabled,
    UIElement_RenderTransform,
    UIElement_Visibility,
    Viewport3D_Children,
    MaxDependencyProperty,
    AdornedElementPlaceholder_Child,
    AdornerDecorator_Child,
    AnchoredBlock_Blocks,
    ArrayExtension_Items,
    BlockUIContainer_Child,
    Bold_Inlines,
    BooleanAnimationUsingKeyFrames_KeyFrames,
    Border_Child,
    BulletDecorator_Child,
    Button_Content,
    ButtonBase_Content,
    ByteAnimationUsingKeyFrames_KeyFrames,
    Canvas_Children,
    CharAnimationUsingKeyFrames_KeyFrames,
    CheckBox_Content,
    ColorAnimationUsingKeyFrames_KeyFrames,
    ComboBox_Items,
    ComboBoxItem_Content,
    ContextMenu_Items,
    ControlTemplate_VisualTree,
    DataTemplate_VisualTree,
    DataTrigger_Setters,
    DecimalAnimationUsingKeyFrames_KeyFrames,
    Decorator_Child,
    DockPanel_Children,
    DocumentViewer_Document,
    DoubleAnimationUsingKeyFrames_KeyFrames,
    EventTrigger_Actions,
    Expander_Content,
    Figure_Blocks,
    FixedDocument_Pages,
    FixedDocumentSequence_References,
    FixedPage_Children,
    Floater_Blocks,
    FlowDocument_Blocks,
    FlowDocumentPageViewer_Document,
    FrameworkTemplate_VisualTree,
    Grid_Children,
    GridView_Columns,
    GridViewColumnHeader_Content,
    GroupBox_Content,
    GroupItem_Content,
    HeaderedContentControl_Content,
    HeaderedItemsControl_Items,
    HierarchicalDataTemplate_VisualTree,
    Hyperlink_Inlines,
    InkCanvas_Children,
    InkPresenter_Child,
    InlineUIContainer_Child,
    InputScopeName_NameValue,
    Int16AnimationUsingKeyFrames_KeyFrames,
    Int32AnimationUsingKeyFrames_KeyFrames,
    Int64AnimationUsingKeyFrames_KeyFrames,
    Italic_Inlines,
    ItemsControl_Items,
    ItemsPanelTemplate_VisualTree,
    Label_Content,
    LinearGradientBrush_GradientStops,
    List_ListItems,
    ListBox_Items,
    ListBoxItem_Content,
    ListItem_Blocks,
    ListView_Items,
    ListViewItem_Content,
    MatrixAnimationUsingKeyFrames_KeyFrames,
    Menu_Items,
    MenuBase_Items,
    MenuItem_Items,
    ModelVisual3D_Children,
    MultiBinding_Bindings,
    MultiDataTrigger_Setters,
    MultiTrigger_Setters,
    ObjectAnimationUsingKeyFrames_KeyFrames,
    PageContent_Child,
    PageFunctionBase_Content,
    Panel_Children,
    Paragraph_Inlines,
    ParallelTimeline_Children,
    Point3DAnimationUsingKeyFrames_KeyFrames,
    PointAnimationUsingKeyFrames_KeyFrames,
    PriorityBinding_Bindings,
    QuaternionAnimationUsingKeyFrames_KeyFrames,
    RadialGradientBrush_GradientStops,
    RadioButton_Content,
    RectAnimationUsingKeyFrames_KeyFrames,
    RepeatButton_Content,
    RichTextBox_Document,
    Rotation3DAnimationUsingKeyFrames_KeyFrames,
    Run_Text,
    ScrollViewer_Content,
    Section_Blocks,
    Selector_Items,
    SingleAnimationUsingKeyFrames_KeyFrames,
    SizeAnimationUsingKeyFrames_KeyFrames,
    Span_Inlines,
    StackPanel_Children,
    StatusBar_Items,
    StatusBarItem_Content,
    Storyboard_Children,
    StringAnimationUsingKeyFrames_KeyFrames,
    Style_Setters,
    TabControl_Items,
    TabItem_Content,
    TabPanel_Children,
    Table_RowGroups,
    TableCell_Blocks,
    TableRow_Cells,
    TableRowGroup_Rows,
    TextBlock_Inlines,
    ThicknessAnimationUsingKeyFrames_KeyFrames,
    ToggleButton_Content,
    ToolBar_Items,
    ToolBarOverflowPanel_Children,
    ToolBarPanel_Children,
    ToolBarTray_ToolBars,
    ToolTip_Content,
    TreeView_Items,
    TreeViewItem_Items,
    Trigger_Setters,
    Underline_Inlines,
    UniformGrid_Children,
    UserControl_Content,
    Vector3DAnimationUsingKeyFrames_KeyFrames,
    VectorAnimationUsingKeyFrames_KeyFrames,
    Viewbox_Child,
    Viewport3DVisual_Children,
    VirtualizingPanel_Children,
    VirtualizingStackPanel_Children,
    Window_Content,
    WrapPanel_Children,
    XmlDataProvider_XmlSerializer,
    MaxProperty,
    TextBox_IsReadOnly,
    RichTextBox_IsReadOnly
}

#if !BAMLDASM
internal static partial class KnownTypes
{
    // Indicate if a collection type can accept strings.  E.g. DoubleCollection cannot
    // accept strings, because it is an ICollection<Double>.  But UIElementCollection does
    // accept strings, because it is just IList.

    internal static bool CanCollectionTypeAcceptStrings(KnownElements knownElement)
    {
        return knownElement switch
        {
            KnownElements.BitmapEffectCollection or KnownElements.DoubleCollection or KnownElements.DrawingCollection
                or KnownElements.GeneralTransformCollection or KnownElements.GeometryCollection
                or KnownElements.GradientStopCollection or KnownElements.Int32Collection
                or KnownElements.MaterialCollection or KnownElements.Model3DCollection
                or KnownElements.PathFigureCollection or KnownElements.PathSegmentCollection
                or KnownElements.Point3DCollection or KnownElements.PointCollection or KnownElements.StrokeCollection
                or KnownElements.TextDecorationCollection or KnownElements.TextEffectCollection
                or KnownElements.TimelineCollection or KnownElements.Transform3DCollection
                or KnownElements.TransformCollection or KnownElements.Vector3DCollection
                or KnownElements.VectorCollection => false,
            _ => true
        };
    }

    internal static string GetContentPropertyName(KnownElements knownElement)
    {
        string name = null;

        switch (knownElement)
        {
            case KnownElements.EventTrigger:
                name = "Actions";
                break;
            case KnownElements.MultiBinding:
            case KnownElements.PriorityBinding:
                name = "Bindings";
                break;
            case KnownElements.AnchoredBlock:
            case KnownElements.Figure:
            case KnownElements.Floater:
            case KnownElements.FlowDocument:
            case KnownElements.ListItem:
            case KnownElements.Section:
            case KnownElements.TableCell:
                name = "Blocks";
                break;
            case KnownElements.TableRow:
                name = "Cells";
                break;
            case KnownElements.AdornedElementPlaceholder:
            case KnownElements.AdornerDecorator:
            case KnownElements.BlockUIContainer:
            case KnownElements.Border:
            case KnownElements.BulletDecorator:
            case KnownElements.Decorator:
            case KnownElements.InkPresenter:
            case KnownElements.InlineUIContainer:
            case KnownElements.PageContent:
            case KnownElements.Popup:
            case KnownElements.Viewbox:
                name = "Child";
                break;
            case KnownElements.BitmapEffectGroup:
            case KnownElements.Canvas:
            case KnownElements.DockPanel:
            case KnownElements.DrawingGroup:
            case KnownElements.FixedPage:
            case KnownElements.GeneralTransformGroup:
            case KnownElements.GeometryGroup:
            case KnownElements.Grid:
            case KnownElements.InkCanvas:
            case KnownElements.MaterialGroup:
            case KnownElements.Model3DGroup:
            case KnownElements.ModelVisual3D:
            case KnownElements.Panel:
            case KnownElements.ParallelTimeline:
            case KnownElements.StackPanel:
            case KnownElements.Storyboard:
            case KnownElements.TabPanel:
            case KnownElements.TimelineGroup:
            case KnownElements.ToolBarOverflowPanel:
            case KnownElements.ToolBarPanel:
            case KnownElements.Transform3DGroup:
            case KnownElements.TransformGroup:
            case KnownElements.UniformGrid:
            case KnownElements.Viewport3D:
            case KnownElements.Viewport3DVisual:
            case KnownElements.VirtualizingPanel:
            case KnownElements.VirtualizingStackPanel:
            case KnownElements.WrapPanel:
                name = "Children";
                break;
            case KnownElements.GridView:
                name = "Columns";
                break;
            case KnownElements.Button:
            case KnownElements.ButtonBase:
            case KnownElements.CheckBox:
            case KnownElements.ComboBoxItem:
            case KnownElements.ContentControl:
            case KnownElements.Expander:
            case KnownElements.GridViewColumnHeader:
            case KnownElements.GroupBox:
            case KnownElements.GroupItem:
            case KnownElements.HeaderedContentControl:
            case KnownElements.Label:
            case KnownElements.ListBoxItem:
            case KnownElements.ListViewItem:
            case KnownElements.Page:
            case KnownElements.PageFunctionBase:
            case KnownElements.RadioButton:
            case KnownElements.RepeatButton:
            case KnownElements.ScrollViewer:
            case KnownElements.StatusBarItem:
            case KnownElements.TabItem:
            case KnownElements.ToggleButton:
            case KnownElements.ToolTip:
            case KnownElements.UserControl:
            case KnownElements.Window:
                name = "Content";
                break;
            case KnownElements.DocumentViewer:
            case KnownElements.DocumentViewerBase:
            case KnownElements.FlowDocumentPageViewer:
            case KnownElements.FlowDocumentReader:
            case KnownElements.FlowDocumentScrollViewer:
            case KnownElements.RichTextBox:
                name = "Document";
                break;
            case KnownElements.PathGeometry:
                name = "Figures";
                break;
            case KnownElements.GradientBrush:
            case KnownElements.LinearGradientBrush:
            case KnownElements.RadialGradientBrush:
                name = "GradientStops";
                break;
            case KnownElements.GridViewColumn:
                name = "Header";
                break;
            case KnownElements.Bold:
            case KnownElements.Hyperlink:
            case KnownElements.Italic:
            case KnownElements.Paragraph:
            case KnownElements.Span:
            case KnownElements.TextBlock:
            case KnownElements.Underline:
                name = "Inlines";
                break;
            case KnownElements.ArrayExtension:
            case KnownElements.ComboBox:
            case KnownElements.ContextMenu:
            case KnownElements.HeaderedItemsControl:
            case KnownElements.ItemsControl:
            case KnownElements.ListBox:
            case KnownElements.ListView:
            case KnownElements.Menu:
            case KnownElements.MenuBase:
            case KnownElements.MenuItem:
            case KnownElements.Selector:
            case KnownElements.StatusBar:
            case KnownElements.TabControl:
            case KnownElements.ToolBar:
            case KnownElements.TreeView:
            case KnownElements.TreeViewItem:
                name = "Items";
                break;
            case KnownElements.BooleanAnimationUsingKeyFrames:
            case KnownElements.ByteAnimationUsingKeyFrames:
            case KnownElements.CharAnimationUsingKeyFrames:
            case KnownElements.ColorAnimationUsingKeyFrames:
            case KnownElements.DecimalAnimationUsingKeyFrames:
            case KnownElements.DoubleAnimationUsingKeyFrames:
            case KnownElements.Int16AnimationUsingKeyFrames:
            case KnownElements.Int32AnimationUsingKeyFrames:
            case KnownElements.Int64AnimationUsingKeyFrames:
            case KnownElements.MatrixAnimationUsingKeyFrames:
            case KnownElements.ObjectAnimationUsingKeyFrames:
            case KnownElements.Point3DAnimationUsingKeyFrames:
            case KnownElements.PointAnimationUsingKeyFrames:
            case KnownElements.QuaternionAnimationUsingKeyFrames:
            case KnownElements.RectAnimationUsingKeyFrames:
            case KnownElements.Rotation3DAnimationUsingKeyFrames:
            case KnownElements.SingleAnimationUsingKeyFrames:
            case KnownElements.SizeAnimationUsingKeyFrames:
            case KnownElements.StringAnimationUsingKeyFrames:
            case KnownElements.ThicknessAnimationUsingKeyFrames:
            case KnownElements.Vector3DAnimationUsingKeyFrames:
            case KnownElements.VectorAnimationUsingKeyFrames:
                name = "KeyFrames";
                break;
            case KnownElements.List:
                name = "ListItems";
                break;
            case KnownElements.InputScopeName:
                name = "NameValue";
                break;
            case KnownElements.FixedDocument:
                name = "Pages";
                break;
            case KnownElements.FixedDocumentSequence:
                name = "References";
                break;
            case KnownElements.Table:
                name = "RowGroups";
                break;
            case KnownElements.TableRowGroup:
                name = "Rows";
                break;
            case KnownElements.PathFigure:
                name = "Segments";
                break;
            case KnownElements.DataTrigger:
            case KnownElements.MultiDataTrigger:
            case KnownElements.MultiTrigger:
            case KnownElements.Style:
            case KnownElements.Trigger:
                name = "Setters";
                break;
            case KnownElements.BeginStoryboard:
                name = "Storyboard";
                break;
            case KnownElements.AccessText:
            case KnownElements.Run:
            case KnownElements.TextBox:
                name = "Text";
                break;
            case KnownElements.ToolBarTray:
                name = "ToolBars";
                break;
            case KnownElements.ControlTemplate:
            case KnownElements.DataTemplate:
            case KnownElements.FrameworkTemplate:
            case KnownElements.HierarchicalDataTemplate:
            case KnownElements.ItemsPanelTemplate:
                name = "VisualTree";
                break;
            case KnownElements.XmlDataProvider:
                name = "XmlSerializer";
                break;
        }

        return name;
    }

    internal static short GetKnownPropertyAttributeId(KnownElements typeID, string fieldName)
    {
        switch (typeID)
        {
            case KnownElements.AccessText:
                if (string.Equals(fieldName, "Text", StringComparison.Ordinal))
                    return (short)KnownProperties.AccessText_Text;
                break;
            case KnownElements.AdornedElementPlaceholder:
                if (string.Equals(fieldName, "Child", StringComparison.Ordinal))
                    return (short)KnownProperties.AdornedElementPlaceholder_Child;
                break;
            case KnownElements.AdornerDecorator:
                if (string.Equals(fieldName, "Child", StringComparison.Ordinal))
                    return (short)KnownProperties.AdornerDecorator_Child;
                break;
            case KnownElements.AnchoredBlock:
                if (string.Equals(fieldName, "Blocks", StringComparison.Ordinal))
                    return (short)KnownProperties.AnchoredBlock_Blocks;
                break;
            case KnownElements.ArrayExtension:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.ArrayExtension_Items;
                break;
            case KnownElements.BeginStoryboard:
                if (string.Equals(fieldName, "Storyboard", StringComparison.Ordinal))
                    return (short)KnownProperties.BeginStoryboard_Storyboard;
                break;
            case KnownElements.BitmapEffectGroup:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.BitmapEffectGroup_Children;
                break;
            case KnownElements.BlockUIContainer:
                if (string.Equals(fieldName, "Child", StringComparison.Ordinal))
                    return (short)KnownProperties.BlockUIContainer_Child;
                break;
            case KnownElements.Bold:
                if (string.Equals(fieldName, "Inlines", StringComparison.Ordinal))
                    return (short)KnownProperties.Bold_Inlines;
                break;
            case KnownElements.BooleanAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.BooleanAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.Border:
                if (string.Equals(fieldName, "Background", StringComparison.Ordinal))
                    return (short)KnownProperties.Border_Background;
                if (string.Equals(fieldName, "BorderBrush", StringComparison.Ordinal))
                    return (short)KnownProperties.Border_BorderBrush;
                if (string.Equals(fieldName, "BorderThickness", StringComparison.Ordinal))
                    return (short)KnownProperties.Border_BorderThickness;
                if (string.Equals(fieldName, "Child", StringComparison.Ordinal))
                    return (short)KnownProperties.Border_Child;
                break;
            case KnownElements.BulletDecorator:
                if (string.Equals(fieldName, "Child", StringComparison.Ordinal))
                    return (short)KnownProperties.BulletDecorator_Child;
                break;
            case KnownElements.Button:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.Button_Content;
                break;
            case KnownElements.ButtonBase:
                if (string.Equals(fieldName, "Command", StringComparison.Ordinal))
                    return (short)KnownProperties.ButtonBase_Command;
                if (string.Equals(fieldName, "CommandParameter", StringComparison.Ordinal))
                    return (short)KnownProperties.ButtonBase_CommandParameter;
                if (string.Equals(fieldName, "CommandTarget", StringComparison.Ordinal))
                    return (short)KnownProperties.ButtonBase_CommandTarget;
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.ButtonBase_Content;
                if (string.Equals(fieldName, "IsPressed", StringComparison.Ordinal))
                    return (short)KnownProperties.ButtonBase_IsPressed;
                break;
            case KnownElements.ByteAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.ByteAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.Canvas:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.Canvas_Children;
                break;
            case KnownElements.CharAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.CharAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.CheckBox:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.CheckBox_Content;
                break;
            case KnownElements.ColorAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.ColorAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.ColumnDefinition:
                if (string.Equals(fieldName, "MaxWidth", StringComparison.Ordinal))
                    return (short)KnownProperties.ColumnDefinition_MaxWidth;
                if (string.Equals(fieldName, "MinWidth", StringComparison.Ordinal))
                    return (short)KnownProperties.ColumnDefinition_MinWidth;
                if (string.Equals(fieldName, "Width", StringComparison.Ordinal))
                    return (short)KnownProperties.ColumnDefinition_Width;
                break;
            case KnownElements.ComboBox:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.ComboBox_Items;
                break;
            case KnownElements.ComboBoxItem:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.ComboBoxItem_Content;
                break;
            case KnownElements.ContentControl:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.ContentControl_Content;
                if (string.Equals(fieldName, "ContentTemplate", StringComparison.Ordinal))
                    return (short)KnownProperties.ContentControl_ContentTemplate;
                if (string.Equals(fieldName, "ContentTemplateSelector", StringComparison.Ordinal))
                    return (short)KnownProperties.ContentControl_ContentTemplateSelector;
                if (string.Equals(fieldName, "HasContent", StringComparison.Ordinal))
                    return (short)KnownProperties.ContentControl_HasContent;
                break;
            case KnownElements.ContentElement:
                if (string.Equals(fieldName, "Focusable", StringComparison.Ordinal))
                    return (short)KnownProperties.ContentElement_Focusable;
                break;
            case KnownElements.ContentPresenter:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.ContentPresenter_Content;
                if (string.Equals(fieldName, "ContentSource", StringComparison.Ordinal))
                    return (short)KnownProperties.ContentPresenter_ContentSource;
                if (string.Equals(fieldName, "ContentTemplate", StringComparison.Ordinal))
                    return (short)KnownProperties.ContentPresenter_ContentTemplate;
                if (string.Equals(fieldName, "ContentTemplateSelector", StringComparison.Ordinal))
                    return (short)KnownProperties.ContentPresenter_ContentTemplateSelector;
                if (string.Equals(fieldName, "RecognizesAccessKey", StringComparison.Ordinal))
                    return (short)KnownProperties.ContentPresenter_RecognizesAccessKey;
                break;
            case KnownElements.ContextMenu:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.ContextMenu_Items;
                break;
            case KnownElements.Control:
                if (string.Equals(fieldName, "Background", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_Background;
                if (string.Equals(fieldName, "BorderBrush", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_BorderBrush;
                if (string.Equals(fieldName, "BorderThickness", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_BorderThickness;
                if (string.Equals(fieldName, "FontFamily", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_FontFamily;
                if (string.Equals(fieldName, "FontSize", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_FontSize;
                if (string.Equals(fieldName, "FontStretch", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_FontStretch;
                if (string.Equals(fieldName, "FontStyle", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_FontStyle;
                if (string.Equals(fieldName, "FontWeight", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_FontWeight;
                if (string.Equals(fieldName, "Foreground", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_Foreground;
                if (string.Equals(fieldName, "HorizontalContentAlignment", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_HorizontalContentAlignment;
                if (string.Equals(fieldName, "IsTabStop", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_IsTabStop;
                if (string.Equals(fieldName, "Padding", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_Padding;
                if (string.Equals(fieldName, "TabIndex", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_TabIndex;
                if (string.Equals(fieldName, "Template", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_Template;
                if (string.Equals(fieldName, "VerticalContentAlignment", StringComparison.Ordinal))
                    return (short)KnownProperties.Control_VerticalContentAlignment;
                break;
            case KnownElements.ControlTemplate:
                if (string.Equals(fieldName, "VisualTree", StringComparison.Ordinal))
                    return (short)KnownProperties.ControlTemplate_VisualTree;
                break;
            case KnownElements.DataTemplate:
                if (string.Equals(fieldName, "VisualTree", StringComparison.Ordinal))
                    return (short)KnownProperties.DataTemplate_VisualTree;
                break;
            case KnownElements.DataTrigger:
                if (string.Equals(fieldName, "Setters", StringComparison.Ordinal))
                    return (short)KnownProperties.DataTrigger_Setters;
                break;
            case KnownElements.DecimalAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.DecimalAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.Decorator:
                if (string.Equals(fieldName, "Child", StringComparison.Ordinal))
                    return (short)KnownProperties.Decorator_Child;
                break;
            case KnownElements.DockPanel:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.DockPanel_Children;
                if (string.Equals(fieldName, "Dock", StringComparison.Ordinal))
                    return (short)KnownProperties.DockPanel_Dock;
                if (string.Equals(fieldName, "LastChildFill", StringComparison.Ordinal))
                    return (short)KnownProperties.DockPanel_LastChildFill;
                break;
            case KnownElements.DocumentViewer:
                if (string.Equals(fieldName, "Document", StringComparison.Ordinal))
                    return (short)KnownProperties.DocumentViewer_Document;
                break;
            case KnownElements.DocumentViewerBase:
                if (string.Equals(fieldName, "Document", StringComparison.Ordinal))
                    return (short)KnownProperties.DocumentViewerBase_Document;
                break;
            case KnownElements.DoubleAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.DoubleAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.DrawingGroup:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.DrawingGroup_Children;
                break;
            case KnownElements.EventTrigger:
                if (string.Equals(fieldName, "Actions", StringComparison.Ordinal))
                    return (short)KnownProperties.EventTrigger_Actions;
                break;
            case KnownElements.Expander:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.Expander_Content;
                break;
            case KnownElements.Figure:
                if (string.Equals(fieldName, "Blocks", StringComparison.Ordinal))
                    return (short)KnownProperties.Figure_Blocks;
                break;
            case KnownElements.FixedDocument:
                if (string.Equals(fieldName, "Pages", StringComparison.Ordinal))
                    return (short)KnownProperties.FixedDocument_Pages;
                break;
            case KnownElements.FixedDocumentSequence:
                if (string.Equals(fieldName, "References", StringComparison.Ordinal))
                    return (short)KnownProperties.FixedDocumentSequence_References;
                break;
            case KnownElements.FixedPage:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.FixedPage_Children;
                break;
            case KnownElements.Floater:
                if (string.Equals(fieldName, "Blocks", StringComparison.Ordinal))
                    return (short)KnownProperties.Floater_Blocks;
                break;
            case KnownElements.FlowDocument:
                if (string.Equals(fieldName, "Blocks", StringComparison.Ordinal))
                    return (short)KnownProperties.FlowDocument_Blocks;
                break;
            case KnownElements.FlowDocumentPageViewer:
                if (string.Equals(fieldName, "Document", StringComparison.Ordinal))
                    return (short)KnownProperties.FlowDocumentPageViewer_Document;
                break;
            case KnownElements.FlowDocumentReader:
                if (string.Equals(fieldName, "Document", StringComparison.Ordinal))
                    return (short)KnownProperties.FlowDocumentReader_Document;
                break;
            case KnownElements.FlowDocumentScrollViewer:
                if (string.Equals(fieldName, "Document", StringComparison.Ordinal))
                    return (short)KnownProperties.FlowDocumentScrollViewer_Document;
                break;
            case KnownElements.FrameworkContentElement:
                if (string.Equals(fieldName, "Style", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkContentElement_Style;
                break;
            case KnownElements.FrameworkElement:
                if (string.Equals(fieldName, "FlowDirection", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkElement_FlowDirection;
                if (string.Equals(fieldName, "Height", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkElement_Height;
                if (string.Equals(fieldName, "HorizontalAlignment", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkElement_HorizontalAlignment;
                if (string.Equals(fieldName, "Margin", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkElement_Margin;
                if (string.Equals(fieldName, "MaxHeight", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkElement_MaxHeight;
                if (string.Equals(fieldName, "MaxWidth", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkElement_MaxWidth;
                if (string.Equals(fieldName, "MinHeight", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkElement_MinHeight;
                if (string.Equals(fieldName, "MinWidth", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkElement_MinWidth;
                if (string.Equals(fieldName, "Name", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkElement_Name;
                if (string.Equals(fieldName, "Style", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkElement_Style;
                if (string.Equals(fieldName, "VerticalAlignment", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkElement_VerticalAlignment;
                if (string.Equals(fieldName, "Width", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkElement_Width;
                break;
            case KnownElements.FrameworkTemplate:
                if (string.Equals(fieldName, "VisualTree", StringComparison.Ordinal))
                    return (short)KnownProperties.FrameworkTemplate_VisualTree;
                break;
            case KnownElements.GeneralTransformGroup:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.GeneralTransformGroup_Children;
                break;
            case KnownElements.GeometryGroup:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.GeometryGroup_Children;
                break;
            case KnownElements.GradientBrush:
                if (string.Equals(fieldName, "GradientStops", StringComparison.Ordinal))
                    return (short)KnownProperties.GradientBrush_GradientStops;
                break;
            case KnownElements.Grid:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.Grid_Children;
                if (string.Equals(fieldName, "Column", StringComparison.Ordinal))
                    return (short)KnownProperties.Grid_Column;
                if (string.Equals(fieldName, "ColumnSpan", StringComparison.Ordinal))
                    return (short)KnownProperties.Grid_ColumnSpan;
                if (string.Equals(fieldName, "Row", StringComparison.Ordinal))
                    return (short)KnownProperties.Grid_Row;
                if (string.Equals(fieldName, "RowSpan", StringComparison.Ordinal))
                    return (short)KnownProperties.Grid_RowSpan;
                break;
            case KnownElements.GridView:
                if (string.Equals(fieldName, "Columns", StringComparison.Ordinal))
                    return (short)KnownProperties.GridView_Columns;
                break;
            case KnownElements.GridViewColumn:
                if (string.Equals(fieldName, "Header", StringComparison.Ordinal))
                    return (short)KnownProperties.GridViewColumn_Header;
                break;
            case KnownElements.GridViewColumnHeader:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.GridViewColumnHeader_Content;
                break;
            case KnownElements.GroupBox:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.GroupBox_Content;
                break;
            case KnownElements.GroupItem:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.GroupItem_Content;
                break;
            case KnownElements.HeaderedContentControl:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.HeaderedContentControl_Content;
                if (string.Equals(fieldName, "HasHeader", StringComparison.Ordinal))
                    return (short)KnownProperties.HeaderedContentControl_HasHeader;
                if (string.Equals(fieldName, "Header", StringComparison.Ordinal))
                    return (short)KnownProperties.HeaderedContentControl_Header;
                if (string.Equals(fieldName, "HeaderTemplate", StringComparison.Ordinal))
                    return (short)KnownProperties.HeaderedContentControl_HeaderTemplate;
                if (string.Equals(fieldName, "HeaderTemplateSelector", StringComparison.Ordinal))
                    return (short)KnownProperties.HeaderedContentControl_HeaderTemplateSelector;
                break;
            case KnownElements.HeaderedItemsControl:
                if (string.Equals(fieldName, "HasHeader", StringComparison.Ordinal))
                    return (short)KnownProperties.HeaderedItemsControl_HasHeader;
                if (string.Equals(fieldName, "Header", StringComparison.Ordinal))
                    return (short)KnownProperties.HeaderedItemsControl_Header;
                if (string.Equals(fieldName, "HeaderTemplate", StringComparison.Ordinal))
                    return (short)KnownProperties.HeaderedItemsControl_HeaderTemplate;
                if (string.Equals(fieldName, "HeaderTemplateSelector", StringComparison.Ordinal))
                    return (short)KnownProperties.HeaderedItemsControl_HeaderTemplateSelector;
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.HeaderedItemsControl_Items;
                break;
            case KnownElements.HierarchicalDataTemplate:
                if (string.Equals(fieldName, "VisualTree", StringComparison.Ordinal))
                    return (short)KnownProperties.HierarchicalDataTemplate_VisualTree;
                break;
            case KnownElements.Hyperlink:
                if (string.Equals(fieldName, "Inlines", StringComparison.Ordinal))
                    return (short)KnownProperties.Hyperlink_Inlines;
                if (string.Equals(fieldName, "NavigateUri", StringComparison.Ordinal))
                    return (short)KnownProperties.Hyperlink_NavigateUri;
                break;
            case KnownElements.Image:
                if (string.Equals(fieldName, "Source", StringComparison.Ordinal))
                    return (short)KnownProperties.Image_Source;
                if (string.Equals(fieldName, "Stretch", StringComparison.Ordinal))
                    return (short)KnownProperties.Image_Stretch;
                break;
            case KnownElements.InkCanvas:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.InkCanvas_Children;
                break;
            case KnownElements.InkPresenter:
                if (string.Equals(fieldName, "Child", StringComparison.Ordinal))
                    return (short)KnownProperties.InkPresenter_Child;
                break;
            case KnownElements.InlineUIContainer:
                if (string.Equals(fieldName, "Child", StringComparison.Ordinal))
                    return (short)KnownProperties.InlineUIContainer_Child;
                break;
            case KnownElements.InputScopeName:
                if (string.Equals(fieldName, "NameValue", StringComparison.Ordinal))
                    return (short)KnownProperties.InputScopeName_NameValue;
                break;
            case KnownElements.Int16AnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.Int16AnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.Int32AnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.Int32AnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.Int64AnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.Int64AnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.Italic:
                if (string.Equals(fieldName, "Inlines", StringComparison.Ordinal))
                    return (short)KnownProperties.Italic_Inlines;
                break;
            case KnownElements.ItemsControl:
                if (string.Equals(fieldName, "ItemContainerStyle", StringComparison.Ordinal))
                    return (short)KnownProperties.ItemsControl_ItemContainerStyle;
                if (string.Equals(fieldName, "ItemContainerStyleSelector", StringComparison.Ordinal))
                    return (short)KnownProperties.ItemsControl_ItemContainerStyleSelector;
                if (string.Equals(fieldName, "ItemTemplate", StringComparison.Ordinal))
                    return (short)KnownProperties.ItemsControl_ItemTemplate;
                if (string.Equals(fieldName, "ItemTemplateSelector", StringComparison.Ordinal))
                    return (short)KnownProperties.ItemsControl_ItemTemplateSelector;
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.ItemsControl_Items;
                if (string.Equals(fieldName, "ItemsPanel", StringComparison.Ordinal))
                    return (short)KnownProperties.ItemsControl_ItemsPanel;
                if (string.Equals(fieldName, "ItemsSource", StringComparison.Ordinal))
                    return (short)KnownProperties.ItemsControl_ItemsSource;
                break;
            case KnownElements.ItemsPanelTemplate:
                if (string.Equals(fieldName, "VisualTree", StringComparison.Ordinal))
                    return (short)KnownProperties.ItemsPanelTemplate_VisualTree;
                break;
            case KnownElements.Label:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.Label_Content;
                break;
            case KnownElements.LinearGradientBrush:
                if (string.Equals(fieldName, "GradientStops", StringComparison.Ordinal))
                    return (short)KnownProperties.LinearGradientBrush_GradientStops;
                break;
            case KnownElements.List:
                if (string.Equals(fieldName, "ListItems", StringComparison.Ordinal))
                    return (short)KnownProperties.List_ListItems;
                break;
            case KnownElements.ListBox:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.ListBox_Items;
                break;
            case KnownElements.ListBoxItem:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.ListBoxItem_Content;
                break;
            case KnownElements.ListItem:
                if (string.Equals(fieldName, "Blocks", StringComparison.Ordinal))
                    return (short)KnownProperties.ListItem_Blocks;
                break;
            case KnownElements.ListView:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.ListView_Items;
                break;
            case KnownElements.ListViewItem:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.ListViewItem_Content;
                break;
            case KnownElements.MaterialGroup:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.MaterialGroup_Children;
                break;
            case KnownElements.MatrixAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.MatrixAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.Menu:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.Menu_Items;
                break;
            case KnownElements.MenuBase:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.MenuBase_Items;
                break;
            case KnownElements.MenuItem:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.MenuItem_Items;
                break;
            case KnownElements.Model3DGroup:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.Model3DGroup_Children;
                break;
            case KnownElements.ModelVisual3D:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.ModelVisual3D_Children;
                break;
            case KnownElements.MultiBinding:
                if (string.Equals(fieldName, "Bindings", StringComparison.Ordinal))
                    return (short)KnownProperties.MultiBinding_Bindings;
                break;
            case KnownElements.MultiDataTrigger:
                if (string.Equals(fieldName, "Setters", StringComparison.Ordinal))
                    return (short)KnownProperties.MultiDataTrigger_Setters;
                break;
            case KnownElements.MultiTrigger:
                if (string.Equals(fieldName, "Setters", StringComparison.Ordinal))
                    return (short)KnownProperties.MultiTrigger_Setters;
                break;
            case KnownElements.ObjectAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.ObjectAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.Page:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.Page_Content;
                break;
            case KnownElements.PageContent:
                if (string.Equals(fieldName, "Child", StringComparison.Ordinal))
                    return (short)KnownProperties.PageContent_Child;
                break;
            case KnownElements.PageFunctionBase:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.PageFunctionBase_Content;
                break;
            case KnownElements.Panel:
                if (string.Equals(fieldName, "Background", StringComparison.Ordinal))
                    return (short)KnownProperties.Panel_Background;
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.Panel_Children;
                break;
            case KnownElements.Paragraph:
                if (string.Equals(fieldName, "Inlines", StringComparison.Ordinal))
                    return (short)KnownProperties.Paragraph_Inlines;
                break;
            case KnownElements.ParallelTimeline:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.ParallelTimeline_Children;
                break;
            case KnownElements.Path:
                if (string.Equals(fieldName, "Data", StringComparison.Ordinal))
                    return (short)KnownProperties.Path_Data;
                break;
            case KnownElements.PathFigure:
                if (string.Equals(fieldName, "Segments", StringComparison.Ordinal))
                    return (short)KnownProperties.PathFigure_Segments;
                break;
            case KnownElements.PathGeometry:
                if (string.Equals(fieldName, "Figures", StringComparison.Ordinal))
                    return (short)KnownProperties.PathGeometry_Figures;
                break;
            case KnownElements.Point3DAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.Point3DAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.PointAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.PointAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.Popup:
                if (string.Equals(fieldName, "Child", StringComparison.Ordinal))
                    return (short)KnownProperties.Popup_Child;
                if (string.Equals(fieldName, "IsOpen", StringComparison.Ordinal))
                    return (short)KnownProperties.Popup_IsOpen;
                if (string.Equals(fieldName, "Placement", StringComparison.Ordinal))
                    return (short)KnownProperties.Popup_Placement;
                if (string.Equals(fieldName, "PopupAnimation", StringComparison.Ordinal))
                    return (short)KnownProperties.Popup_PopupAnimation;
                break;
            case KnownElements.PriorityBinding:
                if (string.Equals(fieldName, "Bindings", StringComparison.Ordinal))
                    return (short)KnownProperties.PriorityBinding_Bindings;
                break;
            case KnownElements.QuaternionAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.QuaternionAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.RadialGradientBrush:
                if (string.Equals(fieldName, "GradientStops", StringComparison.Ordinal))
                    return (short)KnownProperties.RadialGradientBrush_GradientStops;
                break;
            case KnownElements.RadioButton:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.RadioButton_Content;
                break;
            case KnownElements.RectAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.RectAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.RepeatButton:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.RepeatButton_Content;
                break;
            case KnownElements.RichTextBox:
                if (string.Equals(fieldName, "Document", StringComparison.Ordinal))
                    return (short)KnownProperties.RichTextBox_Document;
                if (string.Equals(fieldName, "IsReadOnly", StringComparison.Ordinal))
                    return (short)KnownProperties.RichTextBox_IsReadOnly;
                break;
            case KnownElements.Rotation3DAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.Rotation3DAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.RowDefinition:
                if (string.Equals(fieldName, "Height", StringComparison.Ordinal))
                    return (short)KnownProperties.RowDefinition_Height;
                if (string.Equals(fieldName, "MaxHeight", StringComparison.Ordinal))
                    return (short)KnownProperties.RowDefinition_MaxHeight;
                if (string.Equals(fieldName, "MinHeight", StringComparison.Ordinal))
                    return (short)KnownProperties.RowDefinition_MinHeight;
                break;
            case KnownElements.Run:
                if (string.Equals(fieldName, "Text", StringComparison.Ordinal))
                    return (short)KnownProperties.Run_Text;
                break;
            case KnownElements.ScrollViewer:
                if (string.Equals(fieldName, "CanContentScroll", StringComparison.Ordinal))
                    return (short)KnownProperties.ScrollViewer_CanContentScroll;
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.ScrollViewer_Content;
                if (string.Equals(fieldName, "HorizontalScrollBarVisibility", StringComparison.Ordinal))
                    return (short)KnownProperties.ScrollViewer_HorizontalScrollBarVisibility;
                if (string.Equals(fieldName, "VerticalScrollBarVisibility", StringComparison.Ordinal))
                    return (short)KnownProperties.ScrollViewer_VerticalScrollBarVisibility;
                break;
            case KnownElements.Section:
                if (string.Equals(fieldName, "Blocks", StringComparison.Ordinal))
                    return (short)KnownProperties.Section_Blocks;
                break;
            case KnownElements.Selector:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.Selector_Items;
                break;
            case KnownElements.Shape:
                if (string.Equals(fieldName, "Fill", StringComparison.Ordinal))
                    return (short)KnownProperties.Shape_Fill;
                if (string.Equals(fieldName, "Stroke", StringComparison.Ordinal))
                    return (short)KnownProperties.Shape_Stroke;
                if (string.Equals(fieldName, "StrokeThickness", StringComparison.Ordinal))
                    return (short)KnownProperties.Shape_StrokeThickness;
                break;
            case KnownElements.SingleAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.SingleAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.SizeAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.SizeAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.Span:
                if (string.Equals(fieldName, "Inlines", StringComparison.Ordinal))
                    return (short)KnownProperties.Span_Inlines;
                break;
            case KnownElements.StackPanel:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.StackPanel_Children;
                break;
            case KnownElements.StatusBar:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.StatusBar_Items;
                break;
            case KnownElements.StatusBarItem:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.StatusBarItem_Content;
                break;
            case KnownElements.Storyboard:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.Storyboard_Children;
                break;
            case KnownElements.StringAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.StringAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.Style:
                if (string.Equals(fieldName, "Setters", StringComparison.Ordinal))
                    return (short)KnownProperties.Style_Setters;
                break;
            case KnownElements.TabControl:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.TabControl_Items;
                break;
            case KnownElements.TabItem:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.TabItem_Content;
                break;
            case KnownElements.TabPanel:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.TabPanel_Children;
                break;
            case KnownElements.Table:
                if (string.Equals(fieldName, "RowGroups", StringComparison.Ordinal))
                    return (short)KnownProperties.Table_RowGroups;
                break;
            case KnownElements.TableCell:
                if (string.Equals(fieldName, "Blocks", StringComparison.Ordinal))
                    return (short)KnownProperties.TableCell_Blocks;
                break;
            case KnownElements.TableRow:
                if (string.Equals(fieldName, "Cells", StringComparison.Ordinal))
                    return (short)KnownProperties.TableRow_Cells;
                break;
            case KnownElements.TableRowGroup:
                if (string.Equals(fieldName, "Rows", StringComparison.Ordinal))
                    return (short)KnownProperties.TableRowGroup_Rows;
                break;
            case KnownElements.TextBlock:
                if (string.Equals(fieldName, "Background", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBlock_Background;
                if (string.Equals(fieldName, "FontFamily", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBlock_FontFamily;
                if (string.Equals(fieldName, "FontSize", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBlock_FontSize;
                if (string.Equals(fieldName, "FontStretch", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBlock_FontStretch;
                if (string.Equals(fieldName, "FontStyle", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBlock_FontStyle;
                if (string.Equals(fieldName, "FontWeight", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBlock_FontWeight;
                if (string.Equals(fieldName, "Foreground", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBlock_Foreground;
                if (string.Equals(fieldName, "Inlines", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBlock_Inlines;
                if (string.Equals(fieldName, "Text", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBlock_Text;
                if (string.Equals(fieldName, "TextDecorations", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBlock_TextDecorations;
                if (string.Equals(fieldName, "TextTrimming", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBlock_TextTrimming;
                if (string.Equals(fieldName, "TextWrapping", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBlock_TextWrapping;
                break;
            case KnownElements.TextBox:
                if (string.Equals(fieldName, "Text", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBox_Text;
                if (string.Equals(fieldName, "IsReadOnly", StringComparison.Ordinal))
                    return (short)KnownProperties.TextBox_IsReadOnly;
                break;
            case KnownElements.TextElement:
                if (string.Equals(fieldName, "Background", StringComparison.Ordinal))
                    return (short)KnownProperties.TextElement_Background;
                if (string.Equals(fieldName, "FontFamily", StringComparison.Ordinal))
                    return (short)KnownProperties.TextElement_FontFamily;
                if (string.Equals(fieldName, "FontSize", StringComparison.Ordinal))
                    return (short)KnownProperties.TextElement_FontSize;
                if (string.Equals(fieldName, "FontStretch", StringComparison.Ordinal))
                    return (short)KnownProperties.TextElement_FontStretch;
                if (string.Equals(fieldName, "FontStyle", StringComparison.Ordinal))
                    return (short)KnownProperties.TextElement_FontStyle;
                if (string.Equals(fieldName, "FontWeight", StringComparison.Ordinal))
                    return (short)KnownProperties.TextElement_FontWeight;
                if (string.Equals(fieldName, "Foreground", StringComparison.Ordinal))
                    return (short)KnownProperties.TextElement_Foreground;
                break;
            case KnownElements.ThicknessAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.ThicknessAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.TimelineGroup:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.TimelineGroup_Children;
                break;
            case KnownElements.ToggleButton:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.ToggleButton_Content;
                break;
            case KnownElements.ToolBar:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.ToolBar_Items;
                break;
            case KnownElements.ToolBarOverflowPanel:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.ToolBarOverflowPanel_Children;
                break;
            case KnownElements.ToolBarPanel:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.ToolBarPanel_Children;
                break;
            case KnownElements.ToolBarTray:
                if (string.Equals(fieldName, "ToolBars", StringComparison.Ordinal))
                    return (short)KnownProperties.ToolBarTray_ToolBars;
                break;
            case KnownElements.ToolTip:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.ToolTip_Content;
                break;
            case KnownElements.Track:
                if (string.Equals(fieldName, "IsDirectionReversed", StringComparison.Ordinal))
                    return (short)KnownProperties.Track_IsDirectionReversed;
                if (string.Equals(fieldName, "Maximum", StringComparison.Ordinal))
                    return (short)KnownProperties.Track_Maximum;
                if (string.Equals(fieldName, "Minimum", StringComparison.Ordinal))
                    return (short)KnownProperties.Track_Minimum;
                if (string.Equals(fieldName, "Orientation", StringComparison.Ordinal))
                    return (short)KnownProperties.Track_Orientation;
                if (string.Equals(fieldName, "Value", StringComparison.Ordinal))
                    return (short)KnownProperties.Track_Value;
                if (string.Equals(fieldName, "ViewportSize", StringComparison.Ordinal))
                    return (short)KnownProperties.Track_ViewportSize;
                break;
            case KnownElements.Transform3DGroup:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.Transform3DGroup_Children;
                break;
            case KnownElements.TransformGroup:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.TransformGroup_Children;
                break;
            case KnownElements.TreeView:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.TreeView_Items;
                break;
            case KnownElements.TreeViewItem:
                if (string.Equals(fieldName, "Items", StringComparison.Ordinal))
                    return (short)KnownProperties.TreeViewItem_Items;
                break;
            case KnownElements.Trigger:
                if (string.Equals(fieldName, "Setters", StringComparison.Ordinal))
                    return (short)KnownProperties.Trigger_Setters;
                break;
            case KnownElements.UIElement:
                if (string.Equals(fieldName, "ClipToBounds", StringComparison.Ordinal))
                    return (short)KnownProperties.UIElement_ClipToBounds;
                if (string.Equals(fieldName, "Focusable", StringComparison.Ordinal))
                    return (short)KnownProperties.UIElement_Focusable;
                if (string.Equals(fieldName, "IsEnabled", StringComparison.Ordinal))
                    return (short)KnownProperties.UIElement_IsEnabled;
                if (string.Equals(fieldName, "RenderTransform", StringComparison.Ordinal))
                    return (short)KnownProperties.UIElement_RenderTransform;
                if (string.Equals(fieldName, "Visibility", StringComparison.Ordinal))
                    return (short)KnownProperties.UIElement_Visibility;
                break;
            case KnownElements.Underline:
                if (string.Equals(fieldName, "Inlines", StringComparison.Ordinal))
                    return (short)KnownProperties.Underline_Inlines;
                break;
            case KnownElements.UniformGrid:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.UniformGrid_Children;
                break;
            case KnownElements.UserControl:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.UserControl_Content;
                break;
            case KnownElements.Vector3DAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.Vector3DAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.VectorAnimationUsingKeyFrames:
                if (string.Equals(fieldName, "KeyFrames", StringComparison.Ordinal))
                    return (short)KnownProperties.VectorAnimationUsingKeyFrames_KeyFrames;
                break;
            case KnownElements.Viewbox:
                if (string.Equals(fieldName, "Child", StringComparison.Ordinal))
                    return (short)KnownProperties.Viewbox_Child;
                break;
            case KnownElements.Viewport3D:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.Viewport3D_Children;
                break;
            case KnownElements.Viewport3DVisual:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.Viewport3DVisual_Children;
                break;
            case KnownElements.VirtualizingPanel:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.VirtualizingPanel_Children;
                break;
            case KnownElements.VirtualizingStackPanel:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.VirtualizingStackPanel_Children;
                break;
            case KnownElements.Window:
                if (string.Equals(fieldName, "Content", StringComparison.Ordinal))
                    return (short)KnownProperties.Window_Content;
                break;
            case KnownElements.WrapPanel:
                if (string.Equals(fieldName, "Children", StringComparison.Ordinal))
                    return (short)KnownProperties.WrapPanel_Children;
                break;
            case KnownElements.XmlDataProvider:
                if (string.Equals(fieldName, "XmlSerializer", StringComparison.Ordinal))
                    return (short)KnownProperties.XmlDataProvider_XmlSerializer;
                break;
        }

        return 0;
    }

    private static bool IsStandardLengthProp(string propName)
    {
        return string.Equals(propName, "Width", StringComparison.Ordinal) ||
               string.Equals(propName, "MinWidth", StringComparison.Ordinal) ||
               string.Equals(propName, "MaxWidth", StringComparison.Ordinal) ||
               string.Equals(propName, "Height", StringComparison.Ordinal) ||
               string.Equals(propName, "MinHeight", StringComparison.Ordinal) ||
               string.Equals(propName, "MaxHeight", StringComparison.Ordinal);
    }

    // Look for a converter type that is associated with a known type.
    // Return KnownElements.UnknownElements if not found.
    internal static KnownElements GetKnownTypeConverterId(KnownElements knownElement)
    {
        var converterId = KnownElements.UnknownElement;
        switch (knownElement)
        {
            case KnownElements.ComponentResourceKey: converterId = KnownElements.ComponentResourceKeyConverter; break;
            case KnownElements.CornerRadius: converterId = KnownElements.CornerRadiusConverter; break;
            case KnownElements.BindingExpressionBase: converterId = KnownElements.ExpressionConverter; break;
            case KnownElements.BindingExpression: converterId = KnownElements.ExpressionConverter; break;
            case KnownElements.MultiBindingExpression: converterId = KnownElements.ExpressionConverter; break;
            case KnownElements.PriorityBindingExpression: converterId = KnownElements.ExpressionConverter; break;
            case KnownElements.TemplateKey: converterId = KnownElements.TemplateKeyConverter; break;
            case KnownElements.DataTemplateKey: converterId = KnownElements.TemplateKeyConverter; break;
            case KnownElements.DynamicResourceExtension:
                converterId = KnownElements.DynamicResourceExtensionConverter; break;
            case KnownElements.FigureLength: converterId = KnownElements.FigureLengthConverter; break;
            case KnownElements.GridLength: converterId = KnownElements.GridLengthConverter; break;
            case KnownElements.PropertyPath: converterId = KnownElements.PropertyPathConverter; break;
            case KnownElements.TemplateBindingExpression:
                converterId = KnownElements.TemplateBindingExpressionConverter; break;
            case KnownElements.TemplateBindingExtension:
                converterId = KnownElements.TemplateBindingExtensionConverter; break;
            case KnownElements.Thickness: converterId = KnownElements.ThicknessConverter; break;
            case KnownElements.Duration: converterId = KnownElements.DurationConverter; break;
            case KnownElements.FontStyle: converterId = KnownElements.FontStyleConverter; break;
            case KnownElements.FontStretch: converterId = KnownElements.FontStretchConverter; break;
            case KnownElements.FontWeight: converterId = KnownElements.FontWeightConverter; break;
            case KnownElements.RoutedEvent: converterId = KnownElements.RoutedEventConverter; break;
            case KnownElements.TextDecorationCollection:
                converterId = KnownElements.TextDecorationCollectionConverter; break;
            case KnownElements.StrokeCollection: converterId = KnownElements.StrokeCollectionConverter; break;
            case KnownElements.ICommand: converterId = KnownElements.CommandConverter; break;
            case KnownElements.KeyGesture: converterId = KnownElements.KeyGestureConverter; break;
            case KnownElements.MouseGesture: converterId = KnownElements.MouseGestureConverter; break;
            case KnownElements.RoutedCommand: converterId = KnownElements.CommandConverter; break;
            case KnownElements.RoutedUICommand: converterId = KnownElements.CommandConverter; break;
            case KnownElements.Cursor: converterId = KnownElements.CursorConverter; break;
            case KnownElements.InputScope: converterId = KnownElements.InputScopeConverter; break;
            case KnownElements.InputScopeName: converterId = KnownElements.InputScopeNameConverter; break;
            case KnownElements.KeySpline: converterId = KnownElements.KeySplineConverter; break;
            case KnownElements.KeyTime: converterId = KnownElements.KeyTimeConverter; break;
            case KnownElements.RepeatBehavior: converterId = KnownElements.RepeatBehaviorConverter; break;
            case KnownElements.Brush: converterId = KnownElements.BrushConverter; break;
            case KnownElements.Color: converterId = KnownElements.ColorConverter; break;
            case KnownElements.Geometry: converterId = KnownElements.GeometryConverter; break;
            case KnownElements.CombinedGeometry: converterId = KnownElements.GeometryConverter; break;
            case KnownElements.TileBrush: converterId = KnownElements.BrushConverter; break;
            case KnownElements.DrawingBrush: converterId = KnownElements.BrushConverter; break;
            case KnownElements.ImageSource: converterId = KnownElements.ImageSourceConverter; break;
            case KnownElements.DrawingImage: converterId = KnownElements.ImageSourceConverter; break;
            case KnownElements.EllipseGeometry: converterId = KnownElements.GeometryConverter; break;
            case KnownElements.FontFamily: converterId = KnownElements.FontFamilyConverter; break;
            case KnownElements.DoubleCollection: converterId = KnownElements.DoubleCollectionConverter; break;
            case KnownElements.GeometryGroup: converterId = KnownElements.GeometryConverter; break;
            case KnownElements.GradientBrush: converterId = KnownElements.BrushConverter; break;
            case KnownElements.ImageBrush: converterId = KnownElements.BrushConverter; break;
            case KnownElements.Int32Collection: converterId = KnownElements.Int32CollectionConverter; break;
            case KnownElements.LinearGradientBrush: converterId = KnownElements.BrushConverter; break;
            case KnownElements.LineGeometry: converterId = KnownElements.GeometryConverter; break;
            case KnownElements.Transform: converterId = KnownElements.TransformConverter; break;
            case KnownElements.MatrixTransform: converterId = KnownElements.TransformConverter; break;
            case KnownElements.PathFigureCollection: converterId = KnownElements.PathFigureCollectionConverter; break;
            case KnownElements.PathGeometry: converterId = KnownElements.GeometryConverter; break;
            case KnownElements.PointCollection: converterId = KnownElements.PointCollectionConverter; break;
            case KnownElements.RadialGradientBrush: converterId = KnownElements.BrushConverter; break;
            case KnownElements.RectangleGeometry: converterId = KnownElements.GeometryConverter; break;
            case KnownElements.RotateTransform: converterId = KnownElements.TransformConverter; break;
            case KnownElements.ScaleTransform: converterId = KnownElements.TransformConverter; break;
            case KnownElements.SkewTransform: converterId = KnownElements.TransformConverter; break;
            case KnownElements.SolidColorBrush: converterId = KnownElements.BrushConverter; break;
            case KnownElements.StreamGeometry: converterId = KnownElements.GeometryConverter; break;
            case KnownElements.TransformGroup: converterId = KnownElements.TransformConverter; break;
            case KnownElements.TranslateTransform: converterId = KnownElements.TransformConverter; break;
            case KnownElements.VectorCollection: converterId = KnownElements.VectorCollectionConverter; break;
            case KnownElements.VisualBrush: converterId = KnownElements.BrushConverter; break;
            case KnownElements.BitmapSource: converterId = KnownElements.ImageSourceConverter; break;
            case KnownElements.BitmapFrame: converterId = KnownElements.ImageSourceConverter; break;
            case KnownElements.BitmapImage: converterId = KnownElements.ImageSourceConverter; break;
            case KnownElements.CachedBitmap: converterId = KnownElements.ImageSourceConverter; break;
            case KnownElements.ColorConvertedBitmap: converterId = KnownElements.ImageSourceConverter; break;
            case KnownElements.CroppedBitmap: converterId = KnownElements.ImageSourceConverter; break;
            case KnownElements.FormatConvertedBitmap: converterId = KnownElements.ImageSourceConverter; break;
            case KnownElements.RenderTargetBitmap: converterId = KnownElements.ImageSourceConverter; break;
            case KnownElements.TransformedBitmap: converterId = KnownElements.ImageSourceConverter; break;
            case KnownElements.WriteableBitmap: converterId = KnownElements.ImageSourceConverter; break;
            case KnownElements.PixelFormat: converterId = KnownElements.PixelFormatConverter; break;
            case KnownElements.Matrix3D: converterId = KnownElements.Matrix3DConverter; break;
            case KnownElements.Point3D: converterId = KnownElements.Point3DConverter; break;
            case KnownElements.Point3DCollection: converterId = KnownElements.Point3DCollectionConverter; break;
            case KnownElements.Vector3DCollection: converterId = KnownElements.Vector3DCollectionConverter; break;
            case KnownElements.Point4D: converterId = KnownElements.Point4DConverter; break;
            case KnownElements.Quaternion: converterId = KnownElements.QuaternionConverter; break;
            case KnownElements.Rect3D: converterId = KnownElements.Rect3DConverter; break;
            case KnownElements.Size3D: converterId = KnownElements.Size3DConverter; break;
            case KnownElements.Vector3D: converterId = KnownElements.Vector3DConverter; break;
            case KnownElements.XmlLanguage: converterId = KnownElements.XmlLanguageConverter; break;
            case KnownElements.Point: converterId = KnownElements.PointConverter; break;
            case KnownElements.Size: converterId = KnownElements.SizeConverter; break;
            case KnownElements.Vector: converterId = KnownElements.VectorConverter; break;
            case KnownElements.Rect: converterId = KnownElements.RectConverter; break;
            case KnownElements.Matrix: converterId = KnownElements.MatrixConverter; break;
            case KnownElements.DependencyProperty: converterId = KnownElements.DependencyPropertyConverter; break;
            case KnownElements.Expression: converterId = KnownElements.ExpressionConverter; break;
            case KnownElements.Int32Rect: converterId = KnownElements.Int32RectConverter; break;
            case KnownElements.Boolean: converterId = KnownElements.BooleanConverter; break;
            case KnownElements.Int16: converterId = KnownElements.Int16Converter; break;
            case KnownElements.Int32: converterId = KnownElements.Int32Converter; break;
            case KnownElements.Int64: converterId = KnownElements.Int64Converter; break;
            case KnownElements.UInt16: converterId = KnownElements.UInt16Converter; break;
            case KnownElements.UInt32: converterId = KnownElements.UInt32Converter; break;
            case KnownElements.UInt64: converterId = KnownElements.UInt64Converter; break;
            case KnownElements.Single: converterId = KnownElements.SingleConverter; break;
            case KnownElements.Double: converterId = KnownElements.DoubleConverter; break;
            case KnownElements.Object: converterId = KnownElements.StringConverter; break;
            case KnownElements.String: converterId = KnownElements.StringConverter; break;
            case KnownElements.Byte: converterId = KnownElements.ByteConverter; break;
            case KnownElements.SByte: converterId = KnownElements.SByteConverter; break;
            case KnownElements.Char: converterId = KnownElements.CharConverter; break;
            case KnownElements.Decimal: converterId = KnownElements.DecimalConverter; break;
            case KnownElements.TimeSpan: converterId = KnownElements.TimeSpanConverter; break;
            case KnownElements.Guid: converterId = KnownElements.GuidConverter; break;
            case KnownElements.DateTime: converterId = KnownElements.DateTimeConverter2; break;
            case KnownElements.Uri: converterId = KnownElements.UriTypeConverter; break;
            case KnownElements.CultureInfo: converterId = KnownElements.CultureInfoConverter; break;
        }

        return converterId;
    }

    // Look for a converter type that is associated with a known type.
    // Return KnownElements.UnknownElements if not found.
    internal static KnownElements GetKnownTypeConverterIdForProperty(
        KnownElements id,
        string propName)
    {
        var converterId = KnownElements.UnknownElement;
        switch (id)
        {
            case KnownElements.ColumnDefinition:
                if (string.Equals(propName, "MinWidth", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "MaxWidth", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.RowDefinition:
                if (string.Equals(propName, "MinHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "MaxHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.FrameworkElement:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Adorner:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Shape:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "StrokeThickness", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Panel:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Canvas:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Left", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Top", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Right", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Bottom", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Control:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ContentControl:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Window:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Top", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Left", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "DialogResult", StringComparison.Ordinal))
                    converterId = KnownElements.DialogResultConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.NavigationWindow:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Top", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Left", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "DialogResult", StringComparison.Ordinal))
                    converterId = KnownElements.DialogResultConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.CollectionView:
                if (string.Equals(propName, "Culture", StringComparison.Ordinal))
                    converterId = KnownElements.CultureInfoIetfLanguageTagConverter;
                break;
            case KnownElements.StickyNoteControl:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ItemsControl:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.MenuBase:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ContextMenu:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "HorizontalOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "VerticalOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.HeaderedItemsControl:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.MenuItem:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.FlowDocumentScrollViewer:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.DocumentViewerBase:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.FlowDocumentPageViewer:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.AccessText:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                else if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.AdornedElementPlaceholder:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Decorator:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Border:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.ButtonBase:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Button:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ToggleButton:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "IsChecked", StringComparison.Ordinal))
                    converterId = KnownElements.NullableBoolConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.CheckBox:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "IsChecked", StringComparison.Ordinal))
                    converterId = KnownElements.NullableBoolConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Selector:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "IsSynchronizedWithCurrentItem", StringComparison.Ordinal))
                    converterId = KnownElements.NullableBoolConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ComboBox:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "MaxDropDownHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "IsSynchronizedWithCurrentItem", StringComparison.Ordinal))
                    converterId = KnownElements.NullableBoolConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ListBoxItem:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ComboBoxItem:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ContentPresenter:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.ContextMenuService:
                if (string.Equals(propName, "HorizontalOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "VerticalOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.DockPanel:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.DocumentViewer:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.HeaderedContentControl:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Expander:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.FlowDocumentReader:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Frame:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Grid:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.GridViewColumn:
                if (string.Equals(propName, "Width", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.GridViewColumnHeader:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.GridViewRowPresenterBase:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.GridViewHeaderRowPresenter:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.GridViewRowPresenter:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Thumb:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.GridSplitter:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.GroupBox:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.GroupItem:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Image:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.InkCanvas:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Top", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Bottom", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Left", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Right", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.InkPresenter:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.ItemCollection:
                if (string.Equals(propName, "Culture", StringComparison.Ordinal))
                    converterId = KnownElements.CultureInfoIetfLanguageTagConverter;
                break;
            case KnownElements.ItemsPresenter:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Label:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ListBox:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "IsSynchronizedWithCurrentItem", StringComparison.Ordinal))
                    converterId = KnownElements.NullableBoolConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ListView:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "IsSynchronizedWithCurrentItem", StringComparison.Ordinal))
                    converterId = KnownElements.NullableBoolConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ListViewItem:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.MediaElement:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Menu:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Page:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.PasswordBox:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.BulletDecorator:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.DocumentPageView:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Popup:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "HorizontalOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "VerticalOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.RangeBase:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.RepeatButton:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ResizeGrip:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ScrollBar:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ScrollContentPresenter:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.StatusBar:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.StatusBarItem:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.TabPanel:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.TextBoxBase:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.TickBar:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.ToolBarOverflowPanel:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.StackPanel:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.ToolBarPanel:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Track:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.UniformGrid:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.ProgressBar:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.RadioButton:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "IsChecked", StringComparison.Ordinal))
                    converterId = KnownElements.NullableBoolConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.RichTextBox:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ScrollViewer:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Separator:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Slider:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.TabControl:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "IsSynchronizedWithCurrentItem", StringComparison.Ordinal))
                    converterId = KnownElements.NullableBoolConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.TabItem:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.TextBlock:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                else if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.TextBox:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ToolBar:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ToolBarTray:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.ToolTip:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "HorizontalOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "VerticalOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ToolTipService:
                if (string.Equals(propName, "HorizontalOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "VerticalOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.TreeView:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.TreeViewItem:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.UserControl:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Viewbox:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Viewport3D:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.VirtualizingPanel:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.VirtualizingStackPanel:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.WrapPanel:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "ItemWidth", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "ItemHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Binding:
                if (string.Equals(propName, "ConverterCulture", StringComparison.Ordinal))
                    converterId = KnownElements.CultureInfoIetfLanguageTagConverter;
                break;
            case KnownElements.BindingListCollectionView:
                if (string.Equals(propName, "Culture", StringComparison.Ordinal))
                    converterId = KnownElements.CultureInfoIetfLanguageTagConverter;
                break;
            case KnownElements.CollectionViewSource:
                if (string.Equals(propName, "Culture", StringComparison.Ordinal))
                    converterId = KnownElements.CultureInfoIetfLanguageTagConverter;
                break;
            case KnownElements.ListCollectionView:
                if (string.Equals(propName, "Culture", StringComparison.Ordinal))
                    converterId = KnownElements.CultureInfoIetfLanguageTagConverter;
                break;
            case KnownElements.MultiBinding:
                if (string.Equals(propName, "ConverterCulture", StringComparison.Ordinal))
                    converterId = KnownElements.CultureInfoIetfLanguageTagConverter;
                break;
            case KnownElements.AdornerDecorator:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.AdornerLayer:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.TextElement:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Inline:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.AnchoredBlock:
                if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Block:
                if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.BlockUIContainer:
                if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Span:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Bold:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.DocumentReference:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Figure:
                if (string.Equals(propName, "HorizontalOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "VerticalOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.FixedPage:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Left", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Top", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Right", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Bottom", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Floater:
                if (string.Equals(propName, "Width", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.FlowDocument:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                else if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "ColumnWidth", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "ColumnGap", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "ColumnRuleWidth", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "PageWidth", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "MinPageWidth", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "MaxPageWidth", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "PageHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "MinPageHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "MaxPageHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Glyphs:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontRenderingEmSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                else if (string.Equals(propName, "OriginX", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "OriginY", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Hyperlink:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.InlineUIContainer:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Italic:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.LineBreak:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.List:
                if (string.Equals(propName, "MarkerOffset", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.ListItem:
                if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.PageContent:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Paragraph:
                if (string.Equals(propName, "TextIndent", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Run:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Section:
                if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Table:
                if (string.Equals(propName, "CellSpacing", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.TableCell:
                if (string.Equals(propName, "LineHeight", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.TableRow:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.TableRowGroup:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Underline:
                if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.PageFunctionBase:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "FontSize", StringComparison.Ordinal))
                    converterId = KnownElements.FontSizeConverter;
                break;
            case KnownElements.Ellipse:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "StrokeThickness", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Line:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "X1", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Y1", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "X2", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "Y2", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "StrokeThickness", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Path:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "StrokeThickness", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Polygon:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "StrokeThickness", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Polyline:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "StrokeThickness", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.Rectangle:
                if (IsStandardLengthProp(propName))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "RadiusX", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "RadiusY", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                else if (string.Equals(propName, "StrokeThickness", StringComparison.Ordinal))
                    converterId = KnownElements.LengthConverter;
                break;
            case KnownElements.InputBinding:
                if (string.Equals(propName, "Command", StringComparison.Ordinal))
                    converterId = KnownElements.CommandConverter;
                break;
            case KnownElements.KeyBinding:
                if (string.Equals(propName, "Gesture", StringComparison.Ordinal))
                    converterId = KnownElements.KeyGestureConverter;
                else if (string.Equals(propName, "Command", StringComparison.Ordinal))
                    converterId = KnownElements.CommandConverter;
                break;
            case KnownElements.MouseBinding:
                if (string.Equals(propName, "Gesture", StringComparison.Ordinal))
                    converterId = KnownElements.MouseGestureConverter;
                else if (string.Equals(propName, "Command", StringComparison.Ordinal))
                    converterId = KnownElements.CommandConverter;
                break;
            case KnownElements.InputLanguageManager:
                if (string.Equals(propName, "CurrentInputLanguage", StringComparison.Ordinal))
                    converterId = KnownElements.CultureInfoIetfLanguageTagConverter;
                else if (string.Equals(propName, "InputLanguage", StringComparison.Ordinal))
                    converterId = KnownElements.CultureInfoIetfLanguageTagConverter;
                break;
            case KnownElements.GlyphRun:
                if (string.Equals(propName, "CaretStops", StringComparison.Ordinal))
                    converterId = KnownElements.BoolIListConverter;
                else if (string.Equals(propName, "ClusterMap", StringComparison.Ordinal))
                    converterId = KnownElements.UShortIListConverter;
                else if (string.Equals(propName, "Characters", StringComparison.Ordinal))
                    converterId = KnownElements.CharIListConverter;
                else if (string.Equals(propName, "GlyphIndices", StringComparison.Ordinal))
                    converterId = KnownElements.UShortIListConverter;
                else if (string.Equals(propName, "AdvanceWidths", StringComparison.Ordinal))
                    converterId = KnownElements.DoubleIListConverter;
                else if (string.Equals(propName, "GlyphOffsets", StringComparison.Ordinal))
                    converterId = KnownElements.PointIListConverter;
                break;
            case KnownElements.NumberSubstitution:
                if (string.Equals(propName, "CultureOverride", StringComparison.Ordinal))
                    converterId = KnownElements.CultureInfoIetfLanguageTagConverter;
                break;
        }

        return converterId;
    }
#if !PBTCOMPILER
    // Code compiled into PresentationFramework.dll

    // Initialize known object types
    internal static object CreateKnownElement(KnownElements knownElement)
    {
        object o = null;
        switch (knownElement)
        {
            case KnownElements.AccessText: o = new AccessText(); break;
            case KnownElements.AdornedElementPlaceholder: o = new AdornedElementPlaceholder(); break;
            case KnownElements.AdornerDecorator: o = new AdornerDecorator(); break;
            case KnownElements.AmbientLight: o = new AmbientLight(); break;
            case KnownElements.Application: o = new Application(); break;
            case KnownElements.ArcSegment: o = new ArcSegment(); break;
            case KnownElements.ArrayExtension: o = new ArrayExtension(); break;
            case KnownElements.AxisAngleRotation3D: o = new AxisAngleRotation3D(); break;
            case KnownElements.BeginStoryboard: o = new BeginStoryboard(); break;
            case KnownElements.BevelBitmapEffect: o = new BevelBitmapEffect(); break;
            case KnownElements.BezierSegment: o = new BezierSegment(); break;
            case KnownElements.Binding: o = new Binding(); break;
            case KnownElements.BitmapEffectCollection: o = new BitmapEffectCollection(); break;
            case KnownElements.BitmapEffectGroup: o = new BitmapEffectGroup(); break;
            case KnownElements.BitmapEffectInput: o = new BitmapEffectInput(); break;
            case KnownElements.BitmapImage: o = new BitmapImage(); break;
            case KnownElements.BlockUIContainer: o = new BlockUIContainer(); break;
            case KnownElements.BlurBitmapEffect: o = new BlurBitmapEffect(); break;
            case KnownElements.BmpBitmapEncoder: o = new BmpBitmapEncoder(); break;
            case KnownElements.Bold: o = new Bold(); break;
            case KnownElements.BoolIListConverter: o = new BoolIListConverter(); break;
            case KnownElements.BooleanAnimationUsingKeyFrames: o = new BooleanAnimationUsingKeyFrames(); break;
            case KnownElements.BooleanConverter: o = new BooleanConverter(); break;
            case KnownElements.BooleanKeyFrameCollection: o = new BooleanKeyFrameCollection(); break;
            case KnownElements.BooleanToVisibilityConverter: o = new BooleanToVisibilityConverter(); break;
            case KnownElements.Border: o = new Border(); break;
            case KnownElements.BorderGapMaskConverter: o = new BorderGapMaskConverter(); break;
            case KnownElements.BrushConverter: o = new BrushConverter(); break;
            case KnownElements.BulletDecorator: o = new BulletDecorator(); break;
            case KnownElements.Button: o = new Button(); break;
            case KnownElements.ByteAnimation: o = new ByteAnimation(); break;
            case KnownElements.ByteAnimationUsingKeyFrames: o = new ByteAnimationUsingKeyFrames(); break;
            case KnownElements.ByteConverter: o = new ByteConverter(); break;
            case KnownElements.ByteKeyFrameCollection: o = new ByteKeyFrameCollection(); break;
            case KnownElements.Canvas: o = new Canvas(); break;
            case KnownElements.CharAnimationUsingKeyFrames: o = new CharAnimationUsingKeyFrames(); break;
            case KnownElements.CharConverter: o = new CharConverter(); break;
            case KnownElements.CharIListConverter: o = new CharIListConverter(); break;
            case KnownElements.CharKeyFrameCollection: o = new CharKeyFrameCollection(); break;
            case KnownElements.CheckBox: o = new CheckBox(); break;
            case KnownElements.CollectionContainer: o = new CollectionContainer(); break;
            case KnownElements.CollectionViewSource: o = new CollectionViewSource(); break;
            case KnownElements.Color: o = new Color(); break;
            case KnownElements.ColorAnimation: o = new ColorAnimation(); break;
            case KnownElements.ColorAnimationUsingKeyFrames: o = new ColorAnimationUsingKeyFrames(); break;
            case KnownElements.ColorConvertedBitmap: o = new ColorConvertedBitmap(); break;
            case KnownElements.ColorConvertedBitmapExtension: o = new ColorConvertedBitmapExtension(); break;
            case KnownElements.ColorConverter: o = new ColorConverter(); break;
            case KnownElements.ColorKeyFrameCollection: o = new ColorKeyFrameCollection(); break;
            case KnownElements.ColumnDefinition: o = new ColumnDefinition(); break;
            case KnownElements.CombinedGeometry: o = new CombinedGeometry(); break;
            case KnownElements.ComboBox: o = new ComboBox(); break;
            case KnownElements.ComboBoxItem: o = new ComboBoxItem(); break;
            case KnownElements.CommandConverter: o = new CommandConverter(); break;
            case KnownElements.ComponentResourceKey: o = new ComponentResourceKey(); break;
            case KnownElements.ComponentResourceKeyConverter: o = new ComponentResourceKeyConverter(); break;
            case KnownElements.Condition: o = new Condition(); break;
            case KnownElements.ContainerVisual: o = new ContainerVisual(); break;
            case KnownElements.ContentControl: o = new ContentControl(); break;
            case KnownElements.ContentElement: o = new ContentElement(); break;
            case KnownElements.ContentPresenter: o = new ContentPresenter(); break;
            case KnownElements.ContextMenu: o = new ContextMenu(); break;
            case KnownElements.Control: o = new Control(); break;
            case KnownElements.ControlTemplate: o = new ControlTemplate(); break;
            case KnownElements.CornerRadius: o = new CornerRadius(); break;
            case KnownElements.CornerRadiusConverter: o = new CornerRadiusConverter(); break;
            case KnownElements.CroppedBitmap: o = new CroppedBitmap(); break;
            case KnownElements.CultureInfoConverter: o = new CultureInfoConverter(); break;
            case KnownElements.CultureInfoIetfLanguageTagConverter:
                o = new CultureInfoIetfLanguageTagConverter(); break;
            case KnownElements.CursorConverter: o = new CursorConverter(); break;
            case KnownElements.DashStyle: o = new DashStyle(); break;
            case KnownElements.DataTemplate: o = new DataTemplate(); break;
            case KnownElements.DataTemplateKey: o = new DataTemplateKey(); break;
            case KnownElements.DataTrigger: o = new DataTrigger(); break;
            case KnownElements.DateTimeConverter: o = new DateTimeConverter(); break;
            case KnownElements.DateTimeConverter2: o = new DateTimeConverter2(); break;
            case KnownElements.DecimalAnimation: o = new DecimalAnimation(); break;
            case KnownElements.DecimalAnimationUsingKeyFrames: o = new DecimalAnimationUsingKeyFrames(); break;
            case KnownElements.DecimalConverter: o = new DecimalConverter(); break;
            case KnownElements.DecimalKeyFrameCollection: o = new DecimalKeyFrameCollection(); break;
            case KnownElements.Decorator: o = new Decorator(); break;
            case KnownElements.DependencyObject: o = new DependencyObject(); break;
            case KnownElements.DependencyPropertyConverter: o = new DependencyPropertyConverter(); break;
            case KnownElements.DialogResultConverter: o = new DialogResultConverter(); break;
            case KnownElements.DiffuseMaterial: o = new DiffuseMaterial(); break;
            case KnownElements.DirectionalLight: o = new DirectionalLight(); break;
            case KnownElements.DiscreteBooleanKeyFrame: o = new DiscreteBooleanKeyFrame(); break;
            case KnownElements.DiscreteByteKeyFrame: o = new DiscreteByteKeyFrame(); break;
            case KnownElements.DiscreteCharKeyFrame: o = new DiscreteCharKeyFrame(); break;
            case KnownElements.DiscreteColorKeyFrame: o = new DiscreteColorKeyFrame(); break;
            case KnownElements.DiscreteDecimalKeyFrame: o = new DiscreteDecimalKeyFrame(); break;
            case KnownElements.DiscreteDoubleKeyFrame: o = new DiscreteDoubleKeyFrame(); break;
            case KnownElements.DiscreteInt16KeyFrame: o = new DiscreteInt16KeyFrame(); break;
            case KnownElements.DiscreteInt32KeyFrame: o = new DiscreteInt32KeyFrame(); break;
            case KnownElements.DiscreteInt64KeyFrame: o = new DiscreteInt64KeyFrame(); break;
            case KnownElements.DiscreteMatrixKeyFrame: o = new DiscreteMatrixKeyFrame(); break;
            case KnownElements.DiscreteObjectKeyFrame: o = new DiscreteObjectKeyFrame(); break;
            case KnownElements.DiscretePoint3DKeyFrame: o = new DiscretePoint3DKeyFrame(); break;
            case KnownElements.DiscretePointKeyFrame: o = new DiscretePointKeyFrame(); break;
            case KnownElements.DiscreteQuaternionKeyFrame: o = new DiscreteQuaternionKeyFrame(); break;
            case KnownElements.DiscreteRectKeyFrame: o = new DiscreteRectKeyFrame(); break;
            case KnownElements.DiscreteRotation3DKeyFrame: o = new DiscreteRotation3DKeyFrame(); break;
            case KnownElements.DiscreteSingleKeyFrame: o = new DiscreteSingleKeyFrame(); break;
            case KnownElements.DiscreteSizeKeyFrame: o = new DiscreteSizeKeyFrame(); break;
            case KnownElements.DiscreteStringKeyFrame: o = new DiscreteStringKeyFrame(); break;
            case KnownElements.DiscreteThicknessKeyFrame: o = new DiscreteThicknessKeyFrame(); break;
            case KnownElements.DiscreteVector3DKeyFrame: o = new DiscreteVector3DKeyFrame(); break;
            case KnownElements.DiscreteVectorKeyFrame: o = new DiscreteVectorKeyFrame(); break;
            case KnownElements.DockPanel: o = new DockPanel(); break;
            case KnownElements.DocumentPageView: o = new DocumentPageView(); break;
            case KnownElements.DocumentReference: o = new DocumentReference(); break;
            case KnownElements.DocumentViewer: o = new DocumentViewer(); break;
            case KnownElements.DoubleAnimation: o = new DoubleAnimation(); break;
            case KnownElements.DoubleAnimationUsingKeyFrames: o = new DoubleAnimationUsingKeyFrames(); break;
            case KnownElements.DoubleAnimationUsingPath: o = new DoubleAnimationUsingPath(); break;
            case KnownElements.DoubleCollection: o = new DoubleCollection(); break;
            case KnownElements.DoubleCollectionConverter: o = new DoubleCollectionConverter(); break;
            case KnownElements.DoubleConverter: o = new DoubleConverter(); break;
            case KnownElements.DoubleIListConverter: o = new DoubleIListConverter(); break;
            case KnownElements.DoubleKeyFrameCollection: o = new DoubleKeyFrameCollection(); break;
            case KnownElements.DrawingBrush: o = new DrawingBrush(); break;
            case KnownElements.DrawingCollection: o = new DrawingCollection(); break;
            case KnownElements.DrawingGroup: o = new DrawingGroup(); break;
            case KnownElements.DrawingImage: o = new DrawingImage(); break;
            case KnownElements.DrawingVisual: o = new DrawingVisual(); break;
            case KnownElements.DropShadowBitmapEffect: o = new DropShadowBitmapEffect(); break;
            case KnownElements.Duration: o = new Duration(); break;
            case KnownElements.DurationConverter: o = new DurationConverter(); break;
            case KnownElements.DynamicResourceExtension: o = new DynamicResourceExtension(); break;
            case KnownElements.DynamicResourceExtensionConverter: o = new DynamicResourceExtensionConverter(); break;
            case KnownElements.Ellipse: o = new Ellipse(); break;
            case KnownElements.EllipseGeometry: o = new EllipseGeometry(); break;
            case KnownElements.EmbossBitmapEffect: o = new EmbossBitmapEffect(); break;
            case KnownElements.EmissiveMaterial: o = new EmissiveMaterial(); break;
            case KnownElements.EventSetter: o = new EventSetter(); break;
            case KnownElements.EventTrigger: o = new EventTrigger(); break;
            case KnownElements.Expander: o = new Expander(); break;
            case KnownElements.ExpressionConverter: o = new ExpressionConverter(); break;
            case KnownElements.Figure: o = new Figure(); break;
            case KnownElements.FigureLength: o = new FigureLength(); break;
            case KnownElements.FigureLengthConverter: o = new FigureLengthConverter(); break;
            case KnownElements.FixedDocument: o = new FixedDocument(); break;
            case KnownElements.FixedDocumentSequence: o = new FixedDocumentSequence(); break;
            case KnownElements.FixedPage: o = new FixedPage(); break;
            case KnownElements.Floater: o = new Floater(); break;
            case KnownElements.FlowDocument: o = new FlowDocument(); break;
            case KnownElements.FlowDocumentPageViewer: o = new FlowDocumentPageViewer(); break;
            case KnownElements.FlowDocumentReader: o = new FlowDocumentReader(); break;
            case KnownElements.FlowDocumentScrollViewer: o = new FlowDocumentScrollViewer(); break;
            case KnownElements.FontFamily: o = new FontFamily(); break;
            case KnownElements.FontFamilyConverter: o = new FontFamilyConverter(); break;
            case KnownElements.FontSizeConverter: o = new FontSizeConverter(); break;
            case KnownElements.FontStretch: o = new FontStretch(); break;
            case KnownElements.FontStretchConverter: o = new FontStretchConverter(); break;
            case KnownElements.FontStyle: o = new FontStyle(); break;
            case KnownElements.FontStyleConverter: o = new FontStyleConverter(); break;
            case KnownElements.FontWeight: o = new FontWeight(); break;
            case KnownElements.FontWeightConverter: o = new FontWeightConverter(); break;
            case KnownElements.FormatConvertedBitmap: o = new FormatConvertedBitmap(); break;
            case KnownElements.Frame: o = new Frame(); break;
            case KnownElements.FrameworkContentElement: o = new FrameworkContentElement(); break;
            case KnownElements.FrameworkElement: o = new FrameworkElement(); break;
            case KnownElements.FrameworkElementFactory: o = new FrameworkElementFactory(); break;
            case KnownElements.FrameworkPropertyMetadata: o = new FrameworkPropertyMetadata(); break;
            case KnownElements.GeneralTransformCollection: o = new GeneralTransformCollection(); break;
            case KnownElements.GeneralTransformGroup: o = new GeneralTransformGroup(); break;
            case KnownElements.GeometryCollection: o = new GeometryCollection(); break;
            case KnownElements.GeometryConverter: o = new GeometryConverter(); break;
            case KnownElements.GeometryDrawing: o = new GeometryDrawing(); break;
            case KnownElements.GeometryGroup: o = new GeometryGroup(); break;
            case KnownElements.GeometryModel3D: o = new GeometryModel3D(); break;
            case KnownElements.GestureRecognizer: o = new GestureRecognizer(); break;
            case KnownElements.GifBitmapEncoder: o = new GifBitmapEncoder(); break;
            case KnownElements.GlyphRun: o = new GlyphRun(); break;
            case KnownElements.GlyphRunDrawing: o = new GlyphRunDrawing(); break;
            case KnownElements.GlyphTypeface: o = new GlyphTypeface(); break;
            case KnownElements.Glyphs: o = new Glyphs(); break;
            case KnownElements.GradientStop: o = new GradientStop(); break;
            case KnownElements.GradientStopCollection: o = new GradientStopCollection(); break;
            case KnownElements.Grid: o = new Grid(); break;
            case KnownElements.GridLength: o = new GridLength(); break;
            case KnownElements.GridLengthConverter: o = new GridLengthConverter(); break;
            case KnownElements.GridSplitter: o = new GridSplitter(); break;
            case KnownElements.GridView: o = new GridView(); break;
            case KnownElements.GridViewColumn: o = new GridViewColumn(); break;
            case KnownElements.GridViewColumnHeader: o = new GridViewColumnHeader(); break;
            case KnownElements.GridViewHeaderRowPresenter: o = new GridViewHeaderRowPresenter(); break;
            case KnownElements.GridViewRowPresenter: o = new GridViewRowPresenter(); break;
            case KnownElements.GroupBox: o = new GroupBox(); break;
            case KnownElements.GroupItem: o = new GroupItem(); break;
            case KnownElements.GuidConverter: o = new GuidConverter(); break;
            case KnownElements.GuidelineSet: o = new GuidelineSet(); break;
            case KnownElements.HeaderedContentControl: o = new HeaderedContentControl(); break;
            case KnownElements.HeaderedItemsControl: o = new HeaderedItemsControl(); break;
            case KnownElements.HierarchicalDataTemplate: o = new HierarchicalDataTemplate(); break;
            case KnownElements.HostVisual: o = new HostVisual(); break;
            case KnownElements.Hyperlink: o = new Hyperlink(); break;
            case KnownElements.Image: o = new Image(); break;
            case KnownElements.ImageBrush: o = new ImageBrush(); break;
            case KnownElements.ImageDrawing: o = new ImageDrawing(); break;
            case KnownElements.ImageSourceConverter: o = new ImageSourceConverter(); break;
            case KnownElements.InkCanvas: o = new InkCanvas(); break;
            case KnownElements.InkPresenter: o = new InkPresenter(); break;
            case KnownElements.InlineUIContainer: o = new InlineUIContainer(); break;
            case KnownElements.InputScope: o = new InputScope(); break;
            case KnownElements.InputScopeConverter: o = new InputScopeConverter(); break;
            case KnownElements.InputScopeName: o = new InputScopeName(); break;
            case KnownElements.InputScopeNameConverter: o = new InputScopeNameConverter(); break;
            case KnownElements.Int16Animation: o = new Int16Animation(); break;
            case KnownElements.Int16AnimationUsingKeyFrames: o = new Int16AnimationUsingKeyFrames(); break;
            case KnownElements.Int16Converter: o = new Int16Converter(); break;
            case KnownElements.Int16KeyFrameCollection: o = new Int16KeyFrameCollection(); break;
            case KnownElements.Int32Animation: o = new Int32Animation(); break;
            case KnownElements.Int32AnimationUsingKeyFrames: o = new Int32AnimationUsingKeyFrames(); break;
            case KnownElements.Int32Collection: o = new Int32Collection(); break;
            case KnownElements.Int32CollectionConverter: o = new Int32CollectionConverter(); break;
            case KnownElements.Int32Converter: o = new Int32Converter(); break;
            case KnownElements.Int32KeyFrameCollection: o = new Int32KeyFrameCollection(); break;
            case KnownElements.Int32Rect: o = new Int32Rect(); break;
            case KnownElements.Int32RectConverter: o = new Int32RectConverter(); break;
            case KnownElements.Int64Animation: o = new Int64Animation(); break;
            case KnownElements.Int64AnimationUsingKeyFrames: o = new Int64AnimationUsingKeyFrames(); break;
            case KnownElements.Int64Converter: o = new Int64Converter(); break;
            case KnownElements.Int64KeyFrameCollection: o = new Int64KeyFrameCollection(); break;
            case KnownElements.Italic: o = new Italic(); break;
            case KnownElements.ItemsControl: o = new ItemsControl(); break;
            case KnownElements.ItemsPanelTemplate: o = new ItemsPanelTemplate(); break;
            case KnownElements.ItemsPresenter: o = new ItemsPresenter(); break;
            case KnownElements.JournalEntryListConverter: o = new JournalEntryListConverter(); break;
            case KnownElements.JournalEntryUnifiedViewConverter: o = new JournalEntryUnifiedViewConverter(); break;
            case KnownElements.JpegBitmapEncoder: o = new JpegBitmapEncoder(); break;
            case KnownElements.KeyBinding: o = new KeyBinding(); break;
            case KnownElements.KeyConverter: o = new KeyConverter(); break;
            case KnownElements.KeyGestureConverter: o = new KeyGestureConverter(); break;
            case KnownElements.KeySpline: o = new KeySpline(); break;
            case KnownElements.KeySplineConverter: o = new KeySplineConverter(); break;
            case KnownElements.KeyTime: o = new KeyTime(); break;
            case KnownElements.KeyTimeConverter: o = new KeyTimeConverter(); break;
            case KnownElements.Label: o = new Label(); break;
            case KnownElements.LengthConverter: o = new LengthConverter(); break;
            case KnownElements.Line: o = new Line(); break;
            case KnownElements.LineBreak: o = new LineBreak(); break;
            case KnownElements.LineGeometry: o = new LineGeometry(); break;
            case KnownElements.LineSegment: o = new LineSegment(); break;
            case KnownElements.LinearByteKeyFrame: o = new LinearByteKeyFrame(); break;
            case KnownElements.LinearColorKeyFrame: o = new LinearColorKeyFrame(); break;
            case KnownElements.LinearDecimalKeyFrame: o = new LinearDecimalKeyFrame(); break;
            case KnownElements.LinearDoubleKeyFrame: o = new LinearDoubleKeyFrame(); break;
            case KnownElements.LinearGradientBrush: o = new LinearGradientBrush(); break;
            case KnownElements.LinearInt16KeyFrame: o = new LinearInt16KeyFrame(); break;
            case KnownElements.LinearInt32KeyFrame: o = new LinearInt32KeyFrame(); break;
            case KnownElements.LinearInt64KeyFrame: o = new LinearInt64KeyFrame(); break;
            case KnownElements.LinearPoint3DKeyFrame: o = new LinearPoint3DKeyFrame(); break;
            case KnownElements.LinearPointKeyFrame: o = new LinearPointKeyFrame(); break;
            case KnownElements.LinearQuaternionKeyFrame: o = new LinearQuaternionKeyFrame(); break;
            case KnownElements.LinearRectKeyFrame: o = new LinearRectKeyFrame(); break;
            case KnownElements.LinearRotation3DKeyFrame: o = new LinearRotation3DKeyFrame(); break;
            case KnownElements.LinearSingleKeyFrame: o = new LinearSingleKeyFrame(); break;
            case KnownElements.LinearSizeKeyFrame: o = new LinearSizeKeyFrame(); break;
            case KnownElements.LinearThicknessKeyFrame: o = new LinearThicknessKeyFrame(); break;
            case KnownElements.LinearVector3DKeyFrame: o = new LinearVector3DKeyFrame(); break;
            case KnownElements.LinearVectorKeyFrame: o = new LinearVectorKeyFrame(); break;
            case KnownElements.List: o = new List(); break;
            case KnownElements.ListBox: o = new ListBox(); break;
            case KnownElements.ListBoxItem: o = new ListBoxItem(); break;
            case KnownElements.ListItem: o = new ListItem(); break;
            case KnownElements.ListView: o = new ListView(); break;
            case KnownElements.ListViewItem: o = new ListViewItem(); break;
            case KnownElements.MaterialCollection: o = new MaterialCollection(); break;
            case KnownElements.MaterialGroup: o = new MaterialGroup(); break;
            case KnownElements.Matrix: o = new Matrix(); break;
            case KnownElements.Matrix3D: o = new Matrix3D(); break;
            case KnownElements.Matrix3DConverter: o = new Matrix3DConverter(); break;
            case KnownElements.MatrixAnimationUsingKeyFrames: o = new MatrixAnimationUsingKeyFrames(); break;
            case KnownElements.MatrixAnimationUsingPath: o = new MatrixAnimationUsingPath(); break;
            case KnownElements.MatrixCamera: o = new MatrixCamera(); break;
            case KnownElements.MatrixConverter: o = new MatrixConverter(); break;
            case KnownElements.MatrixKeyFrameCollection: o = new MatrixKeyFrameCollection(); break;
            case KnownElements.MatrixTransform: o = new MatrixTransform(); break;
            case KnownElements.MatrixTransform3D: o = new MatrixTransform3D(); break;
            case KnownElements.MediaElement: o = new MediaElement(); break;
            case KnownElements.MediaPlayer: o = new MediaPlayer(); break;
            case KnownElements.MediaTimeline: o = new MediaTimeline(); break;
            case KnownElements.Menu: o = new Menu(); break;
            case KnownElements.MenuItem: o = new MenuItem(); break;
            case KnownElements.MenuScrollingVisibilityConverter: o = new MenuScrollingVisibilityConverter(); break;
            case KnownElements.MeshGeometry3D: o = new MeshGeometry3D(); break;
            case KnownElements.Model3DCollection: o = new Model3DCollection(); break;
            case KnownElements.Model3DGroup: o = new Model3DGroup(); break;
            case KnownElements.ModelVisual3D: o = new ModelVisual3D(); break;
            case KnownElements.ModifierKeysConverter: o = new ModifierKeysConverter(); break;
            case KnownElements.MouseActionConverter: o = new MouseActionConverter(); break;
            case KnownElements.MouseBinding: o = new MouseBinding(); break;
            case KnownElements.MouseGesture: o = new MouseGesture(); break;
            case KnownElements.MouseGestureConverter: o = new MouseGestureConverter(); break;
            case KnownElements.MultiBinding: o = new MultiBinding(); break;
            case KnownElements.MultiDataTrigger: o = new MultiDataTrigger(); break;
            case KnownElements.MultiTrigger: o = new MultiTrigger(); break;
            case KnownElements.NameScope: o = new NameScope(); break;
            case KnownElements.NavigationWindow: o = new NavigationWindow(); break;
            case KnownElements.NullExtension: o = new NullExtension(); break;
            case KnownElements.NullableBoolConverter: o = new NullableBoolConverter(); break;
            case KnownElements.NumberSubstitution: o = new NumberSubstitution(); break;
            case KnownElements.Object: o = new object(); break;
            case KnownElements.ObjectAnimationUsingKeyFrames: o = new ObjectAnimationUsingKeyFrames(); break;
            case KnownElements.ObjectDataProvider: o = new ObjectDataProvider(); break;
            case KnownElements.ObjectKeyFrameCollection: o = new ObjectKeyFrameCollection(); break;
            case KnownElements.OrthographicCamera: o = new OrthographicCamera(); break;
            case KnownElements.OuterGlowBitmapEffect: o = new OuterGlowBitmapEffect(); break;
            case KnownElements.Page: o = new Page(); break;
            case KnownElements.PageContent: o = new PageContent(); break;
            case KnownElements.Paragraph: o = new Paragraph(); break;
            case KnownElements.ParallelTimeline: o = new ParallelTimeline(); break;
            case KnownElements.ParserContext: o = new ParserContext(); break;
            case KnownElements.PasswordBox: o = new PasswordBox(); break;
            case KnownElements.Path: o = new Path(); break;
            case KnownElements.PathFigure: o = new PathFigure(); break;
            case KnownElements.PathFigureCollection: o = new PathFigureCollection(); break;
            case KnownElements.PathFigureCollectionConverter: o = new PathFigureCollectionConverter(); break;
            case KnownElements.PathGeometry: o = new PathGeometry(); break;
            case KnownElements.PathSegmentCollection: o = new PathSegmentCollection(); break;
            case KnownElements.PauseStoryboard: o = new PauseStoryboard(); break;
            case KnownElements.Pen: o = new Pen(); break;
            case KnownElements.PerspectiveCamera: o = new PerspectiveCamera(); break;
            case KnownElements.PixelFormat: o = new PixelFormat(); break;
            case KnownElements.PixelFormatConverter: o = new PixelFormatConverter(); break;
            case KnownElements.PngBitmapEncoder: o = new PngBitmapEncoder(); break;
            case KnownElements.Point: o = new Point(); break;
            case KnownElements.Point3D: o = new Point3D(); break;
            case KnownElements.Point3DAnimation: o = new Point3DAnimation(); break;
            case KnownElements.Point3DAnimationUsingKeyFrames: o = new Point3DAnimationUsingKeyFrames(); break;
            case KnownElements.Point3DCollection: o = new Point3DCollection(); break;
            case KnownElements.Point3DCollectionConverter: o = new Point3DCollectionConverter(); break;
            case KnownElements.Point3DConverter: o = new Point3DConverter(); break;
            case KnownElements.Point3DKeyFrameCollection: o = new Point3DKeyFrameCollection(); break;
            case KnownElements.Point4D: o = new Point4D(); break;
            case KnownElements.Point4DConverter: o = new Point4DConverter(); break;
            case KnownElements.PointAnimation: o = new PointAnimation(); break;
            case KnownElements.PointAnimationUsingKeyFrames: o = new PointAnimationUsingKeyFrames(); break;
            case KnownElements.PointAnimationUsingPath: o = new PointAnimationUsingPath(); break;
            case KnownElements.PointCollection: o = new PointCollection(); break;
            case KnownElements.PointCollectionConverter: o = new PointCollectionConverter(); break;
            case KnownElements.PointConverter: o = new PointConverter(); break;
            case KnownElements.PointIListConverter: o = new PointIListConverter(); break;
            case KnownElements.PointKeyFrameCollection: o = new PointKeyFrameCollection(); break;
            case KnownElements.PointLight: o = new PointLight(); break;
            case KnownElements.PolyBezierSegment: o = new PolyBezierSegment(); break;
            case KnownElements.PolyLineSegment: o = new PolyLineSegment(); break;
            case KnownElements.PolyQuadraticBezierSegment: o = new PolyQuadraticBezierSegment(); break;
            case KnownElements.Polygon: o = new Polygon(); break;
            case KnownElements.Polyline: o = new Polyline(); break;
            case KnownElements.Popup: o = new Popup(); break;
            case KnownElements.PriorityBinding: o = new PriorityBinding(); break;
            case KnownElements.ProgressBar: o = new ProgressBar(); break;
            case KnownElements.PropertyPathConverter: o = new PropertyPathConverter(); break;
            case KnownElements.QuadraticBezierSegment: o = new QuadraticBezierSegment(); break;
            case KnownElements.Quaternion: o = new Quaternion(); break;
            case KnownElements.QuaternionAnimation: o = new QuaternionAnimation(); break;
            case KnownElements.QuaternionAnimationUsingKeyFrames: o = new QuaternionAnimationUsingKeyFrames(); break;
            case KnownElements.QuaternionConverter: o = new QuaternionConverter(); break;
            case KnownElements.QuaternionKeyFrameCollection: o = new QuaternionKeyFrameCollection(); break;
            case KnownElements.QuaternionRotation3D: o = new QuaternionRotation3D(); break;
            case KnownElements.RadialGradientBrush: o = new RadialGradientBrush(); break;
            case KnownElements.RadioButton: o = new RadioButton(); break;
            case KnownElements.Rect: o = new Rect(); break;
            case KnownElements.Rect3D: o = new Rect3D(); break;
            case KnownElements.Rect3DConverter: o = new Rect3DConverter(); break;
            case KnownElements.RectAnimation: o = new RectAnimation(); break;
            case KnownElements.RectAnimationUsingKeyFrames: o = new RectAnimationUsingKeyFrames(); break;
            case KnownElements.RectConverter: o = new RectConverter(); break;
            case KnownElements.RectKeyFrameCollection: o = new RectKeyFrameCollection(); break;
            case KnownElements.Rectangle: o = new Rectangle(); break;
            case KnownElements.RectangleGeometry: o = new RectangleGeometry(); break;
            case KnownElements.RelativeSource: o = new RelativeSource(); break;
            case KnownElements.RemoveStoryboard: o = new RemoveStoryboard(); break;
            case KnownElements.RepeatBehavior: o = new RepeatBehavior(); break;
            case KnownElements.RepeatBehaviorConverter: o = new RepeatBehaviorConverter(); break;
            case KnownElements.RepeatButton: o = new RepeatButton(); break;
            case KnownElements.ResizeGrip: o = new ResizeGrip(); break;
            case KnownElements.ResourceDictionary: o = new ResourceDictionary(); break;
            case KnownElements.ResumeStoryboard: o = new ResumeStoryboard(); break;
            case KnownElements.RichTextBox: o = new RichTextBox(); break;
            case KnownElements.RotateTransform: o = new RotateTransform(); break;
            case KnownElements.RotateTransform3D: o = new RotateTransform3D(); break;
            case KnownElements.Rotation3DAnimation: o = new Rotation3DAnimation(); break;
            case KnownElements.Rotation3DAnimationUsingKeyFrames: o = new Rotation3DAnimationUsingKeyFrames(); break;
            case KnownElements.Rotation3DKeyFrameCollection: o = new Rotation3DKeyFrameCollection(); break;
            case KnownElements.RoutedCommand: o = new RoutedCommand(); break;
            case KnownElements.RoutedEventConverter: o = new RoutedEventConverter(); break;
            case KnownElements.RoutedUICommand: o = new RoutedUICommand(); break;
            case KnownElements.RowDefinition: o = new RowDefinition(); break;
            case KnownElements.Run: o = new Run(); break;
            case KnownElements.SByteConverter: o = new SByteConverter(); break;
            case KnownElements.ScaleTransform: o = new ScaleTransform(); break;
            case KnownElements.ScaleTransform3D: o = new ScaleTransform3D(); break;
            case KnownElements.ScrollBar: o = new ScrollBar(); break;
            case KnownElements.ScrollContentPresenter: o = new ScrollContentPresenter(); break;
            case KnownElements.ScrollViewer: o = new ScrollViewer(); break;
            case KnownElements.Section: o = new Section(); break;
            case KnownElements.SeekStoryboard: o = new SeekStoryboard(); break;
            case KnownElements.Separator: o = new Separator(); break;
            case KnownElements.SetStoryboardSpeedRatio: o = new SetStoryboardSpeedRatio(); break;
            case KnownElements.Setter: o = new Setter(); break;
            case KnownElements.SingleAnimation: o = new SingleAnimation(); break;
            case KnownElements.SingleAnimationUsingKeyFrames: o = new SingleAnimationUsingKeyFrames(); break;
            case KnownElements.SingleConverter: o = new SingleConverter(); break;
            case KnownElements.SingleKeyFrameCollection: o = new SingleKeyFrameCollection(); break;
            case KnownElements.Size: o = new Size(); break;
            case KnownElements.Size3D: o = new Size3D(); break;
            case KnownElements.Size3DConverter: o = new Size3DConverter(); break;
            case KnownElements.SizeAnimation: o = new SizeAnimation(); break;
            case KnownElements.SizeAnimationUsingKeyFrames: o = new SizeAnimationUsingKeyFrames(); break;
            case KnownElements.SizeConverter: o = new SizeConverter(); break;
            case KnownElements.SizeKeyFrameCollection: o = new SizeKeyFrameCollection(); break;
            case KnownElements.SkewTransform: o = new SkewTransform(); break;
            case KnownElements.SkipStoryboardToFill: o = new SkipStoryboardToFill(); break;
            case KnownElements.Slider: o = new Slider(); break;
            case KnownElements.SolidColorBrush: o = new SolidColorBrush(); break;
            case KnownElements.SoundPlayerAction: o = new SoundPlayerAction(); break;
            case KnownElements.Span: o = new Span(); break;
            case KnownElements.SpecularMaterial: o = new SpecularMaterial(); break;
            case KnownElements.SplineByteKeyFrame: o = new SplineByteKeyFrame(); break;
            case KnownElements.SplineColorKeyFrame: o = new SplineColorKeyFrame(); break;
            case KnownElements.SplineDecimalKeyFrame: o = new SplineDecimalKeyFrame(); break;
            case KnownElements.SplineDoubleKeyFrame: o = new SplineDoubleKeyFrame(); break;
            case KnownElements.SplineInt16KeyFrame: o = new SplineInt16KeyFrame(); break;
            case KnownElements.SplineInt32KeyFrame: o = new SplineInt32KeyFrame(); break;
            case KnownElements.SplineInt64KeyFrame: o = new SplineInt64KeyFrame(); break;
            case KnownElements.SplinePoint3DKeyFrame: o = new SplinePoint3DKeyFrame(); break;
            case KnownElements.SplinePointKeyFrame: o = new SplinePointKeyFrame(); break;
            case KnownElements.SplineQuaternionKeyFrame: o = new SplineQuaternionKeyFrame(); break;
            case KnownElements.SplineRectKeyFrame: o = new SplineRectKeyFrame(); break;
            case KnownElements.SplineRotation3DKeyFrame: o = new SplineRotation3DKeyFrame(); break;
            case KnownElements.SplineSingleKeyFrame: o = new SplineSingleKeyFrame(); break;
            case KnownElements.SplineSizeKeyFrame: o = new SplineSizeKeyFrame(); break;
            case KnownElements.SplineThicknessKeyFrame: o = new SplineThicknessKeyFrame(); break;
            case KnownElements.SplineVector3DKeyFrame: o = new SplineVector3DKeyFrame(); break;
            case KnownElements.SplineVectorKeyFrame: o = new SplineVectorKeyFrame(); break;
            case KnownElements.SpotLight: o = new SpotLight(); break;
            case KnownElements.StackPanel: o = new StackPanel(); break;
            case KnownElements.StaticExtension: o = new StaticExtension(); break;
            case KnownElements.StaticResourceExtension: o = new StaticResourceExtension(); break;
            case KnownElements.StatusBar: o = new StatusBar(); break;
            case KnownElements.StatusBarItem: o = new StatusBarItem(); break;
            case KnownElements.StopStoryboard: o = new StopStoryboard(); break;
            case KnownElements.Storyboard: o = new Storyboard(); break;
            case KnownElements.StreamGeometry: o = new StreamGeometry(); break;
            case KnownElements.StreamResourceInfo: o = new StreamResourceInfo(); break;
            case KnownElements.StringAnimationUsingKeyFrames: o = new StringAnimationUsingKeyFrames(); break;
            case KnownElements.StringConverter: o = new StringConverter(); break;
            case KnownElements.StringKeyFrameCollection: o = new StringKeyFrameCollection(); break;
            case KnownElements.StrokeCollection: o = new StrokeCollection(); break;
            case KnownElements.StrokeCollectionConverter: o = new StrokeCollectionConverter(); break;
            case KnownElements.Style: o = new Style(); break;
            case KnownElements.TabControl: o = new TabControl(); break;
            case KnownElements.TabItem: o = new TabItem(); break;
            case KnownElements.TabPanel: o = new TabPanel(); break;
            case KnownElements.Table: o = new Table(); break;
            case KnownElements.TableCell: o = new TableCell(); break;
            case KnownElements.TableColumn: o = new TableColumn(); break;
            case KnownElements.TableRow: o = new TableRow(); break;
            case KnownElements.TableRowGroup: o = new TableRowGroup(); break;
            case KnownElements.TemplateBindingExpressionConverter: o = new TemplateBindingExpressionConverter(); break;
            case KnownElements.TemplateBindingExtension: o = new TemplateBindingExtension(); break;
            case KnownElements.TemplateBindingExtensionConverter: o = new TemplateBindingExtensionConverter(); break;
            case KnownElements.TemplateKeyConverter: o = new TemplateKeyConverter(); break;
            case KnownElements.TextBlock: o = new TextBlock(); break;
            case KnownElements.TextBox: o = new TextBox(); break;
            case KnownElements.TextDecoration: o = new TextDecoration(); break;
            case KnownElements.TextDecorationCollection: o = new TextDecorationCollection(); break;
            case KnownElements.TextDecorationCollectionConverter: o = new TextDecorationCollectionConverter(); break;
            case KnownElements.TextEffect: o = new TextEffect(); break;
            case KnownElements.TextEffectCollection: o = new TextEffectCollection(); break;
            case KnownElements.ThemeDictionaryExtension: o = new ThemeDictionaryExtension(); break;
            case KnownElements.Thickness: o = new Thickness(); break;
            case KnownElements.ThicknessAnimation: o = new ThicknessAnimation(); break;
            case KnownElements.ThicknessAnimationUsingKeyFrames: o = new ThicknessAnimationUsingKeyFrames(); break;
            case KnownElements.ThicknessConverter: o = new ThicknessConverter(); break;
            case KnownElements.ThicknessKeyFrameCollection: o = new ThicknessKeyFrameCollection(); break;
            case KnownElements.Thumb: o = new Thumb(); break;
            case KnownElements.TickBar: o = new TickBar(); break;
            case KnownElements.TiffBitmapEncoder: o = new TiffBitmapEncoder(); break;
            case KnownElements.TimeSpanConverter: o = new TimeSpanConverter(); break;
            case KnownElements.TimelineCollection: o = new TimelineCollection(); break;
            case KnownElements.ToggleButton: o = new ToggleButton(); break;
            case KnownElements.ToolBar: o = new ToolBar(); break;
            case KnownElements.ToolBarOverflowPanel: o = new ToolBarOverflowPanel(); break;
            case KnownElements.ToolBarPanel: o = new ToolBarPanel(); break;
            case KnownElements.ToolBarTray: o = new ToolBarTray(); break;
            case KnownElements.ToolTip: o = new ToolTip(); break;
            case KnownElements.Track: o = new Track(); break;
            case KnownElements.Transform3DCollection: o = new Transform3DCollection(); break;
            case KnownElements.Transform3DGroup: o = new Transform3DGroup(); break;
            case KnownElements.TransformCollection: o = new TransformCollection(); break;
            case KnownElements.TransformConverter: o = new TransformConverter(); break;
            case KnownElements.TransformGroup: o = new TransformGroup(); break;
            case KnownElements.TransformedBitmap: o = new TransformedBitmap(); break;
            case KnownElements.TranslateTransform: o = new TranslateTransform(); break;
            case KnownElements.TranslateTransform3D: o = new TranslateTransform3D(); break;
            case KnownElements.TreeView: o = new TreeView(); break;
            case KnownElements.TreeViewItem: o = new TreeViewItem(); break;
            case KnownElements.Trigger: o = new Trigger(); break;
            case KnownElements.TypeExtension: o = new TypeExtension(); break;
            case KnownElements.TypeTypeConverter: o = new TypeTypeConverter(); break;
            case KnownElements.UIElement: o = new UIElement(); break;
            case KnownElements.UInt16Converter: o = new UInt16Converter(); break;
            case KnownElements.UInt32Converter: o = new UInt32Converter(); break;
            case KnownElements.UInt64Converter: o = new UInt64Converter(); break;
            case KnownElements.UShortIListConverter: o = new UShortIListConverter(); break;
            case KnownElements.Underline: o = new Underline(); break;
            case KnownElements.UniformGrid: o = new UniformGrid(); break;
            case KnownElements.UriTypeConverter: o = new UriTypeConverter(); break;
            case KnownElements.UserControl: o = new UserControl(); break;
            case KnownElements.Vector: o = new Vector(); break;
            case KnownElements.Vector3D: o = new Vector3D(); break;
            case KnownElements.Vector3DAnimation: o = new Vector3DAnimation(); break;
            case KnownElements.Vector3DAnimationUsingKeyFrames: o = new Vector3DAnimationUsingKeyFrames(); break;
            case KnownElements.Vector3DCollection: o = new Vector3DCollection(); break;
            case KnownElements.Vector3DCollectionConverter: o = new Vector3DCollectionConverter(); break;
            case KnownElements.Vector3DConverter: o = new Vector3DConverter(); break;
            case KnownElements.Vector3DKeyFrameCollection: o = new Vector3DKeyFrameCollection(); break;
            case KnownElements.VectorAnimation: o = new VectorAnimation(); break;
            case KnownElements.VectorAnimationUsingKeyFrames: o = new VectorAnimationUsingKeyFrames(); break;
            case KnownElements.VectorCollection: o = new VectorCollection(); break;
            case KnownElements.VectorCollectionConverter: o = new VectorCollectionConverter(); break;
            case KnownElements.VectorConverter: o = new VectorConverter(); break;
            case KnownElements.VectorKeyFrameCollection: o = new VectorKeyFrameCollection(); break;
            case KnownElements.VideoDrawing: o = new VideoDrawing(); break;
            case KnownElements.Viewbox: o = new Viewbox(); break;
            case KnownElements.Viewport3D: o = new Viewport3D(); break;
            case KnownElements.Viewport3DVisual: o = new Viewport3DVisual(); break;
            case KnownElements.VirtualizingStackPanel: o = new VirtualizingStackPanel(); break;
            case KnownElements.VisualBrush: o = new VisualBrush(); break;
            case KnownElements.Window: o = new Window(); break;
            case KnownElements.WmpBitmapEncoder: o = new WmpBitmapEncoder(); break;
            case KnownElements.WrapPanel: o = new WrapPanel(); break;
            case KnownElements.XamlBrushSerializer: o = new XamlBrushSerializer(); break;
            case KnownElements.XamlInt32CollectionSerializer: o = new XamlInt32CollectionSerializer(); break;
            case KnownElements.XamlPathDataSerializer: o = new XamlPathDataSerializer(); break;
            case KnownElements.XamlPoint3DCollectionSerializer: o = new XamlPoint3DCollectionSerializer(); break;
            case KnownElements.XamlPointCollectionSerializer: o = new XamlPointCollectionSerializer(); break;
            case KnownElements.XamlStyleSerializer: o = new XamlStyleSerializer(); break;
            case KnownElements.XamlTemplateSerializer: o = new XamlTemplateSerializer(); break;
            case KnownElements.XamlVector3DCollectionSerializer: o = new XamlVector3DCollectionSerializer(); break;
            case KnownElements.XmlDataProvider: o = new XmlDataProvider(); break;
            case KnownElements.XmlLanguageConverter: o = new XmlLanguageConverter(); break;
            case KnownElements.XmlNamespaceMapping: o = new XmlNamespaceMapping(); break;
            case KnownElements.ZoomPercentageConverter: o = new ZoomPercentageConverter(); break;
        }

        return o;
    }

    internal static DependencyProperty GetKnownDependencyPropertyFromId(KnownProperties knownProperty)
    {
        return knownProperty switch
        {
            KnownProperties.AccessText_Text => AccessText.TextProperty,
            KnownProperties.BeginStoryboard_Storyboard => BeginStoryboard.StoryboardProperty,
            KnownProperties.BitmapEffectGroup_Children => BitmapEffectGroup.ChildrenProperty,
            KnownProperties.Border_Background => Border.BackgroundProperty,
            KnownProperties.Border_BorderBrush => Border.BorderBrushProperty,
            KnownProperties.Border_BorderThickness => Border.BorderThicknessProperty,
            KnownProperties.ButtonBase_Command => ButtonBase.CommandProperty,
            KnownProperties.ButtonBase_CommandParameter => ButtonBase.CommandParameterProperty,
            KnownProperties.ButtonBase_CommandTarget => ButtonBase.CommandTargetProperty,
            KnownProperties.ButtonBase_IsPressed => ButtonBase.IsPressedProperty,
            KnownProperties.ColumnDefinition_MaxWidth => ColumnDefinition.MaxWidthProperty,
            KnownProperties.ColumnDefinition_MinWidth => ColumnDefinition.MinWidthProperty,
            KnownProperties.ColumnDefinition_Width => ColumnDefinition.WidthProperty,
            KnownProperties.ContentControl_Content => ContentControl.ContentProperty,
            KnownProperties.ContentControl_ContentTemplate => ContentControl.ContentTemplateProperty,
            KnownProperties.ContentControl_ContentTemplateSelector => ContentControl.ContentTemplateSelectorProperty,
            KnownProperties.ContentControl_HasContent => ContentControl.HasContentProperty,
            KnownProperties.ContentElement_Focusable => ContentElement.FocusableProperty,
            KnownProperties.ContentPresenter_Content => ContentPresenter.ContentProperty,
            KnownProperties.ContentPresenter_ContentSource => ContentPresenter.ContentSourceProperty,
            KnownProperties.ContentPresenter_ContentTemplate => ContentPresenter.ContentTemplateProperty,
            KnownProperties.ContentPresenter_ContentTemplateSelector =>
                ContentPresenter.ContentTemplateSelectorProperty,
            KnownProperties.ContentPresenter_RecognizesAccessKey => ContentPresenter.RecognizesAccessKeyProperty,
            KnownProperties.Control_Background => Control.BackgroundProperty,
            KnownProperties.Control_BorderBrush => Control.BorderBrushProperty,
            KnownProperties.Control_BorderThickness => Control.BorderThicknessProperty,
            KnownProperties.Control_FontFamily => Control.FontFamilyProperty,
            KnownProperties.Control_FontSize => Control.FontSizeProperty,
            KnownProperties.Control_FontStretch => Control.FontStretchProperty,
            KnownProperties.Control_FontStyle => Control.FontStyleProperty,
            KnownProperties.Control_FontWeight => Control.FontWeightProperty,
            KnownProperties.Control_Foreground => Control.ForegroundProperty,
            KnownProperties.Control_HorizontalContentAlignment => Control.HorizontalContentAlignmentProperty,
            KnownProperties.Control_IsTabStop => Control.IsTabStopProperty,
            KnownProperties.Control_Padding => Control.PaddingProperty,
            KnownProperties.Control_TabIndex => Control.TabIndexProperty,
            KnownProperties.Control_Template => Control.TemplateProperty,
            KnownProperties.Control_VerticalContentAlignment => Control.VerticalContentAlignmentProperty,
            KnownProperties.DockPanel_Dock => DockPanel.DockProperty,
            KnownProperties.DockPanel_LastChildFill => DockPanel.LastChildFillProperty,
            KnownProperties.DocumentViewerBase_Document => DocumentViewerBase.DocumentProperty,
            KnownProperties.DrawingGroup_Children => DrawingGroup.ChildrenProperty,
            KnownProperties.FlowDocumentReader_Document => FlowDocumentReader.DocumentProperty,
            KnownProperties.FlowDocumentScrollViewer_Document => FlowDocumentScrollViewer.DocumentProperty,
            KnownProperties.FrameworkContentElement_Style => FrameworkContentElement.StyleProperty,
            KnownProperties.FrameworkElement_FlowDirection => FrameworkElement.FlowDirectionProperty,
            KnownProperties.FrameworkElement_Height => FrameworkElement.HeightProperty,
            KnownProperties.FrameworkElement_HorizontalAlignment => FrameworkElement.HorizontalAlignmentProperty,
            KnownProperties.FrameworkElement_Margin => FrameworkElement.MarginProperty,
            KnownProperties.FrameworkElement_MaxHeight => FrameworkElement.MaxHeightProperty,
            KnownProperties.FrameworkElement_MaxWidth => FrameworkElement.MaxWidthProperty,
            KnownProperties.FrameworkElement_MinHeight => FrameworkElement.MinHeightProperty,
            KnownProperties.FrameworkElement_MinWidth => FrameworkElement.MinWidthProperty,
            KnownProperties.FrameworkElement_Name => FrameworkElement.NameProperty,
            KnownProperties.FrameworkElement_Style => FrameworkElement.StyleProperty,
            KnownProperties.FrameworkElement_VerticalAlignment => FrameworkElement.VerticalAlignmentProperty,
            KnownProperties.FrameworkElement_Width => FrameworkElement.WidthProperty,
            KnownProperties.GeneralTransformGroup_Children => GeneralTransformGroup.ChildrenProperty,
            KnownProperties.GeometryGroup_Children => GeometryGroup.ChildrenProperty,
            KnownProperties.GradientBrush_GradientStops => GradientBrush.GradientStopsProperty,
            KnownProperties.Grid_Column => Grid.ColumnProperty,
            KnownProperties.Grid_ColumnSpan => Grid.ColumnSpanProperty,
            KnownProperties.Grid_Row => Grid.RowProperty,
            KnownProperties.Grid_RowSpan => Grid.RowSpanProperty,
            KnownProperties.GridViewColumn_Header => GridViewColumn.HeaderProperty,
            KnownProperties.HeaderedContentControl_HasHeader => HeaderedContentControl.HasHeaderProperty,
            KnownProperties.HeaderedContentControl_Header => HeaderedContentControl.HeaderProperty,
            KnownProperties.HeaderedContentControl_HeaderTemplate => HeaderedContentControl.HeaderTemplateProperty,
            KnownProperties.HeaderedContentControl_HeaderTemplateSelector => HeaderedContentControl
                .HeaderTemplateSelectorProperty,
            KnownProperties.HeaderedItemsControl_HasHeader => HeaderedItemsControl.HasHeaderProperty,
            KnownProperties.HeaderedItemsControl_Header => HeaderedItemsControl.HeaderProperty,
            KnownProperties.HeaderedItemsControl_HeaderTemplate => HeaderedItemsControl.HeaderTemplateProperty,
            KnownProperties.HeaderedItemsControl_HeaderTemplateSelector => HeaderedItemsControl
                .HeaderTemplateSelectorProperty,
            KnownProperties.Hyperlink_NavigateUri => Hyperlink.NavigateUriProperty,
            KnownProperties.Image_Source => Image.SourceProperty,
            KnownProperties.Image_Stretch => Image.StretchProperty,
            KnownProperties.ItemsControl_ItemContainerStyle => ItemsControl.ItemContainerStyleProperty,
            KnownProperties.ItemsControl_ItemContainerStyleSelector => ItemsControl.ItemContainerStyleSelectorProperty,
            KnownProperties.ItemsControl_ItemTemplate => ItemsControl.ItemTemplateProperty,
            KnownProperties.ItemsControl_ItemTemplateSelector => ItemsControl.ItemTemplateSelectorProperty,
            KnownProperties.ItemsControl_ItemsPanel => ItemsControl.ItemsPanelProperty,
            KnownProperties.ItemsControl_ItemsSource => ItemsControl.ItemsSourceProperty,
            KnownProperties.MaterialGroup_Children => MaterialGroup.ChildrenProperty,
            KnownProperties.Model3DGroup_Children => Model3DGroup.ChildrenProperty,
            KnownProperties.Page_Content => Page.ContentProperty,
            KnownProperties.Panel_Background => Panel.BackgroundProperty,
            KnownProperties.Path_Data => Path.DataProperty,
            KnownProperties.PathFigure_Segments => PathFigure.SegmentsProperty,
            KnownProperties.PathGeometry_Figures => PathGeometry.FiguresProperty,
            KnownProperties.Popup_Child => Popup.ChildProperty,
            KnownProperties.Popup_IsOpen => Popup.IsOpenProperty,
            KnownProperties.Popup_Placement => Popup.PlacementProperty,
            KnownProperties.Popup_PopupAnimation => Popup.PopupAnimationProperty,
            KnownProperties.RichTextBox_IsReadOnly => RichTextBox.IsReadOnlyProperty,
            KnownProperties.RowDefinition_Height => RowDefinition.HeightProperty,
            KnownProperties.RowDefinition_MaxHeight => RowDefinition.MaxHeightProperty,
            KnownProperties.RowDefinition_MinHeight => RowDefinition.MinHeightProperty,
            KnownProperties.Run_Text => Run.TextProperty,
            KnownProperties.ScrollViewer_CanContentScroll => ScrollViewer.CanContentScrollProperty,
            KnownProperties.ScrollViewer_HorizontalScrollBarVisibility => ScrollViewer
                .HorizontalScrollBarVisibilityProperty,
            KnownProperties.ScrollViewer_VerticalScrollBarVisibility =>
                ScrollViewer.VerticalScrollBarVisibilityProperty,
            KnownProperties.Shape_Fill => Shape.FillProperty,
            KnownProperties.Shape_Stroke => Shape.StrokeProperty,
            KnownProperties.Shape_StrokeThickness => Shape.StrokeThicknessProperty,
            KnownProperties.TextBlock_Background => TextBlock.BackgroundProperty,
            KnownProperties.TextBlock_FontFamily => TextBlock.FontFamilyProperty,
            KnownProperties.TextBlock_FontSize => TextBlock.FontSizeProperty,
            KnownProperties.TextBlock_FontStretch => TextBlock.FontStretchProperty,
            KnownProperties.TextBlock_FontStyle => TextBlock.FontStyleProperty,
            KnownProperties.TextBlock_FontWeight => TextBlock.FontWeightProperty,
            KnownProperties.TextBlock_Foreground => TextBlock.ForegroundProperty,
            KnownProperties.TextBlock_Text => TextBlock.TextProperty,
            KnownProperties.TextBlock_TextDecorations => TextBlock.TextDecorationsProperty,
            KnownProperties.TextBlock_TextTrimming => TextBlock.TextTrimmingProperty,
            KnownProperties.TextBlock_TextWrapping => TextBlock.TextWrappingProperty,
            KnownProperties.TextBox_Text => TextBox.TextProperty,
            KnownProperties.TextBox_IsReadOnly => TextBox.IsReadOnlyProperty,
            KnownProperties.TextElement_Background => TextElement.BackgroundProperty,
            KnownProperties.TextElement_FontFamily => TextElement.FontFamilyProperty,
            KnownProperties.TextElement_FontSize => TextElement.FontSizeProperty,
            KnownProperties.TextElement_FontStretch => TextElement.FontStretchProperty,
            KnownProperties.TextElement_FontStyle => TextElement.FontStyleProperty,
            KnownProperties.TextElement_FontWeight => TextElement.FontWeightProperty,
            KnownProperties.TextElement_Foreground => TextElement.ForegroundProperty,
            KnownProperties.TimelineGroup_Children => TimelineGroup.ChildrenProperty,
            KnownProperties.Track_IsDirectionReversed => Track.IsDirectionReversedProperty,
            KnownProperties.Track_Maximum => Track.MaximumProperty,
            KnownProperties.Track_Minimum => Track.MinimumProperty,
            KnownProperties.Track_Orientation => Track.OrientationProperty,
            KnownProperties.Track_Value => Track.ValueProperty,
            KnownProperties.Track_ViewportSize => Track.ViewportSizeProperty,
            KnownProperties.Transform3DGroup_Children => Transform3DGroup.ChildrenProperty,
            KnownProperties.TransformGroup_Children => TransformGroup.ChildrenProperty,
            KnownProperties.UIElement_ClipToBounds => UIElement.ClipToBoundsProperty,
            KnownProperties.UIElement_Focusable => UIElement.FocusableProperty,
            KnownProperties.UIElement_IsEnabled => UIElement.IsEnabledProperty,
            KnownProperties.UIElement_RenderTransform => UIElement.RenderTransformProperty,
            KnownProperties.UIElement_Visibility => UIElement.VisibilityProperty,
            KnownProperties.Viewport3D_Children => Viewport3D.ChildrenProperty,
            _ => null
        };
    }

    internal static KnownElements GetKnownElementFromKnownCommonProperty(KnownProperties knownProperty)
    {
        return knownProperty switch
        {
            KnownProperties.AccessText_Text => KnownElements.AccessText,
            KnownProperties.AdornedElementPlaceholder_Child => KnownElements.AdornedElementPlaceholder,
            KnownProperties.AdornerDecorator_Child => KnownElements.AdornerDecorator,
            KnownProperties.AnchoredBlock_Blocks => KnownElements.AnchoredBlock,
            KnownProperties.ArrayExtension_Items => KnownElements.ArrayExtension,
            KnownProperties.BeginStoryboard_Storyboard => KnownElements.BeginStoryboard,
            KnownProperties.BitmapEffectGroup_Children => KnownElements.BitmapEffectGroup,
            KnownProperties.BlockUIContainer_Child => KnownElements.BlockUIContainer,
            KnownProperties.Bold_Inlines => KnownElements.Bold,
            KnownProperties.BooleanAnimationUsingKeyFrames_KeyFrames => KnownElements.BooleanAnimationUsingKeyFrames,
            KnownProperties.Border_Background or KnownProperties.Border_BorderBrush
                or KnownProperties.Border_BorderThickness or KnownProperties.Border_Child => KnownElements.Border,
            KnownProperties.BulletDecorator_Child => KnownElements.BulletDecorator,
            KnownProperties.Button_Content => KnownElements.Button,
            KnownProperties.ButtonBase_Command or KnownProperties.ButtonBase_CommandParameter
                or KnownProperties.ButtonBase_CommandTarget or KnownProperties.ButtonBase_Content
                or KnownProperties.ButtonBase_IsPressed => KnownElements.ButtonBase,
            KnownProperties.ByteAnimationUsingKeyFrames_KeyFrames => KnownElements.ByteAnimationUsingKeyFrames,
            KnownProperties.Canvas_Children => KnownElements.Canvas,
            KnownProperties.CharAnimationUsingKeyFrames_KeyFrames => KnownElements.CharAnimationUsingKeyFrames,
            KnownProperties.CheckBox_Content => KnownElements.CheckBox,
            KnownProperties.ColorAnimationUsingKeyFrames_KeyFrames => KnownElements.ColorAnimationUsingKeyFrames,
            KnownProperties.ColumnDefinition_MaxWidth or KnownProperties.ColumnDefinition_MinWidth
                or KnownProperties.ColumnDefinition_Width => KnownElements.ColumnDefinition,
            KnownProperties.ComboBox_Items => KnownElements.ComboBox,
            KnownProperties.ComboBoxItem_Content => KnownElements.ComboBoxItem,
            KnownProperties.ContentControl_Content or KnownProperties.ContentControl_ContentTemplate
                or KnownProperties.ContentControl_ContentTemplateSelector
                or KnownProperties.ContentControl_HasContent => KnownElements.ContentControl,
            KnownProperties.ContentElement_Focusable => KnownElements.ContentElement,
            KnownProperties.ContentPresenter_Content or KnownProperties.ContentPresenter_ContentSource
                or KnownProperties.ContentPresenter_ContentTemplate
                or KnownProperties.ContentPresenter_ContentTemplateSelector
                or KnownProperties.ContentPresenter_RecognizesAccessKey => KnownElements.ContentPresenter,
            KnownProperties.ContextMenu_Items => KnownElements.ContextMenu,
            KnownProperties.Control_Background or KnownProperties.Control_BorderBrush
                or KnownProperties.Control_BorderThickness or KnownProperties.Control_FontFamily
                or KnownProperties.Control_FontSize or KnownProperties.Control_FontStretch
                or KnownProperties.Control_FontStyle or KnownProperties.Control_FontWeight
                or KnownProperties.Control_Foreground or KnownProperties.Control_HorizontalContentAlignment
                or KnownProperties.Control_IsTabStop or KnownProperties.Control_Padding
                or KnownProperties.Control_TabIndex or KnownProperties.Control_Template
                or KnownProperties.Control_VerticalContentAlignment => KnownElements.Control,
            KnownProperties.ControlTemplate_VisualTree => KnownElements.ControlTemplate,
            KnownProperties.DataTemplate_VisualTree => KnownElements.DataTemplate,
            KnownProperties.DataTrigger_Setters => KnownElements.DataTrigger,
            KnownProperties.DecimalAnimationUsingKeyFrames_KeyFrames => KnownElements.DecimalAnimationUsingKeyFrames,
            KnownProperties.Decorator_Child => KnownElements.Decorator,
            KnownProperties.DockPanel_Children or KnownProperties.DockPanel_Dock
                or KnownProperties.DockPanel_LastChildFill => KnownElements.DockPanel,
            KnownProperties.DocumentViewer_Document => KnownElements.DocumentViewer,
            KnownProperties.DocumentViewerBase_Document => KnownElements.DocumentViewerBase,
            KnownProperties.DoubleAnimationUsingKeyFrames_KeyFrames => KnownElements.DoubleAnimationUsingKeyFrames,
            KnownProperties.DrawingGroup_Children => KnownElements.DrawingGroup,
            KnownProperties.EventTrigger_Actions => KnownElements.EventTrigger,
            KnownProperties.Expander_Content => KnownElements.Expander,
            KnownProperties.Figure_Blocks => KnownElements.Figure,
            KnownProperties.FixedDocument_Pages => KnownElements.FixedDocument,
            KnownProperties.FixedDocumentSequence_References => KnownElements.FixedDocumentSequence,
            KnownProperties.FixedPage_Children => KnownElements.FixedPage,
            KnownProperties.Floater_Blocks => KnownElements.Floater,
            KnownProperties.FlowDocument_Blocks => KnownElements.FlowDocument,
            KnownProperties.FlowDocumentPageViewer_Document => KnownElements.FlowDocumentPageViewer,
            KnownProperties.FlowDocumentReader_Document => KnownElements.FlowDocumentReader,
            KnownProperties.FlowDocumentScrollViewer_Document => KnownElements.FlowDocumentScrollViewer,
            KnownProperties.FrameworkContentElement_Style => KnownElements.FrameworkContentElement,
            KnownProperties.FrameworkElement_FlowDirection or KnownProperties.FrameworkElement_Height
                or KnownProperties.FrameworkElement_HorizontalAlignment or KnownProperties.FrameworkElement_Margin
                or KnownProperties.FrameworkElement_MaxHeight or KnownProperties.FrameworkElement_MaxWidth
                or KnownProperties.FrameworkElement_MinHeight or KnownProperties.FrameworkElement_MinWidth
                or KnownProperties.FrameworkElement_Name or KnownProperties.FrameworkElement_Style
                or KnownProperties.FrameworkElement_VerticalAlignment
                or KnownProperties.FrameworkElement_Width => KnownElements.FrameworkElement,
            KnownProperties.FrameworkTemplate_VisualTree => KnownElements.FrameworkTemplate,
            KnownProperties.GeneralTransformGroup_Children => KnownElements.GeneralTransformGroup,
            KnownProperties.GeometryGroup_Children => KnownElements.GeometryGroup,
            KnownProperties.GradientBrush_GradientStops => KnownElements.GradientBrush,
            KnownProperties.Grid_Children or KnownProperties.Grid_Column or KnownProperties.Grid_ColumnSpan
                or KnownProperties.Grid_Row or KnownProperties.Grid_RowSpan => KnownElements.Grid,
            KnownProperties.GridView_Columns => KnownElements.GridView,
            KnownProperties.GridViewColumn_Header => KnownElements.GridViewColumn,
            KnownProperties.GridViewColumnHeader_Content => KnownElements.GridViewColumnHeader,
            KnownProperties.GroupBox_Content => KnownElements.GroupBox,
            KnownProperties.GroupItem_Content => KnownElements.GroupItem,
            KnownProperties.HeaderedContentControl_Content or KnownProperties.HeaderedContentControl_HasHeader
                or KnownProperties.HeaderedContentControl_Header
                or KnownProperties.HeaderedContentControl_HeaderTemplate
                or KnownProperties.HeaderedContentControl_HeaderTemplateSelector =>
                KnownElements.HeaderedContentControl,
            KnownProperties.HeaderedItemsControl_HasHeader or KnownProperties.HeaderedItemsControl_Header
                or KnownProperties.HeaderedItemsControl_HeaderTemplate
                or KnownProperties.HeaderedItemsControl_HeaderTemplateSelector
                or KnownProperties.HeaderedItemsControl_Items => KnownElements.HeaderedItemsControl,
            KnownProperties.HierarchicalDataTemplate_VisualTree => KnownElements.HierarchicalDataTemplate,
            KnownProperties.Hyperlink_Inlines or KnownProperties.Hyperlink_NavigateUri => KnownElements.Hyperlink,
            KnownProperties.Image_Source or KnownProperties.Image_Stretch => KnownElements.Image,
            KnownProperties.InkCanvas_Children => KnownElements.InkCanvas,
            KnownProperties.InkPresenter_Child => KnownElements.InkPresenter,
            KnownProperties.InlineUIContainer_Child => KnownElements.InlineUIContainer,
            KnownProperties.InputScopeName_NameValue => KnownElements.InputScopeName,
            KnownProperties.Int16AnimationUsingKeyFrames_KeyFrames => KnownElements.Int16AnimationUsingKeyFrames,
            KnownProperties.Int32AnimationUsingKeyFrames_KeyFrames => KnownElements.Int32AnimationUsingKeyFrames,
            KnownProperties.Int64AnimationUsingKeyFrames_KeyFrames => KnownElements.Int64AnimationUsingKeyFrames,
            KnownProperties.Italic_Inlines => KnownElements.Italic,
            KnownProperties.ItemsControl_ItemContainerStyle or KnownProperties.ItemsControl_ItemContainerStyleSelector
                or KnownProperties.ItemsControl_ItemTemplate or KnownProperties.ItemsControl_ItemTemplateSelector
                or KnownProperties.ItemsControl_Items or KnownProperties.ItemsControl_ItemsPanel
                or KnownProperties.ItemsControl_ItemsSource => KnownElements.ItemsControl,
            KnownProperties.ItemsPanelTemplate_VisualTree => KnownElements.ItemsPanelTemplate,
            KnownProperties.Label_Content => KnownElements.Label,
            KnownProperties.LinearGradientBrush_GradientStops => KnownElements.LinearGradientBrush,
            KnownProperties.List_ListItems => KnownElements.List,
            KnownProperties.ListBox_Items => KnownElements.ListBox,
            KnownProperties.ListBoxItem_Content => KnownElements.ListBoxItem,
            KnownProperties.ListItem_Blocks => KnownElements.ListItem,
            KnownProperties.ListView_Items => KnownElements.ListView,
            KnownProperties.ListViewItem_Content => KnownElements.ListViewItem,
            KnownProperties.MaterialGroup_Children => KnownElements.MaterialGroup,
            KnownProperties.MatrixAnimationUsingKeyFrames_KeyFrames => KnownElements.MatrixAnimationUsingKeyFrames,
            KnownProperties.Menu_Items => KnownElements.Menu,
            KnownProperties.MenuBase_Items => KnownElements.MenuBase,
            KnownProperties.MenuItem_Items => KnownElements.MenuItem,
            KnownProperties.Model3DGroup_Children => KnownElements.Model3DGroup,
            KnownProperties.ModelVisual3D_Children => KnownElements.ModelVisual3D,
            KnownProperties.MultiBinding_Bindings => KnownElements.MultiBinding,
            KnownProperties.MultiDataTrigger_Setters => KnownElements.MultiDataTrigger,
            KnownProperties.MultiTrigger_Setters => KnownElements.MultiTrigger,
            KnownProperties.ObjectAnimationUsingKeyFrames_KeyFrames => KnownElements.ObjectAnimationUsingKeyFrames,
            KnownProperties.Page_Content => KnownElements.Page,
            KnownProperties.PageContent_Child => KnownElements.PageContent,
            KnownProperties.PageFunctionBase_Content => KnownElements.PageFunctionBase,
            KnownProperties.Panel_Background or KnownProperties.Panel_Children => KnownElements.Panel,
            KnownProperties.Paragraph_Inlines => KnownElements.Paragraph,
            KnownProperties.ParallelTimeline_Children => KnownElements.ParallelTimeline,
            KnownProperties.Path_Data => KnownElements.Path,
            KnownProperties.PathFigure_Segments => KnownElements.PathFigure,
            KnownProperties.PathGeometry_Figures => KnownElements.PathGeometry,
            KnownProperties.Point3DAnimationUsingKeyFrames_KeyFrames => KnownElements.Point3DAnimationUsingKeyFrames,
            KnownProperties.PointAnimationUsingKeyFrames_KeyFrames => KnownElements.PointAnimationUsingKeyFrames,
            KnownProperties.Popup_Child or KnownProperties.Popup_IsOpen or KnownProperties.Popup_Placement
                or KnownProperties.Popup_PopupAnimation => KnownElements.Popup,
            KnownProperties.PriorityBinding_Bindings => KnownElements.PriorityBinding,
            KnownProperties.QuaternionAnimationUsingKeyFrames_KeyFrames => KnownElements
                .QuaternionAnimationUsingKeyFrames,
            KnownProperties.RadialGradientBrush_GradientStops => KnownElements.RadialGradientBrush,
            KnownProperties.RadioButton_Content => KnownElements.RadioButton,
            KnownProperties.RectAnimationUsingKeyFrames_KeyFrames => KnownElements.RectAnimationUsingKeyFrames,
            KnownProperties.RepeatButton_Content => KnownElements.RepeatButton,
            KnownProperties.RichTextBox_Document => KnownElements.RichTextBox,
            KnownProperties.RichTextBox_IsReadOnly => KnownElements.RichTextBox,
            KnownProperties.Rotation3DAnimationUsingKeyFrames_KeyFrames => KnownElements
                .Rotation3DAnimationUsingKeyFrames,
            KnownProperties.RowDefinition_Height or KnownProperties.RowDefinition_MaxHeight
                or KnownProperties.RowDefinition_MinHeight => KnownElements.RowDefinition,
            KnownProperties.Run_Text => KnownElements.Run,
            KnownProperties.ScrollViewer_CanContentScroll or KnownProperties.ScrollViewer_Content
                or KnownProperties.ScrollViewer_HorizontalScrollBarVisibility
                or KnownProperties.ScrollViewer_VerticalScrollBarVisibility => KnownElements.ScrollViewer,
            KnownProperties.Section_Blocks => KnownElements.Section,
            KnownProperties.Selector_Items => KnownElements.Selector,
            KnownProperties.Shape_Fill or KnownProperties.Shape_Stroke or KnownProperties.Shape_StrokeThickness =>
                KnownElements.Shape,
            KnownProperties.SingleAnimationUsingKeyFrames_KeyFrames => KnownElements.SingleAnimationUsingKeyFrames,
            KnownProperties.SizeAnimationUsingKeyFrames_KeyFrames => KnownElements.SizeAnimationUsingKeyFrames,
            KnownProperties.Span_Inlines => KnownElements.Span,
            KnownProperties.StackPanel_Children => KnownElements.StackPanel,
            KnownProperties.StatusBar_Items => KnownElements.StatusBar,
            KnownProperties.StatusBarItem_Content => KnownElements.StatusBarItem,
            KnownProperties.Storyboard_Children => KnownElements.Storyboard,
            KnownProperties.StringAnimationUsingKeyFrames_KeyFrames => KnownElements.StringAnimationUsingKeyFrames,
            KnownProperties.Style_Setters => KnownElements.Style,
            KnownProperties.TabControl_Items => KnownElements.TabControl,
            KnownProperties.TabItem_Content => KnownElements.TabItem,
            KnownProperties.TabPanel_Children => KnownElements.TabPanel,
            KnownProperties.Table_RowGroups => KnownElements.Table,
            KnownProperties.TableCell_Blocks => KnownElements.TableCell,
            KnownProperties.TableRow_Cells => KnownElements.TableRow,
            KnownProperties.TableRowGroup_Rows => KnownElements.TableRowGroup,
            KnownProperties.TextBlock_Background or KnownProperties.TextBlock_FontFamily
                or KnownProperties.TextBlock_FontSize or KnownProperties.TextBlock_FontStretch
                or KnownProperties.TextBlock_FontStyle or KnownProperties.TextBlock_FontWeight
                or KnownProperties.TextBlock_Foreground or KnownProperties.TextBlock_Inlines
                or KnownProperties.TextBlock_Text or KnownProperties.TextBlock_TextDecorations
                or KnownProperties.TextBlock_TextTrimming
                or KnownProperties.TextBlock_TextWrapping => KnownElements.TextBlock,
            KnownProperties.TextBox_Text => KnownElements.TextBox,
            KnownProperties.TextBox_IsReadOnly => KnownElements.TextBox,
            KnownProperties.TextElement_Background or KnownProperties.TextElement_FontFamily
                or KnownProperties.TextElement_FontSize or KnownProperties.TextElement_FontStretch
                or KnownProperties.TextElement_FontStyle or KnownProperties.TextElement_FontWeight
                or KnownProperties.TextElement_Foreground => KnownElements.TextElement,
            KnownProperties.ThicknessAnimationUsingKeyFrames_KeyFrames =>
                KnownElements.ThicknessAnimationUsingKeyFrames,
            KnownProperties.TimelineGroup_Children => KnownElements.TimelineGroup,
            KnownProperties.ToggleButton_Content => KnownElements.ToggleButton,
            KnownProperties.ToolBar_Items => KnownElements.ToolBar,
            KnownProperties.ToolBarOverflowPanel_Children => KnownElements.ToolBarOverflowPanel,
            KnownProperties.ToolBarPanel_Children => KnownElements.ToolBarPanel,
            KnownProperties.ToolBarTray_ToolBars => KnownElements.ToolBarTray,
            KnownProperties.ToolTip_Content => KnownElements.ToolTip,
            KnownProperties.Track_IsDirectionReversed or KnownProperties.Track_Maximum or KnownProperties.Track_Minimum
                or KnownProperties.Track_Orientation or KnownProperties.Track_Value
                or KnownProperties.Track_ViewportSize => KnownElements.Track,
            KnownProperties.Transform3DGroup_Children => KnownElements.Transform3DGroup,
            KnownProperties.TransformGroup_Children => KnownElements.TransformGroup,
            KnownProperties.TreeView_Items => KnownElements.TreeView,
            KnownProperties.TreeViewItem_Items => KnownElements.TreeViewItem,
            KnownProperties.Trigger_Setters => KnownElements.Trigger,
            KnownProperties.UIElement_ClipToBounds or KnownProperties.UIElement_Focusable
                or KnownProperties.UIElement_IsEnabled or KnownProperties.UIElement_RenderTransform
                or KnownProperties.UIElement_Visibility => KnownElements.UIElement,
            KnownProperties.Underline_Inlines => KnownElements.Underline,
            KnownProperties.UniformGrid_Children => KnownElements.UniformGrid,
            KnownProperties.UserControl_Content => KnownElements.UserControl,
            KnownProperties.Vector3DAnimationUsingKeyFrames_KeyFrames => KnownElements.Vector3DAnimationUsingKeyFrames,
            KnownProperties.VectorAnimationUsingKeyFrames_KeyFrames => KnownElements.VectorAnimationUsingKeyFrames,
            KnownProperties.Viewbox_Child => KnownElements.Viewbox,
            KnownProperties.Viewport3D_Children => KnownElements.Viewport3D,
            KnownProperties.Viewport3DVisual_Children => KnownElements.Viewport3DVisual,
            KnownProperties.VirtualizingPanel_Children => KnownElements.VirtualizingPanel,
            KnownProperties.VirtualizingStackPanel_Children => KnownElements.VirtualizingStackPanel,
            KnownProperties.Window_Content => KnownElements.Window,
            KnownProperties.WrapPanel_Children => KnownElements.WrapPanel,
            KnownProperties.XmlDataProvider_XmlSerializer => KnownElements.XmlDataProvider,
            _ => KnownElements.UnknownElement
        };
    }

    // This code 'knows' that all non-DP (clr) KnownProperties are
    // also Content Properties.  As long as that is true there is no
    // need for a second string table, and we can just cross reference.
    internal static string GetKnownClrPropertyNameFromId(KnownProperties knownProperty)
    {
        var knownElement = GetKnownElementFromKnownCommonProperty(knownProperty);
        var name = GetContentPropertyName(knownElement);
        return name;
    }

    // Returns IList interface of the Content Property for the given Element.
    // WARNING can return null if no CPA is defined on the Element, or the CPA does implement IList.
    internal static IList GetCollectionForCPA(object o, KnownElements knownElement)
    {
        // We don't cache because we return the IList of the given object.
        return knownElement switch
        {
            // Panel.Children
            KnownElements.Canvas or KnownElements.DockPanel or KnownElements.Grid or KnownElements.Panel
                or KnownElements.StackPanel or KnownElements.TabPanel or KnownElements.ToolBarOverflowPanel
                or KnownElements.ToolBarPanel or KnownElements.UniformGrid or KnownElements.VirtualizingPanel
                or KnownElements.VirtualizingStackPanel or KnownElements.WrapPanel => (o as Panel).Children,
            // ItemsControl.Items
            KnownElements.ComboBox or KnownElements.ContextMenu or KnownElements.HeaderedItemsControl
                or KnownElements.ItemsControl or KnownElements.ListBox or KnownElements.ListView or KnownElements.Menu
                or KnownElements.MenuBase or KnownElements.MenuItem or KnownElements.Selector or KnownElements.StatusBar
                or KnownElements.TabControl or KnownElements.ToolBar or KnownElements.TreeView
                or KnownElements.TreeViewItem => (o as ItemsControl).Items,
            // Span.Inlines
            KnownElements.Bold or KnownElements.Hyperlink or KnownElements.Italic or KnownElements.Span
                or KnownElements.Underline => (o as Span).Inlines,
            // AnchoredBlock.Blocks
            KnownElements.AnchoredBlock or KnownElements.Figure or KnownElements.Floater => (o as AnchoredBlock).Blocks,
            // GradientBrush.GradientStops
            KnownElements.GradientBrush or KnownElements.LinearGradientBrush or KnownElements.RadialGradientBrush =>
                (o as GradientBrush).GradientStops,
            // TimelineGroup.Children
            KnownElements.ParallelTimeline or KnownElements.Storyboard or KnownElements.TimelineGroup =>
                (o as TimelineGroup).Children,
            // Other
            KnownElements.BitmapEffectGroup => (o as BitmapEffectGroup).Children,
            KnownElements.BooleanAnimationUsingKeyFrames => (o as BooleanAnimationUsingKeyFrames).KeyFrames,
            KnownElements.ByteAnimationUsingKeyFrames => (o as ByteAnimationUsingKeyFrames).KeyFrames,
            KnownElements.CharAnimationUsingKeyFrames => (o as CharAnimationUsingKeyFrames).KeyFrames,
            KnownElements.ColorAnimationUsingKeyFrames => (o as ColorAnimationUsingKeyFrames).KeyFrames,
            KnownElements.DataTrigger => (o as DataTrigger).Setters,
            KnownElements.DecimalAnimationUsingKeyFrames => (o as DecimalAnimationUsingKeyFrames).KeyFrames,
            KnownElements.DoubleAnimationUsingKeyFrames => (o as DoubleAnimationUsingKeyFrames).KeyFrames,
            KnownElements.DrawingGroup => (o as DrawingGroup).Children,
            KnownElements.EventTrigger => (o as EventTrigger).Actions,
            KnownElements.FixedPage => (o as FixedPage).Children,
            KnownElements.FlowDocument => (o as FlowDocument).Blocks,
            KnownElements.GeneralTransformGroup => (o as GeneralTransformGroup).Children,
            KnownElements.GeometryGroup => (o as GeometryGroup).Children,
            KnownElements.GridView => (o as GridView).Columns,
            KnownElements.InkCanvas => (o as InkCanvas).Children,
            KnownElements.Int16AnimationUsingKeyFrames => (o as Int16AnimationUsingKeyFrames).KeyFrames,
            KnownElements.Int32AnimationUsingKeyFrames => (o as Int32AnimationUsingKeyFrames).KeyFrames,
            KnownElements.Int64AnimationUsingKeyFrames => (o as Int64AnimationUsingKeyFrames).KeyFrames,
            KnownElements.List => (o as List).ListItems,
            KnownElements.ListItem => (o as ListItem).Blocks,
            KnownElements.MaterialGroup => (o as MaterialGroup).Children,
            KnownElements.MatrixAnimationUsingKeyFrames => (o as MatrixAnimationUsingKeyFrames).KeyFrames,
            KnownElements.Model3DGroup => (o as Model3DGroup).Children,
            KnownElements.ModelVisual3D => (o as ModelVisual3D).Children,
            KnownElements.MultiBinding => (o as MultiBinding).Bindings,
            KnownElements.MultiDataTrigger => (o as MultiDataTrigger).Setters,
            KnownElements.MultiTrigger => (o as MultiTrigger).Setters,
            KnownElements.ObjectAnimationUsingKeyFrames => (o as ObjectAnimationUsingKeyFrames).KeyFrames,
            KnownElements.Paragraph => (o as Paragraph).Inlines,
            KnownElements.PathFigure => (o as PathFigure).Segments,
            KnownElements.PathGeometry => (o as PathGeometry).Figures,
            KnownElements.Point3DAnimationUsingKeyFrames => (o as Point3DAnimationUsingKeyFrames).KeyFrames,
            KnownElements.PointAnimationUsingKeyFrames => (o as PointAnimationUsingKeyFrames).KeyFrames,
            KnownElements.PriorityBinding => (o as PriorityBinding).Bindings,
            KnownElements.QuaternionAnimationUsingKeyFrames => (o as QuaternionAnimationUsingKeyFrames).KeyFrames,
            KnownElements.RectAnimationUsingKeyFrames => (o as RectAnimationUsingKeyFrames).KeyFrames,
            KnownElements.Rotation3DAnimationUsingKeyFrames => (o as Rotation3DAnimationUsingKeyFrames).KeyFrames,
            KnownElements.Section => (o as Section).Blocks,
            KnownElements.SingleAnimationUsingKeyFrames => (o as SingleAnimationUsingKeyFrames).KeyFrames,
            KnownElements.SizeAnimationUsingKeyFrames => (o as SizeAnimationUsingKeyFrames).KeyFrames,
            KnownElements.StringAnimationUsingKeyFrames => (o as StringAnimationUsingKeyFrames).KeyFrames,
            KnownElements.Style => (o as Style).Setters,
            KnownElements.Table => (o as Table).RowGroups,
            KnownElements.TableCell => (o as TableCell).Blocks,
            KnownElements.TableRow => (o as TableRow).Cells,
            KnownElements.TableRowGroup => (o as TableRowGroup).Rows,
            KnownElements.TextBlock => (o as TextBlock).Inlines,
            KnownElements.ThicknessAnimationUsingKeyFrames => (o as ThicknessAnimationUsingKeyFrames).KeyFrames,
            KnownElements.ToolBarTray => (o as ToolBarTray).ToolBars,
            KnownElements.Transform3DGroup => (o as Transform3DGroup).Children,
            KnownElements.TransformGroup => (o as TransformGroup).Children,
            KnownElements.Trigger => (o as Trigger).Setters,
            KnownElements.Vector3DAnimationUsingKeyFrames => (o as Vector3DAnimationUsingKeyFrames).KeyFrames,
            KnownElements.VectorAnimationUsingKeyFrames => (o as VectorAnimationUsingKeyFrames).KeyFrames,
            KnownElements.Viewport3D => (o as Viewport3D).Children,
            KnownElements.Viewport3DVisual => (o as Viewport3DVisual).Children,
            _ => null
        };
    }
#endif // #if !PBTCOMPILER
}

// Index class for lazy initialization of KnownTypes on the Compiler path.
internal partial class TypeIndexer
{
#if PBTCOMPILER
    private static bool _initialized = false;
    private static Assembly _asmFramework;
    private static Assembly _asmCore;
    private static Assembly _asmBase;

    public void Initialize(Assembly asmFramework, Assembly asmCore, Assembly asmBase)
    {
        // Paramater validation

        Debug.Assert(asmFramework != null, "asmFramework must not be null");
        Debug.Assert(asmCore != null, "asmCore must not be null");
        Debug.Assert(asmBase != null, "asmBase must not be null");

        if (!_initialized)
        {
            _asmFramework = asmFramework;
            _asmCore = asmCore;
            _asmBase = asmBase;
            _initialized = true;
        }
    }

    //  Initialize the Known WCP types from basic WCP assemblies
    private Type InitializeOneType(KnownElements knownElement)
    {
        Type t = null;
        switch(knownElement)
        {
        case KnownElements.FrameworkContentElement: t =
 _asmFramework.GetType("System.Windows.FrameworkContentElement"); break;
        case KnownElements.DefinitionBase: t = _asmFramework.GetType("System.Windows.Controls.DefinitionBase"); break;
        case KnownElements.ColumnDefinition: t =
 _asmFramework.GetType("System.Windows.Controls.ColumnDefinition"); break;
        case KnownElements.RowDefinition: t = _asmFramework.GetType("System.Windows.Controls.RowDefinition"); break;
        case KnownElements.FrameworkElement: t = _asmFramework.GetType("System.Windows.FrameworkElement"); break;
        case KnownElements.Adorner: t = _asmFramework.GetType("System.Windows.Documents.Adorner"); break;
        case KnownElements.Shape: t = _asmFramework.GetType("System.Windows.Shapes.Shape"); break;
        case KnownElements.Panel: t = _asmFramework.GetType("System.Windows.Controls.Panel"); break;
        case KnownElements.Canvas: t = _asmFramework.GetType("System.Windows.Controls.Canvas"); break;
        case KnownElements.JournalEntry: t = _asmFramework.GetType("System.Windows.Navigation.JournalEntry"); break;
        case KnownElements.Control: t = _asmFramework.GetType("System.Windows.Controls.Control"); break;
        case KnownElements.ContentControl: t = _asmFramework.GetType("System.Windows.Controls.ContentControl"); break;
        case KnownElements.Window: t = _asmFramework.GetType("System.Windows.Window"); break;
        case KnownElements.NavigationWindow: t =
 _asmFramework.GetType("System.Windows.Navigation.NavigationWindow"); break;
        case KnownElements.Application: t = _asmFramework.GetType("System.Windows.Application"); break;
        case KnownElements.CollectionView: t = _asmFramework.GetType("System.Windows.Data.CollectionView"); break;
        case KnownElements.StickyNoteControl: t =
 _asmFramework.GetType("System.Windows.Controls.StickyNoteControl"); break;
        case KnownElements.ItemsControl: t = _asmFramework.GetType("System.Windows.Controls.ItemsControl"); break;
        case KnownElements.MenuBase: t = _asmFramework.GetType("System.Windows.Controls.Primitives.MenuBase"); break;
        case KnownElements.ContextMenu: t = _asmFramework.GetType("System.Windows.Controls.ContextMenu"); break;
        case KnownElements.HeaderedItemsControl: t =
 _asmFramework.GetType("System.Windows.Controls.HeaderedItemsControl"); break;
        case KnownElements.MenuItem: t = _asmFramework.GetType("System.Windows.Controls.MenuItem"); break;
        case KnownElements.FlowDocumentScrollViewer: t =
 _asmFramework.GetType("System.Windows.Controls.FlowDocumentScrollViewer"); break;
        case KnownElements.DocumentViewerBase: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.DocumentViewerBase"); break;
        case KnownElements.FlowDocumentPageViewer: t =
 _asmFramework.GetType("System.Windows.Controls.FlowDocumentPageViewer"); break;
        case KnownElements.ResourceKey: t = _asmFramework.GetType("System.Windows.ResourceKey"); break;
        case KnownElements.ComponentResourceKey: t =
 _asmFramework.GetType("System.Windows.ComponentResourceKey"); break;
        case KnownElements.FrameworkTemplate: t = _asmFramework.GetType("System.Windows.FrameworkTemplate"); break;
        case KnownElements.ControlTemplate: t = _asmFramework.GetType("System.Windows.Controls.ControlTemplate"); break;
        case KnownElements.AccessText: t = _asmFramework.GetType("System.Windows.Controls.AccessText"); break;
        case KnownElements.AdornedElementPlaceholder: t =
 _asmFramework.GetType("System.Windows.Controls.AdornedElementPlaceholder"); break;
        case KnownElements.BooleanToVisibilityConverter: t =
 _asmFramework.GetType("System.Windows.Controls.BooleanToVisibilityConverter"); break;
        case KnownElements.Decorator: t = _asmFramework.GetType("System.Windows.Controls.Decorator"); break;
        case KnownElements.Border: t = _asmFramework.GetType("System.Windows.Controls.Border"); break;
        case KnownElements.BorderGapMaskConverter: t =
 _asmFramework.GetType("System.Windows.Controls.BorderGapMaskConverter"); break;
        case KnownElements.ButtonBase: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.ButtonBase"); break;
        case KnownElements.Button: t = _asmFramework.GetType("System.Windows.Controls.Button"); break;
        case KnownElements.ToggleButton: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.ToggleButton"); break;
        case KnownElements.CheckBox: t = _asmFramework.GetType("System.Windows.Controls.CheckBox"); break;
        case KnownElements.Selector: t = _asmFramework.GetType("System.Windows.Controls.Primitives.Selector"); break;
        case KnownElements.ComboBox: t = _asmFramework.GetType("System.Windows.Controls.ComboBox"); break;
        case KnownElements.ListBoxItem: t = _asmFramework.GetType("System.Windows.Controls.ListBoxItem"); break;
        case KnownElements.ComboBoxItem: t = _asmFramework.GetType("System.Windows.Controls.ComboBoxItem"); break;
        case KnownElements.ContentPresenter: t =
 _asmFramework.GetType("System.Windows.Controls.ContentPresenter"); break;
        case KnownElements.DataTemplate: t = _asmFramework.GetType("System.Windows.DataTemplate"); break;
        case KnownElements.ContextMenuService: t =
 _asmFramework.GetType("System.Windows.Controls.ContextMenuService"); break;
        case KnownElements.DockPanel: t = _asmFramework.GetType("System.Windows.Controls.DockPanel"); break;
        case KnownElements.DocumentViewer: t = _asmFramework.GetType("System.Windows.Controls.DocumentViewer"); break;
        case KnownElements.HeaderedContentControl: t =
 _asmFramework.GetType("System.Windows.Controls.HeaderedContentControl"); break;
        case KnownElements.Expander: t = _asmFramework.GetType("System.Windows.Controls.Expander"); break;
        case KnownElements.FlowDocumentReader: t =
 _asmFramework.GetType("System.Windows.Controls.FlowDocumentReader"); break;
        case KnownElements.Frame: t = _asmFramework.GetType("System.Windows.Controls.Frame"); break;
        case KnownElements.Grid: t = _asmFramework.GetType("System.Windows.Controls.Grid"); break;
        case KnownElements.ViewBase: t = _asmFramework.GetType("System.Windows.Controls.ViewBase"); break;
        case KnownElements.GridView: t = _asmFramework.GetType("System.Windows.Controls.GridView"); break;
        case KnownElements.GridViewColumn: t = _asmFramework.GetType("System.Windows.Controls.GridViewColumn"); break;
        case KnownElements.GridViewColumnHeader: t =
 _asmFramework.GetType("System.Windows.Controls.GridViewColumnHeader"); break;
        case KnownElements.GridViewRowPresenterBase: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.GridViewRowPresenterBase"); break;
        case KnownElements.GridViewHeaderRowPresenter: t =
 _asmFramework.GetType("System.Windows.Controls.GridViewHeaderRowPresenter"); break;
        case KnownElements.GridViewRowPresenter: t =
 _asmFramework.GetType("System.Windows.Controls.GridViewRowPresenter"); break;
        case KnownElements.Thumb: t = _asmFramework.GetType("System.Windows.Controls.Primitives.Thumb"); break;
        case KnownElements.GridSplitter: t = _asmFramework.GetType("System.Windows.Controls.GridSplitter"); break;
        case KnownElements.GroupBox: t = _asmFramework.GetType("System.Windows.Controls.GroupBox"); break;
        case KnownElements.GroupItem: t = _asmFramework.GetType("System.Windows.Controls.GroupItem"); break;
        case KnownElements.Image: t = _asmFramework.GetType("System.Windows.Controls.Image"); break;
        case KnownElements.InkCanvas: t = _asmFramework.GetType("System.Windows.Controls.InkCanvas"); break;
        case KnownElements.InkPresenter: t = _asmFramework.GetType("System.Windows.Controls.InkPresenter"); break;
        case KnownElements.ItemCollection: t = _asmFramework.GetType("System.Windows.Controls.ItemCollection"); break;
        case KnownElements.ItemsPanelTemplate: t =
 _asmFramework.GetType("System.Windows.Controls.ItemsPanelTemplate"); break;
        case KnownElements.ItemsPresenter: t = _asmFramework.GetType("System.Windows.Controls.ItemsPresenter"); break;
        case KnownElements.Label: t = _asmFramework.GetType("System.Windows.Controls.Label"); break;
        case KnownElements.ListBox: t = _asmFramework.GetType("System.Windows.Controls.ListBox"); break;
        case KnownElements.ListView: t = _asmFramework.GetType("System.Windows.Controls.ListView"); break;
        case KnownElements.ListViewItem: t = _asmFramework.GetType("System.Windows.Controls.ListViewItem"); break;
        case KnownElements.MediaElement: t = _asmFramework.GetType("System.Windows.Controls.MediaElement"); break;
        case KnownElements.Menu: t = _asmFramework.GetType("System.Windows.Controls.Menu"); break;
        case KnownElements.MenuScrollingVisibilityConverter: t =
 _asmFramework.GetType("System.Windows.Controls.MenuScrollingVisibilityConverter"); break;
        case KnownElements.Page: t = _asmFramework.GetType("System.Windows.Controls.Page"); break;
        case KnownElements.PasswordBox: t = _asmFramework.GetType("System.Windows.Controls.PasswordBox"); break;
        case KnownElements.BulletDecorator: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.BulletDecorator"); break;
        case KnownElements.DocumentPageView: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.DocumentPageView"); break;
        case KnownElements.Popup: t = _asmFramework.GetType("System.Windows.Controls.Primitives.Popup"); break;
        case KnownElements.RangeBase: t = _asmFramework.GetType("System.Windows.Controls.Primitives.RangeBase"); break;
        case KnownElements.RepeatButton: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.RepeatButton"); break;
        case KnownElements.ResizeGrip: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.ResizeGrip"); break;
        case KnownElements.ScrollBar: t = _asmFramework.GetType("System.Windows.Controls.Primitives.ScrollBar"); break;
        case KnownElements.ScrollContentPresenter: t =
 _asmFramework.GetType("System.Windows.Controls.ScrollContentPresenter"); break;
        case KnownElements.StatusBar: t = _asmFramework.GetType("System.Windows.Controls.Primitives.StatusBar"); break;
        case KnownElements.StatusBarItem: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.StatusBarItem"); break;
        case KnownElements.TabPanel: t = _asmFramework.GetType("System.Windows.Controls.Primitives.TabPanel"); break;
        case KnownElements.TextBoxBase: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.TextBoxBase"); break;
        case KnownElements.TickBar: t = _asmFramework.GetType("System.Windows.Controls.Primitives.TickBar"); break;
        case KnownElements.ToolBarOverflowPanel: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.ToolBarOverflowPanel"); break;
        case KnownElements.StackPanel: t = _asmFramework.GetType("System.Windows.Controls.StackPanel"); break;
        case KnownElements.ToolBarPanel: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.ToolBarPanel"); break;
        case KnownElements.Track: t = _asmFramework.GetType("System.Windows.Controls.Primitives.Track"); break;
        case KnownElements.UniformGrid: t =
 _asmFramework.GetType("System.Windows.Controls.Primitives.UniformGrid"); break;
        case KnownElements.ProgressBar: t = _asmFramework.GetType("System.Windows.Controls.ProgressBar"); break;
        case KnownElements.RadioButton: t = _asmFramework.GetType("System.Windows.Controls.RadioButton"); break;
        case KnownElements.RichTextBox: t = _asmFramework.GetType("System.Windows.Controls.RichTextBox"); break;
        case KnownElements.ScrollViewer: t = _asmFramework.GetType("System.Windows.Controls.ScrollViewer"); break;
        case KnownElements.Separator: t = _asmFramework.GetType("System.Windows.Controls.Separator"); break;
        case KnownElements.Slider: t = _asmFramework.GetType("System.Windows.Controls.Slider"); break;
        case KnownElements.TriggerAction: t = _asmFramework.GetType("System.Windows.TriggerAction"); break;
        case KnownElements.SoundPlayerAction: t =
 _asmFramework.GetType("System.Windows.Controls.SoundPlayerAction"); break;
        case KnownElements.SpellCheck: t = _asmFramework.GetType("System.Windows.Controls.SpellCheck"); break;
        case KnownElements.TabControl: t = _asmFramework.GetType("System.Windows.Controls.TabControl"); break;
        case KnownElements.TabItem: t = _asmFramework.GetType("System.Windows.Controls.TabItem"); break;
        case KnownElements.TextBlock: t = _asmFramework.GetType("System.Windows.Controls.TextBlock"); break;
        case KnownElements.TextBox: t = _asmFramework.GetType("System.Windows.Controls.TextBox"); break;
        case KnownElements.TextSearch: t = _asmFramework.GetType("System.Windows.Controls.TextSearch"); break;
        case KnownElements.ToolBar: t = _asmFramework.GetType("System.Windows.Controls.ToolBar"); break;
        case KnownElements.ToolBarTray: t = _asmFramework.GetType("System.Windows.Controls.ToolBarTray"); break;
        case KnownElements.ToolTip: t = _asmFramework.GetType("System.Windows.Controls.ToolTip"); break;
        case KnownElements.ToolTipService: t = _asmFramework.GetType("System.Windows.Controls.ToolTipService"); break;
        case KnownElements.TreeView: t = _asmFramework.GetType("System.Windows.Controls.TreeView"); break;
        case KnownElements.TreeViewItem: t = _asmFramework.GetType("System.Windows.Controls.TreeViewItem"); break;
        case KnownElements.UserControl: t = _asmFramework.GetType("System.Windows.Controls.UserControl"); break;
        case KnownElements.Validation: t = _asmFramework.GetType("System.Windows.Controls.Validation"); break;
        case KnownElements.Viewbox: t = _asmFramework.GetType("System.Windows.Controls.Viewbox"); break;
        case KnownElements.Viewport3D: t = _asmFramework.GetType("System.Windows.Controls.Viewport3D"); break;
        case KnownElements.VirtualizingPanel: t =
 _asmFramework.GetType("System.Windows.Controls.VirtualizingPanel"); break;
        case KnownElements.VirtualizingStackPanel: t =
 _asmFramework.GetType("System.Windows.Controls.VirtualizingStackPanel"); break;
        case KnownElements.WrapPanel: t = _asmFramework.GetType("System.Windows.Controls.WrapPanel"); break;
        case KnownElements.CornerRadius: t = _asmFramework.GetType("System.Windows.CornerRadius"); break;
        case KnownElements.CornerRadiusConverter: t =
 _asmFramework.GetType("System.Windows.CornerRadiusConverter"); break;
        case KnownElements.BindingBase: t = _asmFramework.GetType("System.Windows.Data.BindingBase"); break;
        case KnownElements.Binding: t = _asmFramework.GetType("System.Windows.Data.Binding"); break;
        case KnownElements.BindingExpressionBase: t =
 _asmFramework.GetType("System.Windows.Data.BindingExpressionBase"); break;
        case KnownElements.BindingExpression: t = _asmFramework.GetType("System.Windows.Data.BindingExpression"); break;
        case KnownElements.BindingListCollectionView: t =
 _asmFramework.GetType("System.Windows.Data.BindingListCollectionView"); break;
        case KnownElements.CollectionContainer: t =
 _asmFramework.GetType("System.Windows.Data.CollectionContainer"); break;
        case KnownElements.CollectionViewSource: t =
 _asmFramework.GetType("System.Windows.Data.CollectionViewSource"); break;
        case KnownElements.DataChangedEventManager: t =
 _asmFramework.GetType("System.Windows.Data.DataChangedEventManager"); break;
        case KnownElements.ListCollectionView: t =
 _asmFramework.GetType("System.Windows.Data.ListCollectionView"); break;
        case KnownElements.MultiBinding: t = _asmFramework.GetType("System.Windows.Data.MultiBinding"); break;
        case KnownElements.MultiBindingExpression: t =
 _asmFramework.GetType("System.Windows.Data.MultiBindingExpression"); break;
        case KnownElements.ObjectDataProvider: t =
 _asmFramework.GetType("System.Windows.Data.ObjectDataProvider"); break;
        case KnownElements.PriorityBinding: t = _asmFramework.GetType("System.Windows.Data.PriorityBinding"); break;
        case KnownElements.PriorityBindingExpression: t =
 _asmFramework.GetType("System.Windows.Data.PriorityBindingExpression"); break;
        case KnownElements.RelativeSource: t = _asmFramework.GetType("System.Windows.Data.RelativeSource"); break;
        case KnownElements.XmlDataProvider: t = _asmFramework.GetType("System.Windows.Data.XmlDataProvider"); break;
        case KnownElements.XmlNamespaceMapping: t =
 _asmFramework.GetType("System.Windows.Data.XmlNamespaceMapping"); break;
        case KnownElements.TemplateKey: t = _asmFramework.GetType("System.Windows.TemplateKey"); break;
        case KnownElements.DataTemplateKey: t = _asmFramework.GetType("System.Windows.DataTemplateKey"); break;
        case KnownElements.TriggerBase: t = _asmFramework.GetType("System.Windows.TriggerBase"); break;
        case KnownElements.DataTrigger: t = _asmFramework.GetType("System.Windows.DataTrigger"); break;
        case KnownElements.DialogResultConverter: t =
 _asmFramework.GetType("System.Windows.DialogResultConverter"); break;
        case KnownElements.AdornerDecorator: t =
 _asmFramework.GetType("System.Windows.Documents.AdornerDecorator"); break;
        case KnownElements.AdornerLayer: t = _asmFramework.GetType("System.Windows.Documents.AdornerLayer"); break;
        case KnownElements.TextElement: t = _asmFramework.GetType("System.Windows.Documents.TextElement"); break;
        case KnownElements.Inline: t = _asmFramework.GetType("System.Windows.Documents.Inline"); break;
        case KnownElements.AnchoredBlock: t = _asmFramework.GetType("System.Windows.Documents.AnchoredBlock"); break;
        case KnownElements.Block: t = _asmFramework.GetType("System.Windows.Documents.Block"); break;
        case KnownElements.BlockUIContainer: t =
 _asmFramework.GetType("System.Windows.Documents.BlockUIContainer"); break;
        case KnownElements.Span: t = _asmFramework.GetType("System.Windows.Documents.Span"); break;
        case KnownElements.Bold: t = _asmFramework.GetType("System.Windows.Documents.Bold"); break;
        case KnownElements.DocumentReference: t =
 _asmFramework.GetType("System.Windows.Documents.DocumentReference"); break;
        case KnownElements.FixedDocumentSequence: t =
 _asmFramework.GetType("System.Windows.Documents.FixedDocumentSequence"); break;
        case KnownElements.Figure: t = _asmFramework.GetType("System.Windows.Documents.Figure"); break;
        case KnownElements.FixedDocument: t = _asmFramework.GetType("System.Windows.Documents.FixedDocument"); break;
        case KnownElements.FixedPage: t = _asmFramework.GetType("System.Windows.Documents.FixedPage"); break;
        case KnownElements.Floater: t = _asmFramework.GetType("System.Windows.Documents.Floater"); break;
        case KnownElements.FlowDocument: t = _asmFramework.GetType("System.Windows.Documents.FlowDocument"); break;
        case KnownElements.FrameworkTextComposition: t =
 _asmFramework.GetType("System.Windows.Documents.FrameworkTextComposition"); break;
        case KnownElements.FrameworkRichTextComposition: t =
 _asmFramework.GetType("System.Windows.Documents.FrameworkRichTextComposition"); break;
        case KnownElements.Glyphs: t = _asmFramework.GetType("System.Windows.Documents.Glyphs"); break;
        case KnownElements.Hyperlink: t = _asmFramework.GetType("System.Windows.Documents.Hyperlink"); break;
        case KnownElements.InlineUIContainer: t =
 _asmFramework.GetType("System.Windows.Documents.InlineUIContainer"); break;
        case KnownElements.Italic: t = _asmFramework.GetType("System.Windows.Documents.Italic"); break;
        case KnownElements.LineBreak: t = _asmFramework.GetType("System.Windows.Documents.LineBreak"); break;
        case KnownElements.List: t = _asmFramework.GetType("System.Windows.Documents.List"); break;
        case KnownElements.ListItem: t = _asmFramework.GetType("System.Windows.Documents.ListItem"); break;
        case KnownElements.PageContent: t = _asmFramework.GetType("System.Windows.Documents.PageContent"); break;
        case KnownElements.Paragraph: t = _asmFramework.GetType("System.Windows.Documents.Paragraph"); break;
        case KnownElements.Run: t = _asmFramework.GetType("System.Windows.Documents.Run"); break;
        case KnownElements.Section: t = _asmFramework.GetType("System.Windows.Documents.Section"); break;
        case KnownElements.Table: t = _asmFramework.GetType("System.Windows.Documents.Table"); break;
        case KnownElements.TableCell: t = _asmFramework.GetType("System.Windows.Documents.TableCell"); break;
        case KnownElements.TableColumn: t = _asmFramework.GetType("System.Windows.Documents.TableColumn"); break;
        case KnownElements.TableRow: t = _asmFramework.GetType("System.Windows.Documents.TableRow"); break;
        case KnownElements.TableRowGroup: t = _asmFramework.GetType("System.Windows.Documents.TableRowGroup"); break;
        case KnownElements.Typography: t = _asmFramework.GetType("System.Windows.Documents.Typography"); break;
        case KnownElements.Underline: t = _asmFramework.GetType("System.Windows.Documents.Underline"); break;
        case KnownElements.ZoomPercentageConverter: t =
 _asmFramework.GetType("System.Windows.Documents.ZoomPercentageConverter"); break;
        case KnownElements.DynamicResourceExtension: t =
 _asmFramework.GetType("System.Windows.DynamicResourceExtension"); break;
        case KnownElements.DynamicResourceExtensionConverter: t =
 _asmFramework.GetType("System.Windows.DynamicResourceExtensionConverter"); break;
        case KnownElements.SetterBase: t = _asmFramework.GetType("System.Windows.SetterBase"); break;
        case KnownElements.EventSetter: t = _asmFramework.GetType("System.Windows.EventSetter"); break;
        case KnownElements.EventTrigger: t = _asmFramework.GetType("System.Windows.EventTrigger"); break;
        case KnownElements.FigureLength: t = _asmFramework.GetType("System.Windows.FigureLength"); break;
        case KnownElements.FigureLengthConverter: t =
 _asmFramework.GetType("System.Windows.FigureLengthConverter"); break;
        case KnownElements.FontSizeConverter: t = _asmFramework.GetType("System.Windows.FontSizeConverter"); break;
        case KnownElements.GridLength: t = _asmFramework.GetType("System.Windows.GridLength"); break;
        case KnownElements.GridLengthConverter: t = _asmFramework.GetType("System.Windows.GridLengthConverter"); break;
        case KnownElements.HierarchicalDataTemplate: t =
 _asmFramework.GetType("System.Windows.HierarchicalDataTemplate"); break;
        case KnownElements.LengthConverter: t = _asmFramework.GetType("System.Windows.LengthConverter"); break;
        case KnownElements.Localization: t = _asmFramework.GetType("System.Windows.Localization"); break;
        case KnownElements.LostFocusEventManager: t =
 _asmFramework.GetType("System.Windows.LostFocusEventManager"); break;
        case KnownElements.BeginStoryboard: t =
 _asmFramework.GetType("System.Windows.Media.Animation.BeginStoryboard"); break;
        case KnownElements.ControllableStoryboardAction: t =
 _asmFramework.GetType("System.Windows.Media.Animation.ControllableStoryboardAction"); break;
        case KnownElements.PauseStoryboard: t =
 _asmFramework.GetType("System.Windows.Media.Animation.PauseStoryboard"); break;
        case KnownElements.RemoveStoryboard: t =
 _asmFramework.GetType("System.Windows.Media.Animation.RemoveStoryboard"); break;
        case KnownElements.ResumeStoryboard: t =
 _asmFramework.GetType("System.Windows.Media.Animation.ResumeStoryboard"); break;
        case KnownElements.SeekStoryboard: t =
 _asmFramework.GetType("System.Windows.Media.Animation.SeekStoryboard"); break;
        case KnownElements.SetStoryboardSpeedRatio: t =
 _asmFramework.GetType("System.Windows.Media.Animation.SetStoryboardSpeedRatio"); break;
        case KnownElements.SkipStoryboardToFill: t =
 _asmFramework.GetType("System.Windows.Media.Animation.SkipStoryboardToFill"); break;
        case KnownElements.StopStoryboard: t =
 _asmFramework.GetType("System.Windows.Media.Animation.StopStoryboard"); break;
        case KnownElements.Storyboard: t = _asmFramework.GetType("System.Windows.Media.Animation.Storyboard"); break;
        case KnownElements.ThicknessKeyFrame: t =
 _asmFramework.GetType("System.Windows.Media.Animation.ThicknessKeyFrame"); break;
        case KnownElements.DiscreteThicknessKeyFrame: t =
 _asmFramework.GetType("System.Windows.Media.Animation.DiscreteThicknessKeyFrame"); break;
        case KnownElements.LinearThicknessKeyFrame: t =
 _asmFramework.GetType("System.Windows.Media.Animation.LinearThicknessKeyFrame"); break;
        case KnownElements.SplineThicknessKeyFrame: t =
 _asmFramework.GetType("System.Windows.Media.Animation.SplineThicknessKeyFrame"); break;
        case KnownElements.ThicknessAnimationBase: t =
 _asmFramework.GetType("System.Windows.Media.Animation.ThicknessAnimationBase"); break;
        case KnownElements.ThicknessAnimation: t =
 _asmFramework.GetType("System.Windows.Media.Animation.ThicknessAnimation"); break;
        case KnownElements.ThicknessAnimationUsingKeyFrames: t =
 _asmFramework.GetType("System.Windows.Media.Animation.ThicknessAnimationUsingKeyFrames"); break;
        case KnownElements.ThicknessKeyFrameCollection: t =
 _asmFramework.GetType("System.Windows.Media.Animation.ThicknessKeyFrameCollection"); break;
        case KnownElements.MultiDataTrigger: t = _asmFramework.GetType("System.Windows.MultiDataTrigger"); break;
        case KnownElements.MultiTrigger: t = _asmFramework.GetType("System.Windows.MultiTrigger"); break;
        case KnownElements.NameScope: t = _asmFramework.GetType("System.Windows.NameScope"); break;
        case KnownElements.JournalEntryListConverter: t =
 _asmFramework.GetType("System.Windows.Navigation.JournalEntryListConverter"); break;
        case KnownElements.JournalEntryUnifiedViewConverter: t =
 _asmFramework.GetType("System.Windows.Navigation.JournalEntryUnifiedViewConverter"); break;
        case KnownElements.PageFunctionBase: t =
 _asmFramework.GetType("System.Windows.Navigation.PageFunctionBase"); break;
        case KnownElements.NullableBoolConverter: t =
 _asmFramework.GetType("System.Windows.NullableBoolConverter"); break;
        case KnownElements.PropertyPath: t = _asmFramework.GetType("System.Windows.PropertyPath"); break;
        case KnownElements.PropertyPathConverter: t =
 _asmFramework.GetType("System.Windows.PropertyPathConverter"); break;
        case KnownElements.ResourceDictionary: t = _asmFramework.GetType("System.Windows.ResourceDictionary"); break;
        case KnownElements.ColorConvertedBitmapExtension: t =
 _asmFramework.GetType("System.Windows.ColorConvertedBitmapExtension"); break;
        case KnownElements.StaticResourceExtension: t =
 _asmFramework.GetType("System.Windows.StaticResourceExtension"); break;
        case KnownElements.Setter: t = _asmFramework.GetType("System.Windows.Setter"); break;
        case KnownElements.Ellipse: t = _asmFramework.GetType("System.Windows.Shapes.Ellipse"); break;
        case KnownElements.Line: t = _asmFramework.GetType("System.Windows.Shapes.Line"); break;
        case KnownElements.Path: t = _asmFramework.GetType("System.Windows.Shapes.Path"); break;
        case KnownElements.Polygon: t = _asmFramework.GetType("System.Windows.Shapes.Polygon"); break;
        case KnownElements.Polyline: t = _asmFramework.GetType("System.Windows.Shapes.Polyline"); break;
        case KnownElements.Rectangle: t = _asmFramework.GetType("System.Windows.Shapes.Rectangle"); break;
        case KnownElements.Style: t = _asmFramework.GetType("System.Windows.Style"); break;
        case KnownElements.TemplateBindingExpression: t =
 _asmFramework.GetType("System.Windows.TemplateBindingExpression"); break;
        case KnownElements.TemplateBindingExpressionConverter: t =
 _asmFramework.GetType("System.Windows.TemplateBindingExpressionConverter"); break;
        case KnownElements.TemplateBindingExtension: t =
 _asmFramework.GetType("System.Windows.TemplateBindingExtension"); break;
        case KnownElements.TemplateBindingExtensionConverter: t =
 _asmFramework.GetType("System.Windows.TemplateBindingExtensionConverter"); break;
        case KnownElements.ThemeDictionaryExtension: t =
 _asmFramework.GetType("System.Windows.ThemeDictionaryExtension"); break;
        case KnownElements.Thickness: t = _asmFramework.GetType("System.Windows.Thickness"); break;
        case KnownElements.ThicknessConverter: t = _asmFramework.GetType("System.Windows.ThicknessConverter"); break;
        case KnownElements.Trigger: t = _asmFramework.GetType("System.Windows.Trigger"); break;
        case KnownElements.BaseIListConverter: t =
 _asmCore.GetType("System.Windows.Media.Converters.BaseIListConverter"); break;
        case KnownElements.DoubleIListConverter: t =
 _asmCore.GetType("System.Windows.Media.Converters.DoubleIListConverter"); break;
        case KnownElements.UShortIListConverter: t =
 _asmCore.GetType("System.Windows.Media.Converters.UShortIListConverter"); break;
        case KnownElements.BoolIListConverter: t =
 _asmCore.GetType("System.Windows.Media.Converters.BoolIListConverter"); break;
        case KnownElements.PointIListConverter: t =
 _asmCore.GetType("System.Windows.Media.Converters.PointIListConverter"); break;
        case KnownElements.CharIListConverter: t =
 _asmCore.GetType("System.Windows.Media.Converters.CharIListConverter"); break;
        case KnownElements.Visual: t = _asmCore.GetType("System.Windows.Media.Visual"); break;
        case KnownElements.ContainerVisual: t = _asmCore.GetType("System.Windows.Media.ContainerVisual"); break;
        case KnownElements.DrawingVisual: t = _asmCore.GetType("System.Windows.Media.DrawingVisual"); break;
        case KnownElements.StreamGeometryContext: t =
 _asmCore.GetType("System.Windows.Media.StreamGeometryContext"); break;
        case KnownElements.Animatable: t = _asmCore.GetType("System.Windows.Media.Animation.Animatable"); break;
        case KnownElements.GeneralTransform: t = _asmCore.GetType("System.Windows.Media.GeneralTransform"); break;
        case KnownElements.ContentElement: t = _asmCore.GetType("System.Windows.ContentElement"); break;
        case KnownElements.CultureInfoIetfLanguageTagConverter: t =
 _asmCore.GetType("System.Windows.CultureInfoIetfLanguageTagConverter"); break;
        case KnownElements.Duration: t = _asmCore.GetType("System.Windows.Duration"); break;
        case KnownElements.DurationConverter: t = _asmCore.GetType("System.Windows.DurationConverter"); break;
        case KnownElements.FontStyle: t = _asmCore.GetType("System.Windows.FontStyle"); break;
        case KnownElements.FontStyleConverter: t = _asmCore.GetType("System.Windows.FontStyleConverter"); break;
        case KnownElements.FontStretch: t = _asmCore.GetType("System.Windows.FontStretch"); break;
        case KnownElements.FontStretchConverter: t = _asmCore.GetType("System.Windows.FontStretchConverter"); break;
        case KnownElements.FontWeight: t = _asmCore.GetType("System.Windows.FontWeight"); break;
        case KnownElements.FontWeightConverter: t = _asmCore.GetType("System.Windows.FontWeightConverter"); break;
        case KnownElements.UIElement: t = _asmCore.GetType("System.Windows.UIElement"); break;
        case KnownElements.Visual3D: t = _asmCore.GetType("System.Windows.Media.Media3D.Visual3D"); break;
        case KnownElements.RoutedEvent: t = _asmCore.GetType("System.Windows.RoutedEvent"); break;
        case KnownElements.TextDecoration: t = _asmCore.GetType("System.Windows.TextDecoration"); break;
        case KnownElements.TextDecorationCollection: t =
 _asmCore.GetType("System.Windows.TextDecorationCollection"); break;
        case KnownElements.TextDecorationCollectionConverter: t =
 _asmCore.GetType("System.Windows.TextDecorationCollectionConverter"); break;
        case KnownElements.GestureRecognizer: t = _asmCore.GetType("System.Windows.Ink.GestureRecognizer"); break;
        case KnownElements.StrokeCollection: t = _asmCore.GetType("System.Windows.Ink.StrokeCollection"); break;
        case KnownElements.StrokeCollectionConverter: t =
 _asmCore.GetType("System.Windows.StrokeCollectionConverter"); break;
        case KnownElements.InputDevice: t = _asmCore.GetType("System.Windows.Input.InputDevice"); break;
        case KnownElements.ICommand: t = _asmCore.GetType("System.Windows.Input.ICommand"); break;
        case KnownElements.InputBinding: t = _asmCore.GetType("System.Windows.Input.InputBinding"); break;
        case KnownElements.KeyBinding: t = _asmCore.GetType("System.Windows.Input.KeyBinding"); break;
        case KnownElements.KeyGesture: t = _asmCore.GetType("System.Windows.Input.KeyGesture"); break;
        case KnownElements.KeyGestureConverter: t = _asmCore.GetType("System.Windows.Input.KeyGestureConverter"); break;
        case KnownElements.MouseActionConverter: t =
 _asmCore.GetType("System.Windows.Input.MouseActionConverter"); break;
        case KnownElements.MouseBinding: t = _asmCore.GetType("System.Windows.Input.MouseBinding"); break;
        case KnownElements.MouseGesture: t = _asmCore.GetType("System.Windows.Input.MouseGesture"); break;
        case KnownElements.MouseGestureConverter: t =
 _asmCore.GetType("System.Windows.Input.MouseGestureConverter"); break;
        case KnownElements.RoutedCommand: t = _asmCore.GetType("System.Windows.Input.RoutedCommand"); break;
        case KnownElements.RoutedUICommand: t = _asmCore.GetType("System.Windows.Input.RoutedUICommand"); break;
        case KnownElements.Cursor: t = _asmCore.GetType("System.Windows.Input.Cursor"); break;
        case KnownElements.CursorConverter: t = _asmCore.GetType("System.Windows.Input.CursorConverter"); break;
        case KnownElements.TextComposition: t = _asmCore.GetType("System.Windows.Input.TextComposition"); break;
        case KnownElements.FocusManager: t = _asmCore.GetType("System.Windows.Input.FocusManager"); break;
        case KnownElements.InputLanguageManager: t =
 _asmCore.GetType("System.Windows.Input.InputLanguageManager"); break;
        case KnownElements.InputManager: t = _asmCore.GetType("System.Windows.Input.InputManager"); break;
        case KnownElements.InputMethod: t = _asmCore.GetType("System.Windows.Input.InputMethod"); break;
        case KnownElements.InputScope: t = _asmCore.GetType("System.Windows.Input.InputScope"); break;
        case KnownElements.InputScopeName: t = _asmCore.GetType("System.Windows.Input.InputScopeName"); break;
        case KnownElements.InputScopeConverter: t = _asmCore.GetType("System.Windows.Input.InputScopeConverter"); break;
        case KnownElements.InputScopeNameConverter: t =
 _asmCore.GetType("System.Windows.Input.InputScopeNameConverter"); break;
        case KnownElements.KeyboardDevice: t = _asmCore.GetType("System.Windows.Input.KeyboardDevice"); break;
        case KnownElements.MouseDevice: t = _asmCore.GetType("System.Windows.Input.MouseDevice"); break;
        case KnownElements.HostVisual: t = _asmCore.GetType("System.Windows.Media.HostVisual"); break;
        case KnownElements.Stylus: t = _asmCore.GetType("System.Windows.Input.Stylus"); break;
        case KnownElements.StylusDevice: t = _asmCore.GetType("System.Windows.Input.StylusDevice"); break;
        case KnownElements.TabletDevice: t = _asmCore.GetType("System.Windows.Input.TabletDevice"); break;
        case KnownElements.TextCompositionManager: t =
 _asmCore.GetType("System.Windows.Input.TextCompositionManager"); break;
        case KnownElements.CompositionTarget: t = _asmCore.GetType("System.Windows.Media.CompositionTarget"); break;
        case KnownElements.PresentationSource: t = _asmCore.GetType("System.Windows.PresentationSource"); break;
        case KnownElements.Clock: t = _asmCore.GetType("System.Windows.Media.Animation.Clock"); break;
        case KnownElements.AnimationClock: t = _asmCore.GetType("System.Windows.Media.Animation.AnimationClock"); break;
        case KnownElements.Timeline: t = _asmCore.GetType("System.Windows.Media.Animation.Timeline"); break;
        case KnownElements.AnimationTimeline: t =
 _asmCore.GetType("System.Windows.Media.Animation.AnimationTimeline"); break;
        case KnownElements.ClockController: t =
 _asmCore.GetType("System.Windows.Media.Animation.ClockController"); break;
        case KnownElements.ClockGroup: t = _asmCore.GetType("System.Windows.Media.Animation.ClockGroup"); break;
        case KnownElements.DoubleAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.DoubleAnimationBase"); break;
        case KnownElements.DoubleAnimationUsingPath: t =
 _asmCore.GetType("System.Windows.Media.Animation.DoubleAnimationUsingPath"); break;
        case KnownElements.BooleanAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.BooleanAnimationBase"); break;
        case KnownElements.BooleanAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.BooleanAnimationUsingKeyFrames"); break;
        case KnownElements.BooleanKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.BooleanKeyFrameCollection"); break;
        case KnownElements.ByteAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.ByteAnimationBase"); break;
        case KnownElements.ByteAnimation: t = _asmCore.GetType("System.Windows.Media.Animation.ByteAnimation"); break;
        case KnownElements.ByteAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.ByteAnimationUsingKeyFrames"); break;
        case KnownElements.ByteKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.ByteKeyFrameCollection"); break;
        case KnownElements.CharAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.CharAnimationBase"); break;
        case KnownElements.CharAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.CharAnimationUsingKeyFrames"); break;
        case KnownElements.CharKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.CharKeyFrameCollection"); break;
        case KnownElements.ColorAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.ColorAnimationBase"); break;
        case KnownElements.ColorAnimation: t = _asmCore.GetType("System.Windows.Media.Animation.ColorAnimation"); break;
        case KnownElements.ColorAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.ColorAnimationUsingKeyFrames"); break;
        case KnownElements.ColorKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.ColorKeyFrameCollection"); break;
        case KnownElements.DecimalAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.DecimalAnimationBase"); break;
        case KnownElements.DecimalAnimation: t =
 _asmCore.GetType("System.Windows.Media.Animation.DecimalAnimation"); break;
        case KnownElements.DecimalAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.DecimalAnimationUsingKeyFrames"); break;
        case KnownElements.DecimalKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.DecimalKeyFrameCollection"); break;
        case KnownElements.BooleanKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.BooleanKeyFrame"); break;
        case KnownElements.DiscreteBooleanKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteBooleanKeyFrame"); break;
        case KnownElements.ByteKeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.ByteKeyFrame"); break;
        case KnownElements.DiscreteByteKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteByteKeyFrame"); break;
        case KnownElements.CharKeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.CharKeyFrame"); break;
        case KnownElements.DiscreteCharKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteCharKeyFrame"); break;
        case KnownElements.ColorKeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.ColorKeyFrame"); break;
        case KnownElements.DiscreteColorKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteColorKeyFrame"); break;
        case KnownElements.DecimalKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DecimalKeyFrame"); break;
        case KnownElements.DiscreteDecimalKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteDecimalKeyFrame"); break;
        case KnownElements.DoubleKeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.DoubleKeyFrame"); break;
        case KnownElements.DiscreteDoubleKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteDoubleKeyFrame"); break;
        case KnownElements.Int16KeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.Int16KeyFrame"); break;
        case KnownElements.DiscreteInt16KeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteInt16KeyFrame"); break;
        case KnownElements.Int32KeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.Int32KeyFrame"); break;
        case KnownElements.DiscreteInt32KeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteInt32KeyFrame"); break;
        case KnownElements.Int64KeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.Int64KeyFrame"); break;
        case KnownElements.DiscreteInt64KeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteInt64KeyFrame"); break;
        case KnownElements.MatrixKeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.MatrixKeyFrame"); break;
        case KnownElements.DiscreteMatrixKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteMatrixKeyFrame"); break;
        case KnownElements.ObjectKeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.ObjectKeyFrame"); break;
        case KnownElements.DiscreteObjectKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteObjectKeyFrame"); break;
        case KnownElements.PointKeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.PointKeyFrame"); break;
        case KnownElements.DiscretePointKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscretePointKeyFrame"); break;
        case KnownElements.Point3DKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.Point3DKeyFrame"); break;
        case KnownElements.DiscretePoint3DKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscretePoint3DKeyFrame"); break;
        case KnownElements.QuaternionKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.QuaternionKeyFrame"); break;
        case KnownElements.DiscreteQuaternionKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteQuaternionKeyFrame"); break;
        case KnownElements.Rotation3DKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.Rotation3DKeyFrame"); break;
        case KnownElements.DiscreteRotation3DKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteRotation3DKeyFrame"); break;
        case KnownElements.RectKeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.RectKeyFrame"); break;
        case KnownElements.DiscreteRectKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteRectKeyFrame"); break;
        case KnownElements.SingleKeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.SingleKeyFrame"); break;
        case KnownElements.DiscreteSingleKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteSingleKeyFrame"); break;
        case KnownElements.SizeKeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.SizeKeyFrame"); break;
        case KnownElements.DiscreteSizeKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteSizeKeyFrame"); break;
        case KnownElements.StringKeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.StringKeyFrame"); break;
        case KnownElements.DiscreteStringKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteStringKeyFrame"); break;
        case KnownElements.VectorKeyFrame: t = _asmCore.GetType("System.Windows.Media.Animation.VectorKeyFrame"); break;
        case KnownElements.DiscreteVectorKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteVectorKeyFrame"); break;
        case KnownElements.Vector3DKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.Vector3DKeyFrame"); break;
        case KnownElements.DiscreteVector3DKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.DiscreteVector3DKeyFrame"); break;
        case KnownElements.DoubleAnimation: t =
 _asmCore.GetType("System.Windows.Media.Animation.DoubleAnimation"); break;
        case KnownElements.DoubleAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.DoubleAnimationUsingKeyFrames"); break;
        case KnownElements.DoubleKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.DoubleKeyFrameCollection"); break;
        case KnownElements.Int16AnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.Int16AnimationBase"); break;
        case KnownElements.Int16Animation: t = _asmCore.GetType("System.Windows.Media.Animation.Int16Animation"); break;
        case KnownElements.Int16AnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.Int16AnimationUsingKeyFrames"); break;
        case KnownElements.Int16KeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.Int16KeyFrameCollection"); break;
        case KnownElements.Int32AnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.Int32AnimationBase"); break;
        case KnownElements.Int32Animation: t = _asmCore.GetType("System.Windows.Media.Animation.Int32Animation"); break;
        case KnownElements.Int32AnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.Int32AnimationUsingKeyFrames"); break;
        case KnownElements.Int32KeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.Int32KeyFrameCollection"); break;
        case KnownElements.Int64AnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.Int64AnimationBase"); break;
        case KnownElements.Int64Animation: t = _asmCore.GetType("System.Windows.Media.Animation.Int64Animation"); break;
        case KnownElements.Int64AnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.Int64AnimationUsingKeyFrames"); break;
        case KnownElements.Int64KeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.Int64KeyFrameCollection"); break;
        case KnownElements.LinearByteKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearByteKeyFrame"); break;
        case KnownElements.LinearColorKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearColorKeyFrame"); break;
        case KnownElements.LinearDecimalKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearDecimalKeyFrame"); break;
        case KnownElements.LinearDoubleKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearDoubleKeyFrame"); break;
        case KnownElements.LinearInt16KeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearInt16KeyFrame"); break;
        case KnownElements.LinearInt32KeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearInt32KeyFrame"); break;
        case KnownElements.LinearInt64KeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearInt64KeyFrame"); break;
        case KnownElements.LinearPointKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearPointKeyFrame"); break;
        case KnownElements.LinearPoint3DKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearPoint3DKeyFrame"); break;
        case KnownElements.LinearQuaternionKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearQuaternionKeyFrame"); break;
        case KnownElements.LinearRotation3DKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearRotation3DKeyFrame"); break;
        case KnownElements.LinearRectKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearRectKeyFrame"); break;
        case KnownElements.LinearSingleKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearSingleKeyFrame"); break;
        case KnownElements.LinearSizeKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearSizeKeyFrame"); break;
        case KnownElements.LinearVectorKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearVectorKeyFrame"); break;
        case KnownElements.LinearVector3DKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.LinearVector3DKeyFrame"); break;
        case KnownElements.MatrixAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.MatrixAnimationBase"); break;
        case KnownElements.MatrixAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.MatrixAnimationUsingKeyFrames"); break;
        case KnownElements.MatrixKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.MatrixKeyFrameCollection"); break;
        case KnownElements.ObjectAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.ObjectAnimationBase"); break;
        case KnownElements.ObjectAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.ObjectAnimationUsingKeyFrames"); break;
        case KnownElements.ObjectKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.ObjectKeyFrameCollection"); break;
        case KnownElements.TimelineGroup: t = _asmCore.GetType("System.Windows.Media.Animation.TimelineGroup"); break;
        case KnownElements.ParallelTimeline: t =
 _asmCore.GetType("System.Windows.Media.Animation.ParallelTimeline"); break;
        case KnownElements.Point3DAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.Point3DAnimationBase"); break;
        case KnownElements.Point3DAnimation: t =
 _asmCore.GetType("System.Windows.Media.Animation.Point3DAnimation"); break;
        case KnownElements.Point3DAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.Point3DAnimationUsingKeyFrames"); break;
        case KnownElements.Point3DKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.Point3DKeyFrameCollection"); break;
        case KnownElements.PointAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.PointAnimationBase"); break;
        case KnownElements.PointAnimation: t = _asmCore.GetType("System.Windows.Media.Animation.PointAnimation"); break;
        case KnownElements.PointAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.PointAnimationUsingKeyFrames"); break;
        case KnownElements.PointKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.PointKeyFrameCollection"); break;
        case KnownElements.QuaternionAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.QuaternionAnimationBase"); break;
        case KnownElements.QuaternionAnimation: t =
 _asmCore.GetType("System.Windows.Media.Animation.QuaternionAnimation"); break;
        case KnownElements.QuaternionAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.QuaternionAnimationUsingKeyFrames"); break;
        case KnownElements.QuaternionKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.QuaternionKeyFrameCollection"); break;
        case KnownElements.RectAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.RectAnimationBase"); break;
        case KnownElements.RectAnimation: t = _asmCore.GetType("System.Windows.Media.Animation.RectAnimation"); break;
        case KnownElements.RectAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.RectAnimationUsingKeyFrames"); break;
        case KnownElements.RectKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.RectKeyFrameCollection"); break;
        case KnownElements.Rotation3DAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.Rotation3DAnimationBase"); break;
        case KnownElements.Rotation3DAnimation: t =
 _asmCore.GetType("System.Windows.Media.Animation.Rotation3DAnimation"); break;
        case KnownElements.Rotation3DAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.Rotation3DAnimationUsingKeyFrames"); break;
        case KnownElements.Rotation3DKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.Rotation3DKeyFrameCollection"); break;
        case KnownElements.SingleAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.SingleAnimationBase"); break;
        case KnownElements.SingleAnimation: t =
 _asmCore.GetType("System.Windows.Media.Animation.SingleAnimation"); break;
        case KnownElements.SingleAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.SingleAnimationUsingKeyFrames"); break;
        case KnownElements.SingleKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.SingleKeyFrameCollection"); break;
        case KnownElements.SizeAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.SizeAnimationBase"); break;
        case KnownElements.SizeAnimation: t = _asmCore.GetType("System.Windows.Media.Animation.SizeAnimation"); break;
        case KnownElements.SizeAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.SizeAnimationUsingKeyFrames"); break;
        case KnownElements.SizeKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.SizeKeyFrameCollection"); break;
        case KnownElements.SplineByteKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineByteKeyFrame"); break;
        case KnownElements.SplineColorKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineColorKeyFrame"); break;
        case KnownElements.SplineDecimalKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineDecimalKeyFrame"); break;
        case KnownElements.SplineDoubleKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineDoubleKeyFrame"); break;
        case KnownElements.SplineInt16KeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineInt16KeyFrame"); break;
        case KnownElements.SplineInt32KeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineInt32KeyFrame"); break;
        case KnownElements.SplineInt64KeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineInt64KeyFrame"); break;
        case KnownElements.SplinePointKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplinePointKeyFrame"); break;
        case KnownElements.SplinePoint3DKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplinePoint3DKeyFrame"); break;
        case KnownElements.SplineQuaternionKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineQuaternionKeyFrame"); break;
        case KnownElements.SplineRotation3DKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineRotation3DKeyFrame"); break;
        case KnownElements.SplineRectKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineRectKeyFrame"); break;
        case KnownElements.SplineSingleKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineSingleKeyFrame"); break;
        case KnownElements.SplineSizeKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineSizeKeyFrame"); break;
        case KnownElements.SplineVectorKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineVectorKeyFrame"); break;
        case KnownElements.SplineVector3DKeyFrame: t =
 _asmCore.GetType("System.Windows.Media.Animation.SplineVector3DKeyFrame"); break;
        case KnownElements.StringAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.StringAnimationBase"); break;
        case KnownElements.StringAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.StringAnimationUsingKeyFrames"); break;
        case KnownElements.StringKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.StringKeyFrameCollection"); break;
        case KnownElements.TimelineCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.TimelineCollection"); break;
        case KnownElements.Vector3DAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.Vector3DAnimationBase"); break;
        case KnownElements.Vector3DAnimation: t =
 _asmCore.GetType("System.Windows.Media.Animation.Vector3DAnimation"); break;
        case KnownElements.Vector3DAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.Vector3DAnimationUsingKeyFrames"); break;
        case KnownElements.Vector3DKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.Vector3DKeyFrameCollection"); break;
        case KnownElements.VectorAnimationBase: t =
 _asmCore.GetType("System.Windows.Media.Animation.VectorAnimationBase"); break;
        case KnownElements.VectorAnimation: t =
 _asmCore.GetType("System.Windows.Media.Animation.VectorAnimation"); break;
        case KnownElements.VectorAnimationUsingKeyFrames: t =
 _asmCore.GetType("System.Windows.Media.Animation.VectorAnimationUsingKeyFrames"); break;
        case KnownElements.VectorKeyFrameCollection: t =
 _asmCore.GetType("System.Windows.Media.Animation.VectorKeyFrameCollection"); break;
        case KnownElements.KeySpline: t = _asmCore.GetType("System.Windows.Media.Animation.KeySpline"); break;
        case KnownElements.KeySplineConverter: t = _asmCore.GetType("System.Windows.KeySplineConverter"); break;
        case KnownElements.KeyTime: t = _asmCore.GetType("System.Windows.Media.Animation.KeyTime"); break;
        case KnownElements.KeyTimeConverter: t = _asmCore.GetType("System.Windows.KeyTimeConverter"); break;
        case KnownElements.MatrixAnimationUsingPath: t =
 _asmCore.GetType("System.Windows.Media.Animation.MatrixAnimationUsingPath"); break;
        case KnownElements.PointAnimationUsingPath: t =
 _asmCore.GetType("System.Windows.Media.Animation.PointAnimationUsingPath"); break;
        case KnownElements.RepeatBehavior: t = _asmCore.GetType("System.Windows.Media.Animation.RepeatBehavior"); break;
        case KnownElements.RepeatBehaviorConverter: t =
 _asmCore.GetType("System.Windows.Media.Animation.RepeatBehaviorConverter"); break;
        case KnownElements.PathSegment: t = _asmCore.GetType("System.Windows.Media.PathSegment"); break;
        case KnownElements.ArcSegment: t = _asmCore.GetType("System.Windows.Media.ArcSegment"); break;
        case KnownElements.BezierSegment: t = _asmCore.GetType("System.Windows.Media.BezierSegment"); break;
        case KnownElements.DrawingContext: t = _asmCore.GetType("System.Windows.Media.DrawingContext"); break;
        case KnownElements.Brush: t = _asmCore.GetType("System.Windows.Media.Brush"); break;
        case KnownElements.Color: t = _asmCore.GetType("System.Windows.Media.Color"); break;
        case KnownElements.ColorConverter: t = _asmCore.GetType("System.Windows.Media.ColorConverter"); break;
        case KnownElements.Geometry: t = _asmCore.GetType("System.Windows.Media.Geometry"); break;
        case KnownElements.CombinedGeometry: t = _asmCore.GetType("System.Windows.Media.CombinedGeometry"); break;
        case KnownElements.DashStyle: t = _asmCore.GetType("System.Windows.Media.DashStyle"); break;
        case KnownElements.Drawing: t = _asmCore.GetType("System.Windows.Media.Drawing"); break;
        case KnownElements.TileBrush: t = _asmCore.GetType("System.Windows.Media.TileBrush"); break;
        case KnownElements.DrawingBrush: t = _asmCore.GetType("System.Windows.Media.DrawingBrush"); break;
        case KnownElements.DrawingCollection: t = _asmCore.GetType("System.Windows.Media.DrawingCollection"); break;
        case KnownElements.DrawingGroup: t = _asmCore.GetType("System.Windows.Media.DrawingGroup"); break;
        case KnownElements.ImageSource: t = _asmCore.GetType("System.Windows.Media.ImageSource"); break;
        case KnownElements.DrawingImage: t = _asmCore.GetType("System.Windows.Media.DrawingImage"); break;
        case KnownElements.BitmapEffect: t = _asmCore.GetType("System.Windows.Media.Effects.BitmapEffect"); break;
        case KnownElements.BitmapEffectGroup: t =
 _asmCore.GetType("System.Windows.Media.Effects.BitmapEffectGroup"); break;
        case KnownElements.BitmapEffectInput: t =
 _asmCore.GetType("System.Windows.Media.Effects.BitmapEffectInput"); break;
        case KnownElements.BevelBitmapEffect: t =
 _asmCore.GetType("System.Windows.Media.Effects.BevelBitmapEffect"); break;
        case KnownElements.BlurBitmapEffect: t =
 _asmCore.GetType("System.Windows.Media.Effects.BlurBitmapEffect"); break;
        case KnownElements.DropShadowBitmapEffect: t =
 _asmCore.GetType("System.Windows.Media.Effects.DropShadowBitmapEffect"); break;
        case KnownElements.EmbossBitmapEffect: t =
 _asmCore.GetType("System.Windows.Media.Effects.EmbossBitmapEffect"); break;
        case KnownElements.OuterGlowBitmapEffect: t =
 _asmCore.GetType("System.Windows.Media.Effects.OuterGlowBitmapEffect"); break;
        case KnownElements.BitmapEffectCollection: t =
 _asmCore.GetType("System.Windows.Media.Effects.BitmapEffectCollection"); break;
        case KnownElements.EllipseGeometry: t = _asmCore.GetType("System.Windows.Media.EllipseGeometry"); break;
        case KnownElements.FontFamily: t = _asmCore.GetType("System.Windows.Media.FontFamily"); break;
        case KnownElements.FontFamilyConverter: t = _asmCore.GetType("System.Windows.Media.FontFamilyConverter"); break;
        case KnownElements.GeneralTransformGroup: t =
 _asmCore.GetType("System.Windows.Media.GeneralTransformGroup"); break;
        case KnownElements.BrushConverter: t = _asmCore.GetType("System.Windows.Media.BrushConverter"); break;
        case KnownElements.DoubleCollection: t = _asmCore.GetType("System.Windows.Media.DoubleCollection"); break;
        case KnownElements.DoubleCollectionConverter: t =
 _asmCore.GetType("System.Windows.Media.DoubleCollectionConverter"); break;
        case KnownElements.GeneralTransformCollection: t =
 _asmCore.GetType("System.Windows.Media.GeneralTransformCollection"); break;
        case KnownElements.GeometryCollection: t = _asmCore.GetType("System.Windows.Media.GeometryCollection"); break;
        case KnownElements.GeometryConverter: t = _asmCore.GetType("System.Windows.Media.GeometryConverter"); break;
        case KnownElements.GeometryDrawing: t = _asmCore.GetType("System.Windows.Media.GeometryDrawing"); break;
        case KnownElements.GeometryGroup: t = _asmCore.GetType("System.Windows.Media.GeometryGroup"); break;
        case KnownElements.GlyphRunDrawing: t = _asmCore.GetType("System.Windows.Media.GlyphRunDrawing"); break;
        case KnownElements.GradientBrush: t = _asmCore.GetType("System.Windows.Media.GradientBrush"); break;
        case KnownElements.GradientStop: t = _asmCore.GetType("System.Windows.Media.GradientStop"); break;
        case KnownElements.GradientStopCollection: t =
 _asmCore.GetType("System.Windows.Media.GradientStopCollection"); break;
        case KnownElements.ImageBrush: t = _asmCore.GetType("System.Windows.Media.ImageBrush"); break;
        case KnownElements.ImageDrawing: t = _asmCore.GetType("System.Windows.Media.ImageDrawing"); break;
        case KnownElements.Int32Collection: t = _asmCore.GetType("System.Windows.Media.Int32Collection"); break;
        case KnownElements.Int32CollectionConverter: t =
 _asmCore.GetType("System.Windows.Media.Int32CollectionConverter"); break;
        case KnownElements.LinearGradientBrush: t = _asmCore.GetType("System.Windows.Media.LinearGradientBrush"); break;
        case KnownElements.LineGeometry: t = _asmCore.GetType("System.Windows.Media.LineGeometry"); break;
        case KnownElements.LineSegment: t = _asmCore.GetType("System.Windows.Media.LineSegment"); break;
        case KnownElements.Transform: t = _asmCore.GetType("System.Windows.Media.Transform"); break;
        case KnownElements.MatrixTransform: t = _asmCore.GetType("System.Windows.Media.MatrixTransform"); break;
        case KnownElements.MediaTimeline: t = _asmCore.GetType("System.Windows.Media.MediaTimeline"); break;
        case KnownElements.PathFigure: t = _asmCore.GetType("System.Windows.Media.PathFigure"); break;
        case KnownElements.PathFigureCollection: t =
 _asmCore.GetType("System.Windows.Media.PathFigureCollection"); break;
        case KnownElements.PathFigureCollectionConverter: t =
 _asmCore.GetType("System.Windows.Media.PathFigureCollectionConverter"); break;
        case KnownElements.PathGeometry: t = _asmCore.GetType("System.Windows.Media.PathGeometry"); break;
        case KnownElements.PathSegmentCollection: t =
 _asmCore.GetType("System.Windows.Media.PathSegmentCollection"); break;
        case KnownElements.Pen: t = _asmCore.GetType("System.Windows.Media.Pen"); break;
        case KnownElements.PointCollection: t = _asmCore.GetType("System.Windows.Media.PointCollection"); break;
        case KnownElements.PointCollectionConverter: t =
 _asmCore.GetType("System.Windows.Media.PointCollectionConverter"); break;
        case KnownElements.PolyBezierSegment: t = _asmCore.GetType("System.Windows.Media.PolyBezierSegment"); break;
        case KnownElements.PolyLineSegment: t = _asmCore.GetType("System.Windows.Media.PolyLineSegment"); break;
        case KnownElements.PolyQuadraticBezierSegment: t =
 _asmCore.GetType("System.Windows.Media.PolyQuadraticBezierSegment"); break;
        case KnownElements.QuadraticBezierSegment: t =
 _asmCore.GetType("System.Windows.Media.QuadraticBezierSegment"); break;
        case KnownElements.RadialGradientBrush: t = _asmCore.GetType("System.Windows.Media.RadialGradientBrush"); break;
        case KnownElements.RectangleGeometry: t = _asmCore.GetType("System.Windows.Media.RectangleGeometry"); break;
        case KnownElements.RotateTransform: t = _asmCore.GetType("System.Windows.Media.RotateTransform"); break;
        case KnownElements.ScaleTransform: t = _asmCore.GetType("System.Windows.Media.ScaleTransform"); break;
        case KnownElements.SkewTransform: t = _asmCore.GetType("System.Windows.Media.SkewTransform"); break;
        case KnownElements.SolidColorBrush: t = _asmCore.GetType("System.Windows.Media.SolidColorBrush"); break;
        case KnownElements.StreamGeometry: t = _asmCore.GetType("System.Windows.Media.StreamGeometry"); break;
        case KnownElements.TextEffect: t = _asmCore.GetType("System.Windows.Media.TextEffect"); break;
        case KnownElements.TextEffectCollection: t =
 _asmCore.GetType("System.Windows.Media.TextEffectCollection"); break;
        case KnownElements.TransformCollection: t = _asmCore.GetType("System.Windows.Media.TransformCollection"); break;
        case KnownElements.TransformConverter: t = _asmCore.GetType("System.Windows.Media.TransformConverter"); break;
        case KnownElements.TransformGroup: t = _asmCore.GetType("System.Windows.Media.TransformGroup"); break;
        case KnownElements.TranslateTransform: t = _asmCore.GetType("System.Windows.Media.TranslateTransform"); break;
        case KnownElements.VectorCollection: t = _asmCore.GetType("System.Windows.Media.VectorCollection"); break;
        case KnownElements.VectorCollectionConverter: t =
 _asmCore.GetType("System.Windows.Media.VectorCollectionConverter"); break;
        case KnownElements.VisualBrush: t = _asmCore.GetType("System.Windows.Media.VisualBrush"); break;
        case KnownElements.VideoDrawing: t = _asmCore.GetType("System.Windows.Media.VideoDrawing"); break;
        case KnownElements.GuidelineSet: t = _asmCore.GetType("System.Windows.Media.GuidelineSet"); break;
        case KnownElements.GlyphRun: t = _asmCore.GetType("System.Windows.Media.GlyphRun"); break;
        case KnownElements.GlyphTypeface: t = _asmCore.GetType("System.Windows.Media.GlyphTypeface"); break;
        case KnownElements.ImageMetadata: t = _asmCore.GetType("System.Windows.Media.ImageMetadata"); break;
        case KnownElements.ImageSourceConverter: t =
 _asmCore.GetType("System.Windows.Media.ImageSourceConverter"); break;
        case KnownElements.BitmapDecoder: t = _asmCore.GetType("System.Windows.Media.Imaging.BitmapDecoder"); break;
        case KnownElements.BitmapEncoder: t = _asmCore.GetType("System.Windows.Media.Imaging.BitmapEncoder"); break;
        case KnownElements.BmpBitmapDecoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.BmpBitmapDecoder"); break;
        case KnownElements.BmpBitmapEncoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.BmpBitmapEncoder"); break;
        case KnownElements.BitmapSource: t = _asmCore.GetType("System.Windows.Media.Imaging.BitmapSource"); break;
        case KnownElements.BitmapFrame: t = _asmCore.GetType("System.Windows.Media.Imaging.BitmapFrame"); break;
        case KnownElements.BitmapMetadata: t = _asmCore.GetType("System.Windows.Media.Imaging.BitmapMetadata"); break;
        case KnownElements.BitmapPalette: t = _asmCore.GetType("System.Windows.Media.Imaging.BitmapPalette"); break;
        case KnownElements.BitmapImage: t = _asmCore.GetType("System.Windows.Media.Imaging.BitmapImage"); break;
        case KnownElements.CachedBitmap: t = _asmCore.GetType("System.Windows.Media.Imaging.CachedBitmap"); break;
        case KnownElements.ColorConvertedBitmap: t =
 _asmCore.GetType("System.Windows.Media.Imaging.ColorConvertedBitmap"); break;
        case KnownElements.CroppedBitmap: t = _asmCore.GetType("System.Windows.Media.Imaging.CroppedBitmap"); break;
        case KnownElements.FormatConvertedBitmap: t =
 _asmCore.GetType("System.Windows.Media.Imaging.FormatConvertedBitmap"); break;
        case KnownElements.GifBitmapDecoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.GifBitmapDecoder"); break;
        case KnownElements.GifBitmapEncoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.GifBitmapEncoder"); break;
        case KnownElements.IconBitmapDecoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.IconBitmapDecoder"); break;
        case KnownElements.InPlaceBitmapMetadataWriter: t =
 _asmCore.GetType("System.Windows.Media.Imaging.InPlaceBitmapMetadataWriter"); break;
        case KnownElements.LateBoundBitmapDecoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.LateBoundBitmapDecoder"); break;
        case KnownElements.JpegBitmapDecoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.JpegBitmapDecoder"); break;
        case KnownElements.JpegBitmapEncoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.JpegBitmapEncoder"); break;
        case KnownElements.PngBitmapDecoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.PngBitmapDecoder"); break;
        case KnownElements.PngBitmapEncoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.PngBitmapEncoder"); break;
        case KnownElements.RenderTargetBitmap: t =
 _asmCore.GetType("System.Windows.Media.Imaging.RenderTargetBitmap"); break;
        case KnownElements.TiffBitmapDecoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.TiffBitmapDecoder"); break;
        case KnownElements.TiffBitmapEncoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.TiffBitmapEncoder"); break;
        case KnownElements.WmpBitmapDecoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.WmpBitmapDecoder"); break;
        case KnownElements.WmpBitmapEncoder: t =
 _asmCore.GetType("System.Windows.Media.Imaging.WmpBitmapEncoder"); break;
        case KnownElements.TransformedBitmap: t =
 _asmCore.GetType("System.Windows.Media.Imaging.TransformedBitmap"); break;
        case KnownElements.WriteableBitmap: t = _asmCore.GetType("System.Windows.Media.Imaging.WriteableBitmap"); break;
        case KnownElements.MediaClock: t = _asmCore.GetType("System.Windows.Media.MediaClock"); break;
        case KnownElements.MediaPlayer: t = _asmCore.GetType("System.Windows.Media.MediaPlayer"); break;
        case KnownElements.PixelFormat: t = _asmCore.GetType("System.Windows.Media.PixelFormat"); break;
        case KnownElements.PixelFormatConverter: t =
 _asmCore.GetType("System.Windows.Media.PixelFormatConverter"); break;
        case KnownElements.RenderOptions: t = _asmCore.GetType("System.Windows.Media.RenderOptions"); break;
        case KnownElements.NumberSubstitution: t = _asmCore.GetType("System.Windows.Media.NumberSubstitution"); break;
        case KnownElements.VisualTarget: t = _asmCore.GetType("System.Windows.Media.VisualTarget"); break;
        case KnownElements.Transform3D: t = _asmCore.GetType("System.Windows.Media.Media3D.Transform3D"); break;
        case KnownElements.AffineTransform3D: t =
 _asmCore.GetType("System.Windows.Media.Media3D.AffineTransform3D"); break;
        case KnownElements.Model3D: t = _asmCore.GetType("System.Windows.Media.Media3D.Model3D"); break;
        case KnownElements.Light: t = _asmCore.GetType("System.Windows.Media.Media3D.Light"); break;
        case KnownElements.AmbientLight: t = _asmCore.GetType("System.Windows.Media.Media3D.AmbientLight"); break;
        case KnownElements.Rotation3D: t = _asmCore.GetType("System.Windows.Media.Media3D.Rotation3D"); break;
        case KnownElements.AxisAngleRotation3D: t =
 _asmCore.GetType("System.Windows.Media.Media3D.AxisAngleRotation3D"); break;
        case KnownElements.Camera: t = _asmCore.GetType("System.Windows.Media.Media3D.Camera"); break;
        case KnownElements.Material: t = _asmCore.GetType("System.Windows.Media.Media3D.Material"); break;
        case KnownElements.DiffuseMaterial: t = _asmCore.GetType("System.Windows.Media.Media3D.DiffuseMaterial"); break;
        case KnownElements.DirectionalLight: t =
 _asmCore.GetType("System.Windows.Media.Media3D.DirectionalLight"); break;
        case KnownElements.EmissiveMaterial: t =
 _asmCore.GetType("System.Windows.Media.Media3D.EmissiveMaterial"); break;
        case KnownElements.Geometry3D: t = _asmCore.GetType("System.Windows.Media.Media3D.Geometry3D"); break;
        case KnownElements.GeometryModel3D: t = _asmCore.GetType("System.Windows.Media.Media3D.GeometryModel3D"); break;
        case KnownElements.MaterialGroup: t = _asmCore.GetType("System.Windows.Media.Media3D.MaterialGroup"); break;
        case KnownElements.Matrix3D: t = _asmCore.GetType("System.Windows.Media.Media3D.Matrix3D"); break;
        case KnownElements.MatrixCamera: t = _asmCore.GetType("System.Windows.Media.Media3D.MatrixCamera"); break;
        case KnownElements.MatrixTransform3D: t =
 _asmCore.GetType("System.Windows.Media.Media3D.MatrixTransform3D"); break;
        case KnownElements.MeshGeometry3D: t = _asmCore.GetType("System.Windows.Media.Media3D.MeshGeometry3D"); break;
        case KnownElements.Model3DGroup: t = _asmCore.GetType("System.Windows.Media.Media3D.Model3DGroup"); break;
        case KnownElements.ModelVisual3D: t = _asmCore.GetType("System.Windows.Media.Media3D.ModelVisual3D"); break;
        case KnownElements.Point3D: t = _asmCore.GetType("System.Windows.Media.Media3D.Point3D"); break;
        case KnownElements.Point3DCollection: t =
 _asmCore.GetType("System.Windows.Media.Media3D.Point3DCollection"); break;
        case KnownElements.Vector3DCollection: t =
 _asmCore.GetType("System.Windows.Media.Media3D.Vector3DCollection"); break;
        case KnownElements.Point4D: t = _asmCore.GetType("System.Windows.Media.Media3D.Point4D"); break;
        case KnownElements.PointLightBase: t = _asmCore.GetType("System.Windows.Media.Media3D.PointLightBase"); break;
        case KnownElements.PointLight: t = _asmCore.GetType("System.Windows.Media.Media3D.PointLight"); break;
        case KnownElements.ProjectionCamera: t =
 _asmCore.GetType("System.Windows.Media.Media3D.ProjectionCamera"); break;
        case KnownElements.OrthographicCamera: t =
 _asmCore.GetType("System.Windows.Media.Media3D.OrthographicCamera"); break;
        case KnownElements.PerspectiveCamera: t =
 _asmCore.GetType("System.Windows.Media.Media3D.PerspectiveCamera"); break;
        case KnownElements.Quaternion: t = _asmCore.GetType("System.Windows.Media.Media3D.Quaternion"); break;
        case KnownElements.QuaternionRotation3D: t =
 _asmCore.GetType("System.Windows.Media.Media3D.QuaternionRotation3D"); break;
        case KnownElements.Rect3D: t = _asmCore.GetType("System.Windows.Media.Media3D.Rect3D"); break;
        case KnownElements.RotateTransform3D: t =
 _asmCore.GetType("System.Windows.Media.Media3D.RotateTransform3D"); break;
        case KnownElements.ScaleTransform3D: t =
 _asmCore.GetType("System.Windows.Media.Media3D.ScaleTransform3D"); break;
        case KnownElements.Size3D: t = _asmCore.GetType("System.Windows.Media.Media3D.Size3D"); break;
        case KnownElements.SpecularMaterial: t =
 _asmCore.GetType("System.Windows.Media.Media3D.SpecularMaterial"); break;
        case KnownElements.SpotLight: t = _asmCore.GetType("System.Windows.Media.Media3D.SpotLight"); break;
        case KnownElements.Transform3DGroup: t =
 _asmCore.GetType("System.Windows.Media.Media3D.Transform3DGroup"); break;
        case KnownElements.TranslateTransform3D: t =
 _asmCore.GetType("System.Windows.Media.Media3D.TranslateTransform3D"); break;
        case KnownElements.Vector3D: t = _asmCore.GetType("System.Windows.Media.Media3D.Vector3D"); break;
        case KnownElements.Viewport3DVisual: t =
 _asmCore.GetType("System.Windows.Media.Media3D.Viewport3DVisual"); break;
        case KnownElements.MaterialCollection: t =
 _asmCore.GetType("System.Windows.Media.Media3D.MaterialCollection"); break;
        case KnownElements.Matrix3DConverter: t =
 _asmCore.GetType("System.Windows.Media.Media3D.Matrix3DConverter"); break;
        case KnownElements.Model3DCollection: t =
 _asmCore.GetType("System.Windows.Media.Media3D.Model3DCollection"); break;
        case KnownElements.Point3DConverter: t =
 _asmCore.GetType("System.Windows.Media.Media3D.Point3DConverter"); break;
        case KnownElements.Point3DCollectionConverter: t =
 _asmCore.GetType("System.Windows.Media.Media3D.Point3DCollectionConverter"); break;
        case KnownElements.Point4DConverter: t =
 _asmCore.GetType("System.Windows.Media.Media3D.Point4DConverter"); break;
        case KnownElements.QuaternionConverter: t =
 _asmCore.GetType("System.Windows.Media.Media3D.QuaternionConverter"); break;
        case KnownElements.Rect3DConverter: t = _asmCore.GetType("System.Windows.Media.Media3D.Rect3DConverter"); break;
        case KnownElements.Size3DConverter: t = _asmCore.GetType("System.Windows.Media.Media3D.Size3DConverter"); break;
        case KnownElements.Transform3DCollection: t =
 _asmCore.GetType("System.Windows.Media.Media3D.Transform3DCollection"); break;
        case KnownElements.Vector3DConverter: t =
 _asmCore.GetType("System.Windows.Media.Media3D.Vector3DConverter"); break;
        case KnownElements.Vector3DCollectionConverter: t =
 _asmCore.GetType("System.Windows.Media.Media3D.Vector3DCollectionConverter"); break;
        case KnownElements.XmlLanguage: t = _asmCore.GetType("System.Windows.Markup.XmlLanguage"); break;
        case KnownElements.XmlLanguageConverter: t =
 _asmCore.GetType("System.Windows.Markup.XmlLanguageConverter"); break;
        case KnownElements.Point: t = _asmBase.GetType("System.Windows.Point"); break;
        case KnownElements.Size: t = _asmBase.GetType("System.Windows.Size"); break;
        case KnownElements.Vector: t = _asmBase.GetType("System.Windows.Vector"); break;
        case KnownElements.Rect: t = _asmBase.GetType("System.Windows.Rect"); break;
        case KnownElements.Matrix: t = _asmBase.GetType("System.Windows.Media.Matrix"); break;
        case KnownElements.DependencyProperty: t = _asmBase.GetType("System.Windows.DependencyProperty"); break;
        case KnownElements.DependencyObject: t = _asmBase.GetType("System.Windows.DependencyObject"); break;
        case KnownElements.Expression: t = _asmBase.GetType("System.Windows.Expression"); break;
        case KnownElements.Freezable: t = _asmBase.GetType("System.Windows.Freezable"); break;
        case KnownElements.WeakEventManager: t = _asmBase.GetType("System.Windows.WeakEventManager"); break;
        case KnownElements.Int32Rect: t = _asmBase.GetType("System.Windows.Int32Rect"); break;
        case KnownElements.ExpressionConverter: t = _asmBase.GetType("System.Windows.ExpressionConverter"); break;
        case KnownElements.Int32RectConverter: t = _asmBase.GetType("System.Windows.Int32RectConverter"); break;
        case KnownElements.PointConverter: t = _asmBase.GetType("System.Windows.PointConverter"); break;
        case KnownElements.RectConverter: t = _asmBase.GetType("System.Windows.RectConverter"); break;
        case KnownElements.SizeConverter: t = _asmBase.GetType("System.Windows.SizeConverter"); break;
        case KnownElements.VectorConverter: t = _asmBase.GetType("System.Windows.VectorConverter"); break;
        case KnownElements.KeyConverter: t = _asmBase.GetType("System.Windows.Input.KeyConverter"); break;
        case KnownElements.MatrixConverter: t = _asmBase.GetType("System.Windows.Media.MatrixConverter"); break;
        case KnownElements.MarkupExtension: t = _asmBase.GetType("System.Windows.Markup.MarkupExtension"); break;
        case KnownElements.ModifierKeysConverter: t =
 _asmBase.GetType("System.Windows.Input.ModifierKeysConverter"); break;
        case KnownElements.FrameworkPropertyMetadataOptions: t =
 _asmFramework.GetType("System.Windows.FrameworkPropertyMetadataOptions"); break;
        case KnownElements.NullExtension: t = _asmFramework.GetType("System.Windows.Markup.NullExtension"); break;
        case KnownElements.StaticExtension: t = _asmFramework.GetType("System.Windows.Markup.StaticExtension"); break;
        case KnownElements.ArrayExtension: t = _asmFramework.GetType("System.Windows.Markup.ArrayExtension"); break;
        case KnownElements.TypeExtension: t = _asmFramework.GetType("System.Windows.Markup.TypeExtension"); break;
        case KnownElements.IStyleConnector: t = _asmFramework.GetType("System.Windows.Markup.IStyleConnector"); break;
        case KnownElements.ParserContext: t = _asmFramework.GetType("System.Windows.Markup.ParserContext"); break;
        case KnownElements.XamlReader: t = _asmFramework.GetType("System.Windows.Markup.XamlReader"); break;
        case KnownElements.XamlWriter: t = _asmFramework.GetType("System.Windows.Markup.XamlWriter"); break;
        case KnownElements.StreamResourceInfo: t =
 _asmFramework.GetType("System.Windows.Resources.StreamResourceInfo"); break;
        case KnownElements.CommandConverter: t = _asmFramework.GetType("System.Windows.Input.CommandConverter"); break;
        case KnownElements.DependencyPropertyConverter: t =
 _asmFramework.GetType("System.Windows.Markup.DependencyPropertyConverter"); break;
        case KnownElements.ComponentResourceKeyConverter: t =
 _asmFramework.GetType("System.Windows.Markup.ComponentResourceKeyConverter"); break;
        case KnownElements.TemplateKeyConverter: t =
 _asmFramework.GetType("System.Windows.Markup.TemplateKeyConverter"); break;
        case KnownElements.RoutedEventConverter: t =
 _asmFramework.GetType("System.Windows.Markup.RoutedEventConverter"); break;
        case KnownElements.FrameworkPropertyMetadata: t =
 _asmFramework.GetType("System.Windows.FrameworkPropertyMetadata"); break;
        case KnownElements.Condition: t = _asmFramework.GetType("System.Windows.Condition"); break;
        case KnownElements.FrameworkElementFactory: t =
 _asmFramework.GetType("System.Windows.FrameworkElementFactory"); break;
        case KnownElements.IAddChild: t = _asmCore.GetType("System.Windows.Markup.IAddChild"); break;
        case KnownElements.IAddChildInternal: t = _asmCore.GetType("System.Windows.Markup.IAddChildInternal"); break;
        case KnownElements.RoutingStrategy: t = _asmCore.GetType("System.Windows.RoutingStrategy"); break;
        case KnownElements.EventManager: t = _asmCore.GetType("System.Windows.EventManager"); break;
        case KnownElements.XmlLangPropertyAttribute: t =
 _asmBase.GetType("System.Windows.Markup.XmlLangPropertyAttribute"); break;
        case KnownElements.INameScope: t = _asmBase.GetType("System.Windows.Markup.INameScope"); break;
        case KnownElements.IComponentConnector: t =
 _asmBase.GetType("System.Windows.Markup.IComponentConnector"); break;
        case KnownElements.RuntimeNamePropertyAttribute: t =
 _asmBase.GetType("System.Windows.Markup.RuntimeNamePropertyAttribute"); break;
        case KnownElements.ContentPropertyAttribute: t =
 _asmBase.GetType("System.Windows.Markup.ContentPropertyAttribute"); break;
        case KnownElements.WhitespaceSignificantCollectionAttribute: t =
 _asmBase.GetType("System.Windows.Markup.WhitespaceSignificantCollectionAttribute"); break;
        case KnownElements.ContentWrapperAttribute: t =
 _asmBase.GetType("System.Windows.Markup.ContentWrapperAttribute"); break;
        case KnownElements.InlineCollection: t =
 _asmFramework.GetType("System.Windows.Documents.InlineCollection"); break;
        case KnownElements.XamlStyleSerializer: t = typeof(XamlStyleSerializer); break;
        case KnownElements.XamlTemplateSerializer: t = typeof(XamlTemplateSerializer); break;
        case KnownElements.XamlBrushSerializer: t = typeof(XamlBrushSerializer); break;
        case KnownElements.XamlPoint3DCollectionSerializer: t = typeof(XamlPoint3DCollectionSerializer); break;
        case KnownElements.XamlVector3DCollectionSerializer: t = typeof(XamlVector3DCollectionSerializer); break;
        case KnownElements.XamlPointCollectionSerializer: t = typeof(XamlPointCollectionSerializer); break;
        case KnownElements.XamlInt32CollectionSerializer: t = typeof(XamlInt32CollectionSerializer); break;
        case KnownElements.XamlPathDataSerializer: t = typeof(XamlPathDataSerializer); break;
        case KnownElements.TypeTypeConverter: t = typeof(TypeTypeConverter); break;
        case KnownElements.Boolean: t = typeof(Boolean); break;
        case KnownElements.Int16: t = typeof(Int16); break;
        case KnownElements.Int32: t = typeof(Int32); break;
        case KnownElements.Int64: t = typeof(Int64); break;
        case KnownElements.UInt16: t = typeof(UInt16); break;
        case KnownElements.UInt32: t = typeof(UInt32); break;
        case KnownElements.UInt64: t = typeof(UInt64); break;
        case KnownElements.Single: t = typeof(Single); break;
        case KnownElements.Double: t = typeof(Double); break;
        case KnownElements.Object: t = typeof(Object); break;
        case KnownElements.String: t = typeof(String); break;
        case KnownElements.Byte: t = typeof(Byte); break;
        case KnownElements.SByte: t = typeof(SByte); break;
        case KnownElements.Char: t = typeof(Char); break;
        case KnownElements.Decimal: t = typeof(Decimal); break;
        case KnownElements.TimeSpan: t = typeof(TimeSpan); break;
        case KnownElements.Guid: t = typeof(Guid); break;
        case KnownElements.DateTime: t = typeof(DateTime); break;
        case KnownElements.Uri: t = typeof(Uri); break;
        case KnownElements.CultureInfo: t = typeof(CultureInfo); break;
        case KnownElements.EnumConverter: t = typeof(EnumConverter); break;
        case KnownElements.NullableConverter: t = typeof(NullableConverter); break;
        case KnownElements.BooleanConverter: t = typeof(BooleanConverter); break;
        case KnownElements.Int16Converter: t = typeof(Int16Converter); break;
        case KnownElements.Int32Converter: t = typeof(Int32Converter); break;
        case KnownElements.Int64Converter: t = typeof(Int64Converter); break;
        case KnownElements.UInt16Converter: t = typeof(UInt16Converter); break;
        case KnownElements.UInt32Converter: t = typeof(UInt32Converter); break;
        case KnownElements.UInt64Converter: t = typeof(UInt64Converter); break;
        case KnownElements.SingleConverter: t = typeof(SingleConverter); break;
        case KnownElements.DoubleConverter: t = typeof(DoubleConverter); break;
        case KnownElements.StringConverter: t = typeof(StringConverter); break;
        case KnownElements.ByteConverter: t = typeof(ByteConverter); break;
        case KnownElements.SByteConverter: t = typeof(SByteConverter); break;
        case KnownElements.CharConverter: t = typeof(CharConverter); break;
        case KnownElements.DecimalConverter: t = typeof(DecimalConverter); break;
        case KnownElements.TimeSpanConverter: t = typeof(TimeSpanConverter); break;
        case KnownElements.GuidConverter: t = typeof(GuidConverter); break;
        case KnownElements.CultureInfoConverter: t = typeof(CultureInfoConverter); break;
        case KnownElements.DateTimeConverter: t = typeof(DateTimeConverter); break;
        case KnownElements.DateTimeConverter2: t = typeof(DateTimeConverter2); break;
        case KnownElements.UriTypeConverter: t = typeof(UriTypeConverter); break;
        }

        if(t == null)
        {
            MarkupCompiler.ThrowCompilerException(nameof(SR.ParserInvalidKnownType), ((int)knownElement).ToString(CultureInfo.InvariantCulture), knownElement.ToString());
        }
        return t;
    }
#else
    //  Initialize the Known WCP types from basic WCP assemblies
    private Type InitializeOneType(KnownElements knownElement)
    {
        Type t = null;
        switch (knownElement)
        {
            case KnownElements.AccessText: t = typeof(AccessText); break;
            case KnownElements.AdornedElementPlaceholder: t = typeof(AdornedElementPlaceholder); break;
            case KnownElements.Adorner: t = typeof(Adorner); break;
            case KnownElements.AdornerDecorator: t = typeof(AdornerDecorator); break;
            case KnownElements.AdornerLayer: t = typeof(AdornerLayer); break;
            case KnownElements.AffineTransform3D: t = typeof(AffineTransform3D); break;
            case KnownElements.AmbientLight: t = typeof(AmbientLight); break;
            case KnownElements.AnchoredBlock: t = typeof(AnchoredBlock); break;
            case KnownElements.Animatable: t = typeof(Animatable); break;
            case KnownElements.AnimationClock: t = typeof(AnimationClock); break;
            case KnownElements.AnimationTimeline: t = typeof(AnimationTimeline); break;
            case KnownElements.Application: t = typeof(Application); break;
            case KnownElements.ArcSegment: t = typeof(ArcSegment); break;
            case KnownElements.ArrayExtension: t = typeof(ArrayExtension); break;
            case KnownElements.AxisAngleRotation3D: t = typeof(AxisAngleRotation3D); break;
            case KnownElements.BaseIListConverter: t = typeof(BaseIListConverter); break;
            case KnownElements.BeginStoryboard: t = typeof(BeginStoryboard); break;
            case KnownElements.BevelBitmapEffect: t = typeof(BevelBitmapEffect); break;
            case KnownElements.BezierSegment: t = typeof(BezierSegment); break;
            case KnownElements.Binding: t = typeof(Binding); break;
            case KnownElements.BindingBase: t = typeof(BindingBase); break;
            case KnownElements.BindingExpression: t = typeof(BindingExpression); break;
            case KnownElements.BindingExpressionBase: t = typeof(BindingExpressionBase); break;
            case KnownElements.BindingListCollectionView: t = typeof(BindingListCollectionView); break;
            case KnownElements.BitmapDecoder: t = typeof(BitmapDecoder); break;
            case KnownElements.BitmapEffect: t = typeof(BitmapEffect); break;
            case KnownElements.BitmapEffectCollection: t = typeof(BitmapEffectCollection); break;
            case KnownElements.BitmapEffectGroup: t = typeof(BitmapEffectGroup); break;
            case KnownElements.BitmapEffectInput: t = typeof(BitmapEffectInput); break;
            case KnownElements.BitmapEncoder: t = typeof(BitmapEncoder); break;
            case KnownElements.BitmapFrame: t = typeof(BitmapFrame); break;
            case KnownElements.BitmapImage: t = typeof(BitmapImage); break;
            case KnownElements.BitmapMetadata: t = typeof(BitmapMetadata); break;
            case KnownElements.BitmapPalette: t = typeof(BitmapPalette); break;
            case KnownElements.BitmapSource: t = typeof(BitmapSource); break;
            case KnownElements.Block: t = typeof(Block); break;
            case KnownElements.BlockUIContainer: t = typeof(BlockUIContainer); break;
            case KnownElements.BlurBitmapEffect: t = typeof(BlurBitmapEffect); break;
            case KnownElements.BmpBitmapDecoder: t = typeof(BmpBitmapDecoder); break;
            case KnownElements.BmpBitmapEncoder: t = typeof(BmpBitmapEncoder); break;
            case KnownElements.Bold: t = typeof(Bold); break;
            case KnownElements.BoolIListConverter: t = typeof(BoolIListConverter); break;
            case KnownElements.Boolean: t = typeof(bool); break;
            case KnownElements.BooleanAnimationBase: t = typeof(BooleanAnimationBase); break;
            case KnownElements.BooleanAnimationUsingKeyFrames: t = typeof(BooleanAnimationUsingKeyFrames); break;
            case KnownElements.BooleanConverter: t = typeof(BooleanConverter); break;
            case KnownElements.BooleanKeyFrame: t = typeof(BooleanKeyFrame); break;
            case KnownElements.BooleanKeyFrameCollection: t = typeof(BooleanKeyFrameCollection); break;
            case KnownElements.BooleanToVisibilityConverter: t = typeof(BooleanToVisibilityConverter); break;
            case KnownElements.Border: t = typeof(Border); break;
            case KnownElements.BorderGapMaskConverter: t = typeof(BorderGapMaskConverter); break;
            case KnownElements.Brush: t = typeof(Brush); break;
            case KnownElements.BrushConverter: t = typeof(BrushConverter); break;
            case KnownElements.BulletDecorator: t = typeof(BulletDecorator); break;
            case KnownElements.Button: t = typeof(Button); break;
            case KnownElements.ButtonBase: t = typeof(ButtonBase); break;
            case KnownElements.Byte: t = typeof(byte); break;
            case KnownElements.ByteAnimation: t = typeof(ByteAnimation); break;
            case KnownElements.ByteAnimationBase: t = typeof(ByteAnimationBase); break;
            case KnownElements.ByteAnimationUsingKeyFrames: t = typeof(ByteAnimationUsingKeyFrames); break;
            case KnownElements.ByteConverter: t = typeof(ByteConverter); break;
            case KnownElements.ByteKeyFrame: t = typeof(ByteKeyFrame); break;
            case KnownElements.ByteKeyFrameCollection: t = typeof(ByteKeyFrameCollection); break;
            case KnownElements.CachedBitmap: t = typeof(CachedBitmap); break;
            case KnownElements.Camera: t = typeof(Camera); break;
            case KnownElements.Canvas: t = typeof(Canvas); break;
            case KnownElements.Char: t = typeof(char); break;
            case KnownElements.CharAnimationBase: t = typeof(CharAnimationBase); break;
            case KnownElements.CharAnimationUsingKeyFrames: t = typeof(CharAnimationUsingKeyFrames); break;
            case KnownElements.CharConverter: t = typeof(CharConverter); break;
            case KnownElements.CharIListConverter: t = typeof(CharIListConverter); break;
            case KnownElements.CharKeyFrame: t = typeof(CharKeyFrame); break;
            case KnownElements.CharKeyFrameCollection: t = typeof(CharKeyFrameCollection); break;
            case KnownElements.CheckBox: t = typeof(CheckBox); break;
            case KnownElements.Clock: t = typeof(Clock); break;
            case KnownElements.ClockController: t = typeof(ClockController); break;
            case KnownElements.ClockGroup: t = typeof(ClockGroup); break;
            case KnownElements.CollectionContainer: t = typeof(CollectionContainer); break;
            case KnownElements.CollectionView: t = typeof(CollectionView); break;
            case KnownElements.CollectionViewSource: t = typeof(CollectionViewSource); break;
            case KnownElements.Color: t = typeof(Color); break;
            case KnownElements.ColorAnimation: t = typeof(ColorAnimation); break;
            case KnownElements.ColorAnimationBase: t = typeof(ColorAnimationBase); break;
            case KnownElements.ColorAnimationUsingKeyFrames: t = typeof(ColorAnimationUsingKeyFrames); break;
            case KnownElements.ColorConvertedBitmap: t = typeof(ColorConvertedBitmap); break;
            case KnownElements.ColorConvertedBitmapExtension: t = typeof(ColorConvertedBitmapExtension); break;
            case KnownElements.ColorConverter: t = typeof(ColorConverter); break;
            case KnownElements.ColorKeyFrame: t = typeof(ColorKeyFrame); break;
            case KnownElements.ColorKeyFrameCollection: t = typeof(ColorKeyFrameCollection); break;
            case KnownElements.ColumnDefinition: t = typeof(ColumnDefinition); break;
            case KnownElements.CombinedGeometry: t = typeof(CombinedGeometry); break;
            case KnownElements.ComboBox: t = typeof(ComboBox); break;
            case KnownElements.ComboBoxItem: t = typeof(ComboBoxItem); break;
            case KnownElements.CommandConverter: t = typeof(CommandConverter); break;
            case KnownElements.ComponentResourceKey: t = typeof(ComponentResourceKey); break;
            case KnownElements.ComponentResourceKeyConverter: t = typeof(ComponentResourceKeyConverter); break;
            case KnownElements.CompositionTarget: t = typeof(CompositionTarget); break;
            case KnownElements.Condition: t = typeof(Condition); break;
            case KnownElements.ContainerVisual: t = typeof(ContainerVisual); break;
            case KnownElements.ContentControl: t = typeof(ContentControl); break;
            case KnownElements.ContentElement: t = typeof(ContentElement); break;
            case KnownElements.ContentPresenter: t = typeof(ContentPresenter); break;
            case KnownElements.ContentPropertyAttribute: t = typeof(ContentPropertyAttribute); break;
            case KnownElements.ContentWrapperAttribute: t = typeof(ContentWrapperAttribute); break;
            case KnownElements.ContextMenu: t = typeof(ContextMenu); break;
            case KnownElements.ContextMenuService: t = typeof(ContextMenuService); break;
            case KnownElements.Control: t = typeof(Control); break;
            case KnownElements.ControlTemplate: t = typeof(ControlTemplate); break;
            case KnownElements.ControllableStoryboardAction: t = typeof(ControllableStoryboardAction); break;
            case KnownElements.CornerRadius: t = typeof(CornerRadius); break;
            case KnownElements.CornerRadiusConverter: t = typeof(CornerRadiusConverter); break;
            case KnownElements.CroppedBitmap: t = typeof(CroppedBitmap); break;
            case KnownElements.CultureInfo: t = typeof(CultureInfo); break;
            case KnownElements.CultureInfoConverter: t = typeof(CultureInfoConverter); break;
            case KnownElements.CultureInfoIetfLanguageTagConverter:
                t = typeof(CultureInfoIetfLanguageTagConverter); break;
            case KnownElements.Cursor: t = typeof(Cursor); break;
            case KnownElements.CursorConverter: t = typeof(CursorConverter); break;
            case KnownElements.DashStyle: t = typeof(DashStyle); break;
            case KnownElements.DataChangedEventManager: t = typeof(DataChangedEventManager); break;
            case KnownElements.DataTemplate: t = typeof(DataTemplate); break;
            case KnownElements.DataTemplateKey: t = typeof(DataTemplateKey); break;
            case KnownElements.DataTrigger: t = typeof(DataTrigger); break;
            case KnownElements.DateTime: t = typeof(DateTime); break;
            case KnownElements.DateTimeConverter: t = typeof(DateTimeConverter); break;
            case KnownElements.DateTimeConverter2: t = typeof(DateTimeConverter2); break;
            case KnownElements.Decimal: t = typeof(decimal); break;
            case KnownElements.DecimalAnimation: t = typeof(DecimalAnimation); break;
            case KnownElements.DecimalAnimationBase: t = typeof(DecimalAnimationBase); break;
            case KnownElements.DecimalAnimationUsingKeyFrames: t = typeof(DecimalAnimationUsingKeyFrames); break;
            case KnownElements.DecimalConverter: t = typeof(DecimalConverter); break;
            case KnownElements.DecimalKeyFrame: t = typeof(DecimalKeyFrame); break;
            case KnownElements.DecimalKeyFrameCollection: t = typeof(DecimalKeyFrameCollection); break;
            case KnownElements.Decorator: t = typeof(Decorator); break;
            case KnownElements.DefinitionBase: t = typeof(DefinitionBase); break;
            case KnownElements.DependencyObject: t = typeof(DependencyObject); break;
            case KnownElements.DependencyProperty: t = typeof(DependencyProperty); break;
            case KnownElements.DependencyPropertyConverter: t = typeof(DependencyPropertyConverter); break;
            case KnownElements.DialogResultConverter: t = typeof(DialogResultConverter); break;
            case KnownElements.DiffuseMaterial: t = typeof(DiffuseMaterial); break;
            case KnownElements.DirectionalLight: t = typeof(DirectionalLight); break;
            case KnownElements.DiscreteBooleanKeyFrame: t = typeof(DiscreteBooleanKeyFrame); break;
            case KnownElements.DiscreteByteKeyFrame: t = typeof(DiscreteByteKeyFrame); break;
            case KnownElements.DiscreteCharKeyFrame: t = typeof(DiscreteCharKeyFrame); break;
            case KnownElements.DiscreteColorKeyFrame: t = typeof(DiscreteColorKeyFrame); break;
            case KnownElements.DiscreteDecimalKeyFrame: t = typeof(DiscreteDecimalKeyFrame); break;
            case KnownElements.DiscreteDoubleKeyFrame: t = typeof(DiscreteDoubleKeyFrame); break;
            case KnownElements.DiscreteInt16KeyFrame: t = typeof(DiscreteInt16KeyFrame); break;
            case KnownElements.DiscreteInt32KeyFrame: t = typeof(DiscreteInt32KeyFrame); break;
            case KnownElements.DiscreteInt64KeyFrame: t = typeof(DiscreteInt64KeyFrame); break;
            case KnownElements.DiscreteMatrixKeyFrame: t = typeof(DiscreteMatrixKeyFrame); break;
            case KnownElements.DiscreteObjectKeyFrame: t = typeof(DiscreteObjectKeyFrame); break;
            case KnownElements.DiscretePoint3DKeyFrame: t = typeof(DiscretePoint3DKeyFrame); break;
            case KnownElements.DiscretePointKeyFrame: t = typeof(DiscretePointKeyFrame); break;
            case KnownElements.DiscreteQuaternionKeyFrame: t = typeof(DiscreteQuaternionKeyFrame); break;
            case KnownElements.DiscreteRectKeyFrame: t = typeof(DiscreteRectKeyFrame); break;
            case KnownElements.DiscreteRotation3DKeyFrame: t = typeof(DiscreteRotation3DKeyFrame); break;
            case KnownElements.DiscreteSingleKeyFrame: t = typeof(DiscreteSingleKeyFrame); break;
            case KnownElements.DiscreteSizeKeyFrame: t = typeof(DiscreteSizeKeyFrame); break;
            case KnownElements.DiscreteStringKeyFrame: t = typeof(DiscreteStringKeyFrame); break;
            case KnownElements.DiscreteThicknessKeyFrame: t = typeof(DiscreteThicknessKeyFrame); break;
            case KnownElements.DiscreteVector3DKeyFrame: t = typeof(DiscreteVector3DKeyFrame); break;
            case KnownElements.DiscreteVectorKeyFrame: t = typeof(DiscreteVectorKeyFrame); break;
            case KnownElements.DockPanel: t = typeof(DockPanel); break;
            case KnownElements.DocumentPageView: t = typeof(DocumentPageView); break;
            case KnownElements.DocumentReference: t = typeof(DocumentReference); break;
            case KnownElements.DocumentViewer: t = typeof(DocumentViewer); break;
            case KnownElements.DocumentViewerBase: t = typeof(DocumentViewerBase); break;
            case KnownElements.Double: t = typeof(double); break;
            case KnownElements.DoubleAnimation: t = typeof(DoubleAnimation); break;
            case KnownElements.DoubleAnimationBase: t = typeof(DoubleAnimationBase); break;
            case KnownElements.DoubleAnimationUsingKeyFrames: t = typeof(DoubleAnimationUsingKeyFrames); break;
            case KnownElements.DoubleAnimationUsingPath: t = typeof(DoubleAnimationUsingPath); break;
            case KnownElements.DoubleCollection: t = typeof(DoubleCollection); break;
            case KnownElements.DoubleCollectionConverter: t = typeof(DoubleCollectionConverter); break;
            case KnownElements.DoubleConverter: t = typeof(DoubleConverter); break;
            case KnownElements.DoubleIListConverter: t = typeof(DoubleIListConverter); break;
            case KnownElements.DoubleKeyFrame: t = typeof(DoubleKeyFrame); break;
            case KnownElements.DoubleKeyFrameCollection: t = typeof(DoubleKeyFrameCollection); break;
            case KnownElements.Drawing: t = typeof(Media.Drawing); break;
            case KnownElements.DrawingBrush: t = typeof(DrawingBrush); break;
            case KnownElements.DrawingCollection: t = typeof(DrawingCollection); break;
            case KnownElements.DrawingContext: t = typeof(DrawingContext); break;
            case KnownElements.DrawingGroup: t = typeof(DrawingGroup); break;
            case KnownElements.DrawingImage: t = typeof(DrawingImage); break;
            case KnownElements.DrawingVisual: t = typeof(DrawingVisual); break;
            case KnownElements.DropShadowBitmapEffect: t = typeof(DropShadowBitmapEffect); break;
            case KnownElements.Duration: t = typeof(Duration); break;
            case KnownElements.DurationConverter: t = typeof(DurationConverter); break;
            case KnownElements.DynamicResourceExtension: t = typeof(DynamicResourceExtension); break;
            case KnownElements.DynamicResourceExtensionConverter: t = typeof(DynamicResourceExtensionConverter); break;
            case KnownElements.Ellipse: t = typeof(Ellipse); break;
            case KnownElements.EllipseGeometry: t = typeof(EllipseGeometry); break;
            case KnownElements.EmbossBitmapEffect: t = typeof(EmbossBitmapEffect); break;
            case KnownElements.EmissiveMaterial: t = typeof(EmissiveMaterial); break;
            case KnownElements.EnumConverter: t = typeof(EnumConverter); break;
            case KnownElements.EventManager: t = typeof(EventManager); break;
            case KnownElements.EventSetter: t = typeof(EventSetter); break;
            case KnownElements.EventTrigger: t = typeof(EventTrigger); break;
            case KnownElements.Expander: t = typeof(Expander); break;
            case KnownElements.Expression: t = typeof(Expression); break;
            case KnownElements.ExpressionConverter: t = typeof(ExpressionConverter); break;
            case KnownElements.Figure: t = typeof(Figure); break;
            case KnownElements.FigureLength: t = typeof(FigureLength); break;
            case KnownElements.FigureLengthConverter: t = typeof(FigureLengthConverter); break;
            case KnownElements.FixedDocument: t = typeof(FixedDocument); break;
            case KnownElements.FixedDocumentSequence: t = typeof(FixedDocumentSequence); break;
            case KnownElements.FixedPage: t = typeof(FixedPage); break;
            case KnownElements.Floater: t = typeof(Floater); break;
            case KnownElements.FlowDocument: t = typeof(FlowDocument); break;
            case KnownElements.FlowDocumentPageViewer: t = typeof(FlowDocumentPageViewer); break;
            case KnownElements.FlowDocumentReader: t = typeof(FlowDocumentReader); break;
            case KnownElements.FlowDocumentScrollViewer: t = typeof(FlowDocumentScrollViewer); break;
            case KnownElements.FocusManager: t = typeof(FocusManager); break;
            case KnownElements.FontFamily: t = typeof(FontFamily); break;
            case KnownElements.FontFamilyConverter: t = typeof(FontFamilyConverter); break;
            case KnownElements.FontSizeConverter: t = typeof(FontSizeConverter); break;
            case KnownElements.FontStretch: t = typeof(FontStretch); break;
            case KnownElements.FontStretchConverter: t = typeof(FontStretchConverter); break;
            case KnownElements.FontStyle: t = typeof(FontStyle); break;
            case KnownElements.FontStyleConverter: t = typeof(FontStyleConverter); break;
            case KnownElements.FontWeight: t = typeof(FontWeight); break;
            case KnownElements.FontWeightConverter: t = typeof(FontWeightConverter); break;
            case KnownElements.FormatConvertedBitmap: t = typeof(FormatConvertedBitmap); break;
            case KnownElements.Frame: t = typeof(Frame); break;
            case KnownElements.FrameworkContentElement: t = typeof(FrameworkContentElement); break;
            case KnownElements.FrameworkElement: t = typeof(FrameworkElement); break;
            case KnownElements.FrameworkElementFactory: t = typeof(FrameworkElementFactory); break;
            case KnownElements.FrameworkPropertyMetadata: t = typeof(FrameworkPropertyMetadata); break;
            case KnownElements.FrameworkPropertyMetadataOptions: t = typeof(FrameworkPropertyMetadataOptions); break;
            case KnownElements.FrameworkRichTextComposition: t = typeof(FrameworkRichTextComposition); break;
            case KnownElements.FrameworkTemplate: t = typeof(FrameworkTemplate); break;
            case KnownElements.FrameworkTextComposition: t = typeof(FrameworkTextComposition); break;
            case KnownElements.Freezable: t = typeof(Freezable); break;
            case KnownElements.GeneralTransform: t = typeof(GeneralTransform); break;
            case KnownElements.GeneralTransformCollection: t = typeof(GeneralTransformCollection); break;
            case KnownElements.GeneralTransformGroup: t = typeof(GeneralTransformGroup); break;
            case KnownElements.Geometry: t = typeof(Geometry); break;
            case KnownElements.Geometry3D: t = typeof(Geometry3D); break;
            case KnownElements.GeometryCollection: t = typeof(GeometryCollection); break;
            case KnownElements.GeometryConverter: t = typeof(GeometryConverter); break;
            case KnownElements.GeometryDrawing: t = typeof(GeometryDrawing); break;
            case KnownElements.GeometryGroup: t = typeof(GeometryGroup); break;
            case KnownElements.GeometryModel3D: t = typeof(GeometryModel3D); break;
            case KnownElements.GestureRecognizer: t = typeof(GestureRecognizer); break;
            case KnownElements.GifBitmapDecoder: t = typeof(GifBitmapDecoder); break;
            case KnownElements.GifBitmapEncoder: t = typeof(GifBitmapEncoder); break;
            case KnownElements.GlyphRun: t = typeof(GlyphRun); break;
            case KnownElements.GlyphRunDrawing: t = typeof(GlyphRunDrawing); break;
            case KnownElements.GlyphTypeface: t = typeof(GlyphTypeface); break;
            case KnownElements.Glyphs: t = typeof(Glyphs); break;
            case KnownElements.GradientBrush: t = typeof(GradientBrush); break;
            case KnownElements.GradientStop: t = typeof(GradientStop); break;
            case KnownElements.GradientStopCollection: t = typeof(GradientStopCollection); break;
            case KnownElements.Grid: t = typeof(Grid); break;
            case KnownElements.GridLength: t = typeof(GridLength); break;
            case KnownElements.GridLengthConverter: t = typeof(GridLengthConverter); break;
            case KnownElements.GridSplitter: t = typeof(GridSplitter); break;
            case KnownElements.GridView: t = typeof(GridView); break;
            case KnownElements.GridViewColumn: t = typeof(GridViewColumn); break;
            case KnownElements.GridViewColumnHeader: t = typeof(GridViewColumnHeader); break;
            case KnownElements.GridViewHeaderRowPresenter: t = typeof(GridViewHeaderRowPresenter); break;
            case KnownElements.GridViewRowPresenter: t = typeof(GridViewRowPresenter); break;
            case KnownElements.GridViewRowPresenterBase: t = typeof(GridViewRowPresenterBase); break;
            case KnownElements.GroupBox: t = typeof(GroupBox); break;
            case KnownElements.GroupItem: t = typeof(GroupItem); break;
            case KnownElements.Guid: t = typeof(Guid); break;
            case KnownElements.GuidConverter: t = typeof(GuidConverter); break;
            case KnownElements.GuidelineSet: t = typeof(GuidelineSet); break;
            case KnownElements.HeaderedContentControl: t = typeof(HeaderedContentControl); break;
            case KnownElements.HeaderedItemsControl: t = typeof(HeaderedItemsControl); break;
            case KnownElements.HierarchicalDataTemplate: t = typeof(HierarchicalDataTemplate); break;
            case KnownElements.HostVisual: t = typeof(HostVisual); break;
            case KnownElements.Hyperlink: t = typeof(Hyperlink); break;
            case KnownElements.IAddChild: t = typeof(IAddChild); break;
            case KnownElements.IAddChildInternal: t = typeof(IAddChildInternal); break;
            case KnownElements.ICommand: t = typeof(ICommand); break;
            case KnownElements.IComponentConnector: t = typeof(IComponentConnector); break;
            case KnownElements.INameScope: t = typeof(INameScope); break;
            case KnownElements.IStyleConnector: t = typeof(IStyleConnector); break;
            case KnownElements.IconBitmapDecoder: t = typeof(IconBitmapDecoder); break;
            case KnownElements.Image: t = typeof(Image); break;
            case KnownElements.ImageBrush: t = typeof(ImageBrush); break;
            case KnownElements.ImageDrawing: t = typeof(ImageDrawing); break;
            case KnownElements.ImageMetadata: t = typeof(ImageMetadata); break;
            case KnownElements.ImageSource: t = typeof(ImageSource); break;
            case KnownElements.ImageSourceConverter: t = typeof(ImageSourceConverter); break;
            case KnownElements.InPlaceBitmapMetadataWriter: t = typeof(InPlaceBitmapMetadataWriter); break;
            case KnownElements.InkCanvas: t = typeof(InkCanvas); break;
            case KnownElements.InkPresenter: t = typeof(InkPresenter); break;
            case KnownElements.Inline: t = typeof(Inline); break;
            case KnownElements.InlineCollection: t = typeof(InlineCollection); break;
            case KnownElements.InlineUIContainer: t = typeof(InlineUIContainer); break;
            case KnownElements.InputBinding: t = typeof(InputBinding); break;
            case KnownElements.InputDevice: t = typeof(InputDevice); break;
            case KnownElements.InputLanguageManager: t = typeof(InputLanguageManager); break;
            case KnownElements.InputManager: t = typeof(InputManager); break;
            case KnownElements.InputMethod: t = typeof(InputMethod); break;
            case KnownElements.InputScope: t = typeof(InputScope); break;
            case KnownElements.InputScopeConverter: t = typeof(InputScopeConverter); break;
            case KnownElements.InputScopeName: t = typeof(InputScopeName); break;
            case KnownElements.InputScopeNameConverter: t = typeof(InputScopeNameConverter); break;
            case KnownElements.Int16: t = typeof(short); break;
            case KnownElements.Int16Animation: t = typeof(Int16Animation); break;
            case KnownElements.Int16AnimationBase: t = typeof(Int16AnimationBase); break;
            case KnownElements.Int16AnimationUsingKeyFrames: t = typeof(Int16AnimationUsingKeyFrames); break;
            case KnownElements.Int16Converter: t = typeof(Int16Converter); break;
            case KnownElements.Int16KeyFrame: t = typeof(Int16KeyFrame); break;
            case KnownElements.Int16KeyFrameCollection: t = typeof(Int16KeyFrameCollection); break;
            case KnownElements.Int32: t = typeof(int); break;
            case KnownElements.Int32Animation: t = typeof(Int32Animation); break;
            case KnownElements.Int32AnimationBase: t = typeof(Int32AnimationBase); break;
            case KnownElements.Int32AnimationUsingKeyFrames: t = typeof(Int32AnimationUsingKeyFrames); break;
            case KnownElements.Int32Collection: t = typeof(Int32Collection); break;
            case KnownElements.Int32CollectionConverter: t = typeof(Int32CollectionConverter); break;
            case KnownElements.Int32Converter: t = typeof(Int32Converter); break;
            case KnownElements.Int32KeyFrame: t = typeof(Int32KeyFrame); break;
            case KnownElements.Int32KeyFrameCollection: t = typeof(Int32KeyFrameCollection); break;
            case KnownElements.Int32Rect: t = typeof(Int32Rect); break;
            case KnownElements.Int32RectConverter: t = typeof(Int32RectConverter); break;
            case KnownElements.Int64: t = typeof(long); break;
            case KnownElements.Int64Animation: t = typeof(Int64Animation); break;
            case KnownElements.Int64AnimationBase: t = typeof(Int64AnimationBase); break;
            case KnownElements.Int64AnimationUsingKeyFrames: t = typeof(Int64AnimationUsingKeyFrames); break;
            case KnownElements.Int64Converter: t = typeof(Int64Converter); break;
            case KnownElements.Int64KeyFrame: t = typeof(Int64KeyFrame); break;
            case KnownElements.Int64KeyFrameCollection: t = typeof(Int64KeyFrameCollection); break;
            case KnownElements.Italic: t = typeof(Italic); break;
            case KnownElements.ItemCollection: t = typeof(ItemCollection); break;
            case KnownElements.ItemsControl: t = typeof(ItemsControl); break;
            case KnownElements.ItemsPanelTemplate: t = typeof(ItemsPanelTemplate); break;
            case KnownElements.ItemsPresenter: t = typeof(ItemsPresenter); break;
            case KnownElements.JournalEntry: t = typeof(JournalEntry); break;
            case KnownElements.JournalEntryListConverter: t = typeof(JournalEntryListConverter); break;
            case KnownElements.JournalEntryUnifiedViewConverter: t = typeof(JournalEntryUnifiedViewConverter); break;
            case KnownElements.JpegBitmapDecoder: t = typeof(JpegBitmapDecoder); break;
            case KnownElements.JpegBitmapEncoder: t = typeof(JpegBitmapEncoder); break;
            case KnownElements.KeyBinding: t = typeof(KeyBinding); break;
            case KnownElements.KeyConverter: t = typeof(KeyConverter); break;
            case KnownElements.KeyGesture: t = typeof(KeyGesture); break;
            case KnownElements.KeyGestureConverter: t = typeof(KeyGestureConverter); break;
            case KnownElements.KeySpline: t = typeof(KeySpline); break;
            case KnownElements.KeySplineConverter: t = typeof(KeySplineConverter); break;
            case KnownElements.KeyTime: t = typeof(KeyTime); break;
            case KnownElements.KeyTimeConverter: t = typeof(KeyTimeConverter); break;
            case KnownElements.KeyboardDevice: t = typeof(KeyboardDevice); break;
            case KnownElements.Label: t = typeof(Label); break;
            case KnownElements.LateBoundBitmapDecoder: t = typeof(LateBoundBitmapDecoder); break;
            case KnownElements.LengthConverter: t = typeof(LengthConverter); break;
            case KnownElements.Light: t = typeof(Light); break;
            case KnownElements.Line: t = typeof(Line); break;
            case KnownElements.LineBreak: t = typeof(LineBreak); break;
            case KnownElements.LineGeometry: t = typeof(LineGeometry); break;
            case KnownElements.LineSegment: t = typeof(LineSegment); break;
            case KnownElements.LinearByteKeyFrame: t = typeof(LinearByteKeyFrame); break;
            case KnownElements.LinearColorKeyFrame: t = typeof(LinearColorKeyFrame); break;
            case KnownElements.LinearDecimalKeyFrame: t = typeof(LinearDecimalKeyFrame); break;
            case KnownElements.LinearDoubleKeyFrame: t = typeof(LinearDoubleKeyFrame); break;
            case KnownElements.LinearGradientBrush: t = typeof(LinearGradientBrush); break;
            case KnownElements.LinearInt16KeyFrame: t = typeof(LinearInt16KeyFrame); break;
            case KnownElements.LinearInt32KeyFrame: t = typeof(LinearInt32KeyFrame); break;
            case KnownElements.LinearInt64KeyFrame: t = typeof(LinearInt64KeyFrame); break;
            case KnownElements.LinearPoint3DKeyFrame: t = typeof(LinearPoint3DKeyFrame); break;
            case KnownElements.LinearPointKeyFrame: t = typeof(LinearPointKeyFrame); break;
            case KnownElements.LinearQuaternionKeyFrame: t = typeof(LinearQuaternionKeyFrame); break;
            case KnownElements.LinearRectKeyFrame: t = typeof(LinearRectKeyFrame); break;
            case KnownElements.LinearRotation3DKeyFrame: t = typeof(LinearRotation3DKeyFrame); break;
            case KnownElements.LinearSingleKeyFrame: t = typeof(LinearSingleKeyFrame); break;
            case KnownElements.LinearSizeKeyFrame: t = typeof(LinearSizeKeyFrame); break;
            case KnownElements.LinearThicknessKeyFrame: t = typeof(LinearThicknessKeyFrame); break;
            case KnownElements.LinearVector3DKeyFrame: t = typeof(LinearVector3DKeyFrame); break;
            case KnownElements.LinearVectorKeyFrame: t = typeof(LinearVectorKeyFrame); break;
            case KnownElements.List: t = typeof(List); break;
            case KnownElements.ListBox: t = typeof(ListBox); break;
            case KnownElements.ListBoxItem: t = typeof(ListBoxItem); break;
            case KnownElements.ListCollectionView: t = typeof(ListCollectionView); break;
            case KnownElements.ListItem: t = typeof(ListItem); break;
            case KnownElements.ListView: t = typeof(ListView); break;
            case KnownElements.ListViewItem: t = typeof(ListViewItem); break;
            case KnownElements.Localization: t = typeof(Localization); break;
            case KnownElements.LostFocusEventManager: t = typeof(LostFocusEventManager); break;
            case KnownElements.MarkupExtension: t = typeof(MarkupExtension); break;
            case KnownElements.Material: t = typeof(Material); break;
            case KnownElements.MaterialCollection: t = typeof(MaterialCollection); break;
            case KnownElements.MaterialGroup: t = typeof(MaterialGroup); break;
            case KnownElements.Matrix: t = typeof(Matrix); break;
            case KnownElements.Matrix3D: t = typeof(Matrix3D); break;
            case KnownElements.Matrix3DConverter: t = typeof(Matrix3DConverter); break;
            case KnownElements.MatrixAnimationBase: t = typeof(MatrixAnimationBase); break;
            case KnownElements.MatrixAnimationUsingKeyFrames: t = typeof(MatrixAnimationUsingKeyFrames); break;
            case KnownElements.MatrixAnimationUsingPath: t = typeof(MatrixAnimationUsingPath); break;
            case KnownElements.MatrixCamera: t = typeof(MatrixCamera); break;
            case KnownElements.MatrixConverter: t = typeof(MatrixConverter); break;
            case KnownElements.MatrixKeyFrame: t = typeof(MatrixKeyFrame); break;
            case KnownElements.MatrixKeyFrameCollection: t = typeof(MatrixKeyFrameCollection); break;
            case KnownElements.MatrixTransform: t = typeof(MatrixTransform); break;
            case KnownElements.MatrixTransform3D: t = typeof(MatrixTransform3D); break;
            case KnownElements.MediaClock: t = typeof(MediaClock); break;
            case KnownElements.MediaElement: t = typeof(MediaElement); break;
            case KnownElements.MediaPlayer: t = typeof(MediaPlayer); break;
            case KnownElements.MediaTimeline: t = typeof(MediaTimeline); break;
            case KnownElements.Menu: t = typeof(Menu); break;
            case KnownElements.MenuBase: t = typeof(MenuBase); break;
            case KnownElements.MenuItem: t = typeof(MenuItem); break;
            case KnownElements.MenuScrollingVisibilityConverter: t = typeof(MenuScrollingVisibilityConverter); break;
            case KnownElements.MeshGeometry3D: t = typeof(MeshGeometry3D); break;
            case KnownElements.Model3D: t = typeof(Model3D); break;
            case KnownElements.Model3DCollection: t = typeof(Model3DCollection); break;
            case KnownElements.Model3DGroup: t = typeof(Model3DGroup); break;
            case KnownElements.ModelVisual3D: t = typeof(ModelVisual3D); break;
            case KnownElements.ModifierKeysConverter: t = typeof(ModifierKeysConverter); break;
            case KnownElements.MouseActionConverter: t = typeof(MouseActionConverter); break;
            case KnownElements.MouseBinding: t = typeof(MouseBinding); break;
            case KnownElements.MouseDevice: t = typeof(MouseDevice); break;
            case KnownElements.MouseGesture: t = typeof(MouseGesture); break;
            case KnownElements.MouseGestureConverter: t = typeof(MouseGestureConverter); break;
            case KnownElements.MultiBinding: t = typeof(MultiBinding); break;
            case KnownElements.MultiBindingExpression: t = typeof(MultiBindingExpression); break;
            case KnownElements.MultiDataTrigger: t = typeof(MultiDataTrigger); break;
            case KnownElements.MultiTrigger: t = typeof(MultiTrigger); break;
            case KnownElements.NameScope: t = typeof(NameScope); break;
            case KnownElements.NavigationWindow: t = typeof(NavigationWindow); break;
            case KnownElements.NullExtension: t = typeof(NullExtension); break;
            case KnownElements.NullableBoolConverter: t = typeof(NullableBoolConverter); break;
            case KnownElements.NullableConverter: t = typeof(NullableConverter); break;
            case KnownElements.NumberSubstitution: t = typeof(NumberSubstitution); break;
            case KnownElements.Object: t = typeof(object); break;
            case KnownElements.ObjectAnimationBase: t = typeof(ObjectAnimationBase); break;
            case KnownElements.ObjectAnimationUsingKeyFrames: t = typeof(ObjectAnimationUsingKeyFrames); break;
            case KnownElements.ObjectDataProvider: t = typeof(ObjectDataProvider); break;
            case KnownElements.ObjectKeyFrame: t = typeof(ObjectKeyFrame); break;
            case KnownElements.ObjectKeyFrameCollection: t = typeof(ObjectKeyFrameCollection); break;
            case KnownElements.OrthographicCamera: t = typeof(OrthographicCamera); break;
            case KnownElements.OuterGlowBitmapEffect: t = typeof(OuterGlowBitmapEffect); break;
            case KnownElements.Page: t = typeof(Page); break;
            case KnownElements.PageContent: t = typeof(PageContent); break;
            case KnownElements.PageFunctionBase: t = typeof(PageFunctionBase); break;
            case KnownElements.Panel: t = typeof(Panel); break;
            case KnownElements.Paragraph: t = typeof(Paragraph); break;
            case KnownElements.ParallelTimeline: t = typeof(ParallelTimeline); break;
            case KnownElements.ParserContext: t = typeof(ParserContext); break;
            case KnownElements.PasswordBox: t = typeof(PasswordBox); break;
            case KnownElements.Path: t = typeof(Path); break;
            case KnownElements.PathFigure: t = typeof(PathFigure); break;
            case KnownElements.PathFigureCollection: t = typeof(PathFigureCollection); break;
            case KnownElements.PathFigureCollectionConverter: t = typeof(PathFigureCollectionConverter); break;
            case KnownElements.PathGeometry: t = typeof(PathGeometry); break;
            case KnownElements.PathSegment: t = typeof(PathSegment); break;
            case KnownElements.PathSegmentCollection: t = typeof(PathSegmentCollection); break;
            case KnownElements.PauseStoryboard: t = typeof(PauseStoryboard); break;
            case KnownElements.Pen: t = typeof(Pen); break;
            case KnownElements.PerspectiveCamera: t = typeof(PerspectiveCamera); break;
            case KnownElements.PixelFormat: t = typeof(PixelFormat); break;
            case KnownElements.PixelFormatConverter: t = typeof(PixelFormatConverter); break;
            case KnownElements.PngBitmapDecoder: t = typeof(PngBitmapDecoder); break;
            case KnownElements.PngBitmapEncoder: t = typeof(PngBitmapEncoder); break;
            case KnownElements.Point: t = typeof(Point); break;
            case KnownElements.Point3D: t = typeof(Point3D); break;
            case KnownElements.Point3DAnimation: t = typeof(Point3DAnimation); break;
            case KnownElements.Point3DAnimationBase: t = typeof(Point3DAnimationBase); break;
            case KnownElements.Point3DAnimationUsingKeyFrames: t = typeof(Point3DAnimationUsingKeyFrames); break;
            case KnownElements.Point3DCollection: t = typeof(Point3DCollection); break;
            case KnownElements.Point3DCollectionConverter: t = typeof(Point3DCollectionConverter); break;
            case KnownElements.Point3DConverter: t = typeof(Point3DConverter); break;
            case KnownElements.Point3DKeyFrame: t = typeof(Point3DKeyFrame); break;
            case KnownElements.Point3DKeyFrameCollection: t = typeof(Point3DKeyFrameCollection); break;
            case KnownElements.Point4D: t = typeof(Point4D); break;
            case KnownElements.Point4DConverter: t = typeof(Point4DConverter); break;
            case KnownElements.PointAnimation: t = typeof(PointAnimation); break;
            case KnownElements.PointAnimationBase: t = typeof(PointAnimationBase); break;
            case KnownElements.PointAnimationUsingKeyFrames: t = typeof(PointAnimationUsingKeyFrames); break;
            case KnownElements.PointAnimationUsingPath: t = typeof(PointAnimationUsingPath); break;
            case KnownElements.PointCollection: t = typeof(PointCollection); break;
            case KnownElements.PointCollectionConverter: t = typeof(PointCollectionConverter); break;
            case KnownElements.PointConverter: t = typeof(PointConverter); break;
            case KnownElements.PointIListConverter: t = typeof(PointIListConverter); break;
            case KnownElements.PointKeyFrame: t = typeof(PointKeyFrame); break;
            case KnownElements.PointKeyFrameCollection: t = typeof(PointKeyFrameCollection); break;
            case KnownElements.PointLight: t = typeof(PointLight); break;
            case KnownElements.PointLightBase: t = typeof(PointLightBase); break;
            case KnownElements.PolyBezierSegment: t = typeof(PolyBezierSegment); break;
            case KnownElements.PolyLineSegment: t = typeof(PolyLineSegment); break;
            case KnownElements.PolyQuadraticBezierSegment: t = typeof(PolyQuadraticBezierSegment); break;
            case KnownElements.Polygon: t = typeof(Polygon); break;
            case KnownElements.Polyline: t = typeof(Polyline); break;
            case KnownElements.Popup: t = typeof(Popup); break;
            case KnownElements.PresentationSource: t = typeof(PresentationSource); break;
            case KnownElements.PriorityBinding: t = typeof(PriorityBinding); break;
            case KnownElements.PriorityBindingExpression: t = typeof(PriorityBindingExpression); break;
            case KnownElements.ProgressBar: t = typeof(ProgressBar); break;
            case KnownElements.ProjectionCamera: t = typeof(ProjectionCamera); break;
            case KnownElements.PropertyPath: t = typeof(PropertyPath); break;
            case KnownElements.PropertyPathConverter: t = typeof(PropertyPathConverter); break;
            case KnownElements.QuadraticBezierSegment: t = typeof(QuadraticBezierSegment); break;
            case KnownElements.Quaternion: t = typeof(Quaternion); break;
            case KnownElements.QuaternionAnimation: t = typeof(QuaternionAnimation); break;
            case KnownElements.QuaternionAnimationBase: t = typeof(QuaternionAnimationBase); break;
            case KnownElements.QuaternionAnimationUsingKeyFrames: t = typeof(QuaternionAnimationUsingKeyFrames); break;
            case KnownElements.QuaternionConverter: t = typeof(QuaternionConverter); break;
            case KnownElements.QuaternionKeyFrame: t = typeof(QuaternionKeyFrame); break;
            case KnownElements.QuaternionKeyFrameCollection: t = typeof(QuaternionKeyFrameCollection); break;
            case KnownElements.QuaternionRotation3D: t = typeof(QuaternionRotation3D); break;
            case KnownElements.RadialGradientBrush: t = typeof(RadialGradientBrush); break;
            case KnownElements.RadioButton: t = typeof(RadioButton); break;
            case KnownElements.RangeBase: t = typeof(RangeBase); break;
            case KnownElements.Rect: t = typeof(Rect); break;
            case KnownElements.Rect3D: t = typeof(Rect3D); break;
            case KnownElements.Rect3DConverter: t = typeof(Rect3DConverter); break;
            case KnownElements.RectAnimation: t = typeof(RectAnimation); break;
            case KnownElements.RectAnimationBase: t = typeof(RectAnimationBase); break;
            case KnownElements.RectAnimationUsingKeyFrames: t = typeof(RectAnimationUsingKeyFrames); break;
            case KnownElements.RectConverter: t = typeof(RectConverter); break;
            case KnownElements.RectKeyFrame: t = typeof(RectKeyFrame); break;
            case KnownElements.RectKeyFrameCollection: t = typeof(RectKeyFrameCollection); break;
            case KnownElements.Rectangle: t = typeof(Rectangle); break;
            case KnownElements.RectangleGeometry: t = typeof(RectangleGeometry); break;
            case KnownElements.RelativeSource: t = typeof(RelativeSource); break;
            case KnownElements.RemoveStoryboard: t = typeof(RemoveStoryboard); break;
            case KnownElements.RenderOptions: t = typeof(RenderOptions); break;
            case KnownElements.RenderTargetBitmap: t = typeof(RenderTargetBitmap); break;
            case KnownElements.RepeatBehavior: t = typeof(RepeatBehavior); break;
            case KnownElements.RepeatBehaviorConverter: t = typeof(RepeatBehaviorConverter); break;
            case KnownElements.RepeatButton: t = typeof(RepeatButton); break;
            case KnownElements.ResizeGrip: t = typeof(ResizeGrip); break;
            case KnownElements.ResourceDictionary: t = typeof(ResourceDictionary); break;
            case KnownElements.ResourceKey: t = typeof(ResourceKey); break;
            case KnownElements.ResumeStoryboard: t = typeof(ResumeStoryboard); break;
            case KnownElements.RichTextBox: t = typeof(RichTextBox); break;
            case KnownElements.RotateTransform: t = typeof(RotateTransform); break;
            case KnownElements.RotateTransform3D: t = typeof(RotateTransform3D); break;
            case KnownElements.Rotation3D: t = typeof(Rotation3D); break;
            case KnownElements.Rotation3DAnimation: t = typeof(Rotation3DAnimation); break;
            case KnownElements.Rotation3DAnimationBase: t = typeof(Rotation3DAnimationBase); break;
            case KnownElements.Rotation3DAnimationUsingKeyFrames: t = typeof(Rotation3DAnimationUsingKeyFrames); break;
            case KnownElements.Rotation3DKeyFrame: t = typeof(Rotation3DKeyFrame); break;
            case KnownElements.Rotation3DKeyFrameCollection: t = typeof(Rotation3DKeyFrameCollection); break;
            case KnownElements.RoutedCommand: t = typeof(RoutedCommand); break;
            case KnownElements.RoutedEvent: t = typeof(RoutedEvent); break;
            case KnownElements.RoutedEventConverter: t = typeof(RoutedEventConverter); break;
            case KnownElements.RoutedUICommand: t = typeof(RoutedUICommand); break;
            case KnownElements.RoutingStrategy: t = typeof(RoutingStrategy); break;
            case KnownElements.RowDefinition: t = typeof(RowDefinition); break;
            case KnownElements.Run: t = typeof(Run); break;
            case KnownElements.RuntimeNamePropertyAttribute: t = typeof(RuntimeNamePropertyAttribute); break;
            case KnownElements.SByte: t = typeof(sbyte); break;
            case KnownElements.SByteConverter: t = typeof(SByteConverter); break;
            case KnownElements.ScaleTransform: t = typeof(ScaleTransform); break;
            case KnownElements.ScaleTransform3D: t = typeof(ScaleTransform3D); break;
            case KnownElements.ScrollBar: t = typeof(ScrollBar); break;
            case KnownElements.ScrollContentPresenter: t = typeof(ScrollContentPresenter); break;
            case KnownElements.ScrollViewer: t = typeof(ScrollViewer); break;
            case KnownElements.Section: t = typeof(Section); break;
            case KnownElements.SeekStoryboard: t = typeof(SeekStoryboard); break;
            case KnownElements.Selector: t = typeof(Selector); break;
            case KnownElements.Separator: t = typeof(Separator); break;
            case KnownElements.SetStoryboardSpeedRatio: t = typeof(SetStoryboardSpeedRatio); break;
            case KnownElements.Setter: t = typeof(Setter); break;
            case KnownElements.SetterBase: t = typeof(SetterBase); break;
            case KnownElements.Shape: t = typeof(Shape); break;
            case KnownElements.Single: t = typeof(float); break;
            case KnownElements.SingleAnimation: t = typeof(SingleAnimation); break;
            case KnownElements.SingleAnimationBase: t = typeof(SingleAnimationBase); break;
            case KnownElements.SingleAnimationUsingKeyFrames: t = typeof(SingleAnimationUsingKeyFrames); break;
            case KnownElements.SingleConverter: t = typeof(SingleConverter); break;
            case KnownElements.SingleKeyFrame: t = typeof(SingleKeyFrame); break;
            case KnownElements.SingleKeyFrameCollection: t = typeof(SingleKeyFrameCollection); break;
            case KnownElements.Size: t = typeof(Size); break;
            case KnownElements.Size3D: t = typeof(Size3D); break;
            case KnownElements.Size3DConverter: t = typeof(Size3DConverter); break;
            case KnownElements.SizeAnimation: t = typeof(SizeAnimation); break;
            case KnownElements.SizeAnimationBase: t = typeof(SizeAnimationBase); break;
            case KnownElements.SizeAnimationUsingKeyFrames: t = typeof(SizeAnimationUsingKeyFrames); break;
            case KnownElements.SizeConverter: t = typeof(SizeConverter); break;
            case KnownElements.SizeKeyFrame: t = typeof(SizeKeyFrame); break;
            case KnownElements.SizeKeyFrameCollection: t = typeof(SizeKeyFrameCollection); break;
            case KnownElements.SkewTransform: t = typeof(SkewTransform); break;
            case KnownElements.SkipStoryboardToFill: t = typeof(SkipStoryboardToFill); break;
            case KnownElements.Slider: t = typeof(Slider); break;
            case KnownElements.SolidColorBrush: t = typeof(SolidColorBrush); break;
            case KnownElements.SoundPlayerAction: t = typeof(SoundPlayerAction); break;
            case KnownElements.Span: t = typeof(Span); break;
            case KnownElements.SpecularMaterial: t = typeof(SpecularMaterial); break;
            case KnownElements.SpellCheck: t = typeof(SpellCheck); break;
            case KnownElements.SplineByteKeyFrame: t = typeof(SplineByteKeyFrame); break;
            case KnownElements.SplineColorKeyFrame: t = typeof(SplineColorKeyFrame); break;
            case KnownElements.SplineDecimalKeyFrame: t = typeof(SplineDecimalKeyFrame); break;
            case KnownElements.SplineDoubleKeyFrame: t = typeof(SplineDoubleKeyFrame); break;
            case KnownElements.SplineInt16KeyFrame: t = typeof(SplineInt16KeyFrame); break;
            case KnownElements.SplineInt32KeyFrame: t = typeof(SplineInt32KeyFrame); break;
            case KnownElements.SplineInt64KeyFrame: t = typeof(SplineInt64KeyFrame); break;
            case KnownElements.SplinePoint3DKeyFrame: t = typeof(SplinePoint3DKeyFrame); break;
            case KnownElements.SplinePointKeyFrame: t = typeof(SplinePointKeyFrame); break;
            case KnownElements.SplineQuaternionKeyFrame: t = typeof(SplineQuaternionKeyFrame); break;
            case KnownElements.SplineRectKeyFrame: t = typeof(SplineRectKeyFrame); break;
            case KnownElements.SplineRotation3DKeyFrame: t = typeof(SplineRotation3DKeyFrame); break;
            case KnownElements.SplineSingleKeyFrame: t = typeof(SplineSingleKeyFrame); break;
            case KnownElements.SplineSizeKeyFrame: t = typeof(SplineSizeKeyFrame); break;
            case KnownElements.SplineThicknessKeyFrame: t = typeof(SplineThicknessKeyFrame); break;
            case KnownElements.SplineVector3DKeyFrame: t = typeof(SplineVector3DKeyFrame); break;
            case KnownElements.SplineVectorKeyFrame: t = typeof(SplineVectorKeyFrame); break;
            case KnownElements.SpotLight: t = typeof(SpotLight); break;
            case KnownElements.StackPanel: t = typeof(StackPanel); break;
            case KnownElements.StaticExtension: t = typeof(StaticExtension); break;
            case KnownElements.StaticResourceExtension: t = typeof(StaticResourceExtension); break;
            case KnownElements.StatusBar: t = typeof(StatusBar); break;
            case KnownElements.StatusBarItem: t = typeof(StatusBarItem); break;
            case KnownElements.StickyNoteControl: t = typeof(StickyNoteControl); break;
            case KnownElements.StopStoryboard: t = typeof(StopStoryboard); break;
            case KnownElements.Storyboard: t = typeof(Storyboard); break;
            case KnownElements.StreamGeometry: t = typeof(StreamGeometry); break;
            case KnownElements.StreamGeometryContext: t = typeof(StreamGeometryContext); break;
            case KnownElements.StreamResourceInfo: t = typeof(StreamResourceInfo); break;
            case KnownElements.String: t = typeof(string); break;
            case KnownElements.StringAnimationBase: t = typeof(StringAnimationBase); break;
            case KnownElements.StringAnimationUsingKeyFrames: t = typeof(StringAnimationUsingKeyFrames); break;
            case KnownElements.StringConverter: t = typeof(StringConverter); break;
            case KnownElements.StringKeyFrame: t = typeof(StringKeyFrame); break;
            case KnownElements.StringKeyFrameCollection: t = typeof(StringKeyFrameCollection); break;
            case KnownElements.StrokeCollection: t = typeof(StrokeCollection); break;
            case KnownElements.StrokeCollectionConverter: t = typeof(StrokeCollectionConverter); break;
            case KnownElements.Style: t = typeof(Style); break;
            case KnownElements.Stylus: t = typeof(Stylus); break;
            case KnownElements.StylusDevice: t = typeof(StylusDevice); break;
            case KnownElements.TabControl: t = typeof(TabControl); break;
            case KnownElements.TabItem: t = typeof(TabItem); break;
            case KnownElements.TabPanel: t = typeof(TabPanel); break;
            case KnownElements.Table: t = typeof(Table); break;
            case KnownElements.TableCell: t = typeof(TableCell); break;
            case KnownElements.TableColumn: t = typeof(TableColumn); break;
            case KnownElements.TableRow: t = typeof(TableRow); break;
            case KnownElements.TableRowGroup: t = typeof(TableRowGroup); break;
            case KnownElements.TabletDevice: t = typeof(TabletDevice); break;
            case KnownElements.TemplateBindingExpression: t = typeof(TemplateBindingExpression); break;
            case KnownElements.TemplateBindingExpressionConverter:
                t = typeof(TemplateBindingExpressionConverter); break;
            case KnownElements.TemplateBindingExtension: t = typeof(TemplateBindingExtension); break;
            case KnownElements.TemplateBindingExtensionConverter: t = typeof(TemplateBindingExtensionConverter); break;
            case KnownElements.TemplateKey: t = typeof(TemplateKey); break;
            case KnownElements.TemplateKeyConverter: t = typeof(TemplateKeyConverter); break;
            case KnownElements.TextBlock: t = typeof(TextBlock); break;
            case KnownElements.TextBox: t = typeof(TextBox); break;
            case KnownElements.TextBoxBase: t = typeof(TextBoxBase); break;
            case KnownElements.TextComposition: t = typeof(TextComposition); break;
            case KnownElements.TextCompositionManager: t = typeof(TextCompositionManager); break;
            case KnownElements.TextDecoration: t = typeof(TextDecoration); break;
            case KnownElements.TextDecorationCollection: t = typeof(TextDecorationCollection); break;
            case KnownElements.TextDecorationCollectionConverter: t = typeof(TextDecorationCollectionConverter); break;
            case KnownElements.TextEffect: t = typeof(TextEffect); break;
            case KnownElements.TextEffectCollection: t = typeof(TextEffectCollection); break;
            case KnownElements.TextElement: t = typeof(TextElement); break;
            case KnownElements.TextSearch: t = typeof(TextSearch); break;
            case KnownElements.ThemeDictionaryExtension: t = typeof(ThemeDictionaryExtension); break;
            case KnownElements.Thickness: t = typeof(Thickness); break;
            case KnownElements.ThicknessAnimation: t = typeof(ThicknessAnimation); break;
            case KnownElements.ThicknessAnimationBase: t = typeof(ThicknessAnimationBase); break;
            case KnownElements.ThicknessAnimationUsingKeyFrames: t = typeof(ThicknessAnimationUsingKeyFrames); break;
            case KnownElements.ThicknessConverter: t = typeof(ThicknessConverter); break;
            case KnownElements.ThicknessKeyFrame: t = typeof(ThicknessKeyFrame); break;
            case KnownElements.ThicknessKeyFrameCollection: t = typeof(ThicknessKeyFrameCollection); break;
            case KnownElements.Thumb: t = typeof(Thumb); break;
            case KnownElements.TickBar: t = typeof(TickBar); break;
            case KnownElements.TiffBitmapDecoder: t = typeof(TiffBitmapDecoder); break;
            case KnownElements.TiffBitmapEncoder: t = typeof(TiffBitmapEncoder); break;
            case KnownElements.TileBrush: t = typeof(TileBrush); break;
            case KnownElements.TimeSpan: t = typeof(TimeSpan); break;
            case KnownElements.TimeSpanConverter: t = typeof(TimeSpanConverter); break;
            case KnownElements.Timeline: t = typeof(Timeline); break;
            case KnownElements.TimelineCollection: t = typeof(TimelineCollection); break;
            case KnownElements.TimelineGroup: t = typeof(TimelineGroup); break;
            case KnownElements.ToggleButton: t = typeof(ToggleButton); break;
            case KnownElements.ToolBar: t = typeof(ToolBar); break;
            case KnownElements.ToolBarOverflowPanel: t = typeof(ToolBarOverflowPanel); break;
            case KnownElements.ToolBarPanel: t = typeof(ToolBarPanel); break;
            case KnownElements.ToolBarTray: t = typeof(ToolBarTray); break;
            case KnownElements.ToolTip: t = typeof(ToolTip); break;
            case KnownElements.ToolTipService: t = typeof(ToolTipService); break;
            case KnownElements.Track: t = typeof(Track); break;
            case KnownElements.Transform: t = typeof(Transform); break;
            case KnownElements.Transform3D: t = typeof(Transform3D); break;
            case KnownElements.Transform3DCollection: t = typeof(Transform3DCollection); break;
            case KnownElements.Transform3DGroup: t = typeof(Transform3DGroup); break;
            case KnownElements.TransformCollection: t = typeof(TransformCollection); break;
            case KnownElements.TransformConverter: t = typeof(TransformConverter); break;
            case KnownElements.TransformGroup: t = typeof(TransformGroup); break;
            case KnownElements.TransformedBitmap: t = typeof(TransformedBitmap); break;
            case KnownElements.TranslateTransform: t = typeof(TranslateTransform); break;
            case KnownElements.TranslateTransform3D: t = typeof(TranslateTransform3D); break;
            case KnownElements.TreeView: t = typeof(TreeView); break;
            case KnownElements.TreeViewItem: t = typeof(TreeViewItem); break;
            case KnownElements.Trigger: t = typeof(Trigger); break;
            case KnownElements.TriggerAction: t = typeof(TriggerAction); break;
            case KnownElements.TriggerBase: t = typeof(TriggerBase); break;
            case KnownElements.TypeExtension: t = typeof(TypeExtension); break;
            case KnownElements.TypeTypeConverter: t = typeof(TypeTypeConverter); break;
            case KnownElements.Typography: t = typeof(Typography); break;
            case KnownElements.UIElement: t = typeof(UIElement); break;
            case KnownElements.UInt16: t = typeof(ushort); break;
            case KnownElements.UInt16Converter: t = typeof(UInt16Converter); break;
            case KnownElements.UInt32: t = typeof(uint); break;
            case KnownElements.UInt32Converter: t = typeof(UInt32Converter); break;
            case KnownElements.UInt64: t = typeof(ulong); break;
            case KnownElements.UInt64Converter: t = typeof(UInt64Converter); break;
            case KnownElements.UShortIListConverter: t = typeof(UShortIListConverter); break;
            case KnownElements.Underline: t = typeof(Underline); break;
            case KnownElements.UniformGrid: t = typeof(UniformGrid); break;
            case KnownElements.Uri: t = typeof(Uri); break;
            case KnownElements.UriTypeConverter: t = typeof(UriTypeConverter); break;
            case KnownElements.UserControl: t = typeof(UserControl); break;
            case KnownElements.Validation: t = typeof(Validation); break;
            case KnownElements.Vector: t = typeof(Vector); break;
            case KnownElements.Vector3D: t = typeof(Vector3D); break;
            case KnownElements.Vector3DAnimation: t = typeof(Vector3DAnimation); break;
            case KnownElements.Vector3DAnimationBase: t = typeof(Vector3DAnimationBase); break;
            case KnownElements.Vector3DAnimationUsingKeyFrames: t = typeof(Vector3DAnimationUsingKeyFrames); break;
            case KnownElements.Vector3DCollection: t = typeof(Vector3DCollection); break;
            case KnownElements.Vector3DCollectionConverter: t = typeof(Vector3DCollectionConverter); break;
            case KnownElements.Vector3DConverter: t = typeof(Vector3DConverter); break;
            case KnownElements.Vector3DKeyFrame: t = typeof(Vector3DKeyFrame); break;
            case KnownElements.Vector3DKeyFrameCollection: t = typeof(Vector3DKeyFrameCollection); break;
            case KnownElements.VectorAnimation: t = typeof(VectorAnimation); break;
            case KnownElements.VectorAnimationBase: t = typeof(VectorAnimationBase); break;
            case KnownElements.VectorAnimationUsingKeyFrames: t = typeof(VectorAnimationUsingKeyFrames); break;
            case KnownElements.VectorCollection: t = typeof(VectorCollection); break;
            case KnownElements.VectorCollectionConverter: t = typeof(VectorCollectionConverter); break;
            case KnownElements.VectorConverter: t = typeof(VectorConverter); break;
            case KnownElements.VectorKeyFrame: t = typeof(VectorKeyFrame); break;
            case KnownElements.VectorKeyFrameCollection: t = typeof(VectorKeyFrameCollection); break;
            case KnownElements.VideoDrawing: t = typeof(VideoDrawing); break;
            case KnownElements.ViewBase: t = typeof(ViewBase); break;
            case KnownElements.Viewbox: t = typeof(Viewbox); break;
            case KnownElements.Viewport3D: t = typeof(Viewport3D); break;
            case KnownElements.Viewport3DVisual: t = typeof(Viewport3DVisual); break;
            case KnownElements.VirtualizingPanel: t = typeof(VirtualizingPanel); break;
            case KnownElements.VirtualizingStackPanel: t = typeof(VirtualizingStackPanel); break;
            case KnownElements.Visual: t = typeof(Visual); break;
            case KnownElements.Visual3D: t = typeof(Visual3D); break;
            case KnownElements.VisualBrush: t = typeof(VisualBrush); break;
            case KnownElements.VisualTarget: t = typeof(VisualTarget); break;
            case KnownElements.WeakEventManager: t = typeof(WeakEventManager); break;
            case KnownElements.WhitespaceSignificantCollectionAttribute:
                t = typeof(WhitespaceSignificantCollectionAttribute); break;
            case KnownElements.Window: t = typeof(Window); break;
            case KnownElements.WmpBitmapDecoder: t = typeof(WmpBitmapDecoder); break;
            case KnownElements.WmpBitmapEncoder: t = typeof(WmpBitmapEncoder); break;
            case KnownElements.WrapPanel: t = typeof(WrapPanel); break;
            case KnownElements.WriteableBitmap: t = typeof(WriteableBitmap); break;
            case KnownElements.XamlBrushSerializer: t = typeof(XamlBrushSerializer); break;
            case KnownElements.XamlInt32CollectionSerializer: t = typeof(XamlInt32CollectionSerializer); break;
            case KnownElements.XamlPathDataSerializer: t = typeof(XamlPathDataSerializer); break;
            case KnownElements.XamlPoint3DCollectionSerializer: t = typeof(XamlPoint3DCollectionSerializer); break;
            case KnownElements.XamlPointCollectionSerializer: t = typeof(XamlPointCollectionSerializer); break;
            case KnownElements.XamlReader: t = typeof(XamlReader); break;
            case KnownElements.XamlStyleSerializer: t = typeof(XamlStyleSerializer); break;
            case KnownElements.XamlTemplateSerializer: t = typeof(XamlTemplateSerializer); break;
            case KnownElements.XamlVector3DCollectionSerializer: t = typeof(XamlVector3DCollectionSerializer); break;
            case KnownElements.XamlWriter: t = typeof(XamlWriter); break;
            case KnownElements.XmlDataProvider: t = typeof(XmlDataProvider); break;
            case KnownElements.XmlLangPropertyAttribute: t = typeof(XmlLangPropertyAttribute); break;
            case KnownElements.XmlLanguage: t = typeof(XmlLanguage); break;
            case KnownElements.XmlLanguageConverter: t = typeof(XmlLanguageConverter); break;
            case KnownElements.XmlNamespaceMapping: t = typeof(XmlNamespaceMapping); break;
            case KnownElements.ZoomPercentageConverter: t = typeof(ZoomPercentageConverter); break;
        }

        return t;
    }

#endif // PBTCOMPILER else
}
#endif // !BAMLDASM