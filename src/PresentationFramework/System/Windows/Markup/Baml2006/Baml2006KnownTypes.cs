// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Converters;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Navigation;
using System.Windows.Resources;
using System.Windows.Shapes;
using System.Xaml;
using XamlReader = System.Windows.Markup.XamlReader;
using XamlWriter = System.Windows.Markup.XamlWriter;

namespace System.Windows.Baml2006;

internal partial class Baml2006SchemaContext : XamlSchemaContext
{
    private delegate Type LazyTypeOf();

    internal static class KnownTypes
    {
        public const short BooleanConverter = 46;
        public const short DependencyPropertyConverter = 137;
        public const short EnumConverter = 195;
        public const short StringConverter = 615;

        public const short XamlBrushSerializer = 744;
        public const short XamlInt32CollectionSerializer = 745;
        public const short XamlPathDataSerializer = 746;
        public const short XamlPoint3DCollectionSerializer = 747;
        public const short XamlPointCollectionSerializer = 748;
        public const short XamlVector3DCollectionSerializer = 752;

        public const short MaxKnownType = 759;
        public const short MaxKnownProperty = 268;
        public const short MinKnownProperty = -268;

        public const short VisualTreeKnownPropertyId = -174;

        public static Type GetAttachableTargetType(short propertyId)
        {
            return propertyId switch
            {
                //DockPanel.Dock
                -39 => typeof(UIElement),
                //Grid.Column
                -61 => typeof(UIElement),
                //Grid.ColumnSpan
                -62 => typeof(UIElement),
                //Grid.Row
                -63 => typeof(UIElement),
                //Grid.RowSpan
                -64 => typeof(UIElement),
                _ => typeof(DependencyObject)
            };
        }

        public static Assembly GetKnownAssembly(short assemblyId)
        {
            var assembly = -assemblyId switch
            {
                0 => typeof(double).Assembly,
                1 => typeof(Uri).Assembly,
                2 => typeof(DependencyObject).Assembly,
                3 => typeof(UIElement).Assembly,
                4 => typeof(FrameworkElement).Assembly,
                _ => null
            };
            return assembly;
        }

        public static Type GetKnownType(short typeId)
        {
            typeId = (short)(-typeId);
            LazyTypeOf t = typeId switch
            {
                1 => () => typeof(AccessText),
                2 => () => typeof(AdornedElementPlaceholder),
                3 => () => typeof(Adorner),
                4 => () => typeof(AdornerDecorator),
                5 => () => typeof(AdornerLayer),
                6 => () => typeof(AffineTransform3D),
                7 => () => typeof(AmbientLight),
                8 => () => typeof(AnchoredBlock),
                9 => () => typeof(Animatable),
                10 => () => typeof(AnimationClock),
                11 => () => typeof(AnimationTimeline),
                12 => () => typeof(Application),
                13 => () => typeof(ArcSegment),
                14 => () => typeof(ArrayExtension),
                15 => () => typeof(AxisAngleRotation3D),
                16 => () => typeof(BaseIListConverter),
                17 => () => typeof(BeginStoryboard),
                18 => () => typeof(BevelBitmapEffect),
                19 => () => typeof(BezierSegment),
                20 => () => typeof(Binding),
                21 => () => typeof(BindingBase),
                22 => () => typeof(BindingExpression),
                23 => () => typeof(BindingExpressionBase),
                24 => () => typeof(BindingListCollectionView),
                25 => () => typeof(BitmapDecoder),
                26 => () => typeof(BitmapEffect),
                27 => () => typeof(BitmapEffectCollection),
                28 => () => typeof(BitmapEffectGroup),
                29 => () => typeof(BitmapEffectInput),
                30 => () => typeof(BitmapEncoder),
                31 => () => typeof(BitmapFrame),
                32 => () => typeof(BitmapImage),
                33 => () => typeof(BitmapMetadata),
                34 => () => typeof(BitmapPalette),
                35 => () => typeof(BitmapSource),
                36 => () => typeof(Block),
                37 => () => typeof(BlockUIContainer),
                38 => () => typeof(BlurBitmapEffect),
                39 => () => typeof(BmpBitmapDecoder),
                40 => () => typeof(BmpBitmapEncoder),
                41 => () => typeof(Bold),
                42 => () => typeof(BoolIListConverter),
                43 => () => typeof(bool),
                44 => () => typeof(BooleanAnimationBase),
                45 => () => typeof(BooleanAnimationUsingKeyFrames),
                46 => () => typeof(BooleanConverter),
                47 => () => typeof(BooleanKeyFrame),
                48 => () => typeof(BooleanKeyFrameCollection),
                49 => () => typeof(BooleanToVisibilityConverter),
                50 => () => typeof(Border),
                51 => () => typeof(BorderGapMaskConverter),
                52 => () => typeof(Brush),
                53 => () => typeof(BrushConverter),
                54 => () => typeof(BulletDecorator),
                55 => () => typeof(Button),
                56 => () => typeof(ButtonBase),
                57 => () => typeof(byte),
                58 => () => typeof(ByteAnimation),
                59 => () => typeof(ByteAnimationBase),
                60 => () => typeof(ByteAnimationUsingKeyFrames),
                61 => () => typeof(ByteConverter),
                62 => () => typeof(ByteKeyFrame),
                63 => () => typeof(ByteKeyFrameCollection),
                64 => () => typeof(CachedBitmap),
                65 => () => typeof(Camera),
                66 => () => typeof(Canvas),
                67 => () => typeof(char),
                68 => () => typeof(CharAnimationBase),
                69 => () => typeof(CharAnimationUsingKeyFrames),
                70 => () => typeof(CharConverter),
                71 => () => typeof(CharIListConverter),
                72 => () => typeof(CharKeyFrame),
                73 => () => typeof(CharKeyFrameCollection),
                74 => () => typeof(CheckBox),
                75 => () => typeof(Clock),
                76 => () => typeof(ClockController),
                77 => () => typeof(ClockGroup),
                78 => () => typeof(CollectionContainer),
                79 => () => typeof(CollectionView),
                80 => () => typeof(CollectionViewSource),
                81 => () => typeof(Color),
                82 => () => typeof(ColorAnimation),
                83 => () => typeof(ColorAnimationBase),
                84 => () => typeof(ColorAnimationUsingKeyFrames),
                85 => () => typeof(ColorConvertedBitmap),
                86 => () => typeof(ColorConvertedBitmapExtension),
                87 => () => typeof(ColorConverter),
                88 => () => typeof(ColorKeyFrame),
                89 => () => typeof(ColorKeyFrameCollection),
                90 => () => typeof(ColumnDefinition),
                91 => () => typeof(CombinedGeometry),
                92 => () => typeof(ComboBox),
                93 => () => typeof(ComboBoxItem),
                94 => () => typeof(CommandConverter),
                95 => () => typeof(ComponentResourceKey),
                96 => () => typeof(ComponentResourceKeyConverter),
                97 => () => typeof(CompositionTarget),
                98 => () => typeof(Condition),
                99 => () => typeof(ContainerVisual),
                100 => () => typeof(ContentControl),
                101 => () => typeof(ContentElement),
                102 => () => typeof(ContentPresenter),
                103 => () => typeof(ContentPropertyAttribute),
                104 => () => typeof(ContentWrapperAttribute),
                105 => () => typeof(ContextMenu),
                106 => () => typeof(ContextMenuService),
                107 => () => typeof(Control),
                108 => () => typeof(ControlTemplate),
                109 => () => typeof(ControllableStoryboardAction),
                110 => () => typeof(CornerRadius),
                111 => () => typeof(CornerRadiusConverter),
                112 => () => typeof(CroppedBitmap),
                113 => () => typeof(CultureInfo),
                114 => () => typeof(CultureInfoConverter),
                115 => () => typeof(CultureInfoIetfLanguageTagConverter),
                116 => () => typeof(Cursor),
                117 => () => typeof(CursorConverter),
                118 => () => typeof(DashStyle),
                119 => () => typeof(DataChangedEventManager),
                120 => () => typeof(DataTemplate),
                121 => () => typeof(DataTemplateKey),
                122 => () => typeof(DataTrigger),
                123 => () => typeof(DateTime),
                124 => () => typeof(DateTimeConverter),
                125 => () => typeof(DateTimeConverter2),
                126 => () => typeof(decimal),
                127 => () => typeof(DecimalAnimation),
                128 => () => typeof(DecimalAnimationBase),
                129 => () => typeof(DecimalAnimationUsingKeyFrames),
                130 => () => typeof(DecimalConverter),
                131 => () => typeof(DecimalKeyFrame),
                132 => () => typeof(DecimalKeyFrameCollection),
                133 => () => typeof(Decorator),
                134 => () => typeof(DefinitionBase),
                135 => () => typeof(DependencyObject),
                136 => () => typeof(DependencyProperty),
                137 => () => typeof(DependencyPropertyConverter),
                138 => () => typeof(DialogResultConverter),
                139 => () => typeof(DiffuseMaterial),
                140 => () => typeof(DirectionalLight),
                141 => () => typeof(DiscreteBooleanKeyFrame),
                142 => () => typeof(DiscreteByteKeyFrame),
                143 => () => typeof(DiscreteCharKeyFrame),
                144 => () => typeof(DiscreteColorKeyFrame),
                145 => () => typeof(DiscreteDecimalKeyFrame),
                146 => () => typeof(DiscreteDoubleKeyFrame),
                147 => () => typeof(DiscreteInt16KeyFrame),
                148 => () => typeof(DiscreteInt32KeyFrame),
                149 => () => typeof(DiscreteInt64KeyFrame),
                150 => () => typeof(DiscreteMatrixKeyFrame),
                151 => () => typeof(DiscreteObjectKeyFrame),
                152 => () => typeof(DiscretePoint3DKeyFrame),
                153 => () => typeof(DiscretePointKeyFrame),
                154 => () => typeof(DiscreteQuaternionKeyFrame),
                155 => () => typeof(DiscreteRectKeyFrame),
                156 => () => typeof(DiscreteRotation3DKeyFrame),
                157 => () => typeof(DiscreteSingleKeyFrame),
                158 => () => typeof(DiscreteSizeKeyFrame),
                159 => () => typeof(DiscreteStringKeyFrame),
                160 => () => typeof(DiscreteThicknessKeyFrame),
                161 => () => typeof(DiscreteVector3DKeyFrame),
                162 => () => typeof(DiscreteVectorKeyFrame),
                163 => () => typeof(DockPanel),
                164 => () => typeof(DocumentPageView),
                165 => () => typeof(DocumentReference),
                166 => () => typeof(DocumentViewer),
                167 => () => typeof(DocumentViewerBase),
                168 => () => typeof(double),
                169 => () => typeof(DoubleAnimation),
                170 => () => typeof(DoubleAnimationBase),
                171 => () => typeof(DoubleAnimationUsingKeyFrames),
                172 => () => typeof(DoubleAnimationUsingPath),
                173 => () => typeof(DoubleCollection),
                174 => () => typeof(DoubleCollectionConverter),
                175 => () => typeof(DoubleConverter),
                176 => () => typeof(DoubleIListConverter),
                177 => () => typeof(DoubleKeyFrame),
                178 => () => typeof(DoubleKeyFrameCollection),
                179 => () => typeof(Media.Drawing),
                180 => () => typeof(DrawingBrush),
                181 => () => typeof(DrawingCollection),
                182 => () => typeof(DrawingContext),
                183 => () => typeof(DrawingGroup),
                184 => () => typeof(DrawingImage),
                185 => () => typeof(DrawingVisual),
                186 => () => typeof(DropShadowBitmapEffect),
                187 => () => typeof(Duration),
                188 => () => typeof(DurationConverter),
                189 => () => typeof(DynamicResourceExtension),
                190 => () => typeof(DynamicResourceExtensionConverter),
                191 => () => typeof(Ellipse),
                192 => () => typeof(EllipseGeometry),
                193 => () => typeof(EmbossBitmapEffect),
                194 => () => typeof(EmissiveMaterial),
                195 => () => typeof(EnumConverter),
                196 => () => typeof(EventManager),
                197 => () => typeof(EventSetter),
                198 => () => typeof(EventTrigger),
                199 => () => typeof(Expander),
                200 => () => typeof(Expression),
                201 => () => typeof(ExpressionConverter),
                202 => () => typeof(Figure),
                203 => () => typeof(FigureLength),
                204 => () => typeof(FigureLengthConverter),
                205 => () => typeof(FixedDocument),
                206 => () => typeof(FixedDocumentSequence),
                207 => () => typeof(FixedPage),
                208 => () => typeof(Floater),
                209 => () => typeof(FlowDocument),
                210 => () => typeof(FlowDocumentPageViewer),
                211 => () => typeof(FlowDocumentReader),
                212 => () => typeof(FlowDocumentScrollViewer),
                213 => () => typeof(FocusManager),
                214 => () => typeof(FontFamily),
                215 => () => typeof(FontFamilyConverter),
                216 => () => typeof(FontSizeConverter),
                217 => () => typeof(FontStretch),
                218 => () => typeof(FontStretchConverter),
                219 => () => typeof(FontStyle),
                220 => () => typeof(FontStyleConverter),
                221 => () => typeof(FontWeight),
                222 => () => typeof(FontWeightConverter),
                223 => () => typeof(FormatConvertedBitmap),
                224 => () => typeof(Frame),
                225 => () => typeof(FrameworkContentElement),
                226 => () => typeof(FrameworkElement),
                227 => () => typeof(FrameworkElementFactory),
                228 => () => typeof(FrameworkPropertyMetadata),
                229 => () => typeof(FrameworkPropertyMetadataOptions),
                230 => () => typeof(FrameworkRichTextComposition),
                231 => () => typeof(FrameworkTemplate),
                232 => () => typeof(FrameworkTextComposition),
                233 => () => typeof(Freezable),
                234 => () => typeof(GeneralTransform),
                235 => () => typeof(GeneralTransformCollection),
                236 => () => typeof(GeneralTransformGroup),
                237 => () => typeof(Geometry),
                238 => () => typeof(Geometry3D),
                239 => () => typeof(GeometryCollection),
                240 => () => typeof(GeometryConverter),
                241 => () => typeof(GeometryDrawing),
                242 => () => typeof(GeometryGroup),
                243 => () => typeof(GeometryModel3D),
                244 => () => typeof(GestureRecognizer),
                245 => () => typeof(GifBitmapDecoder),
                246 => () => typeof(GifBitmapEncoder),
                247 => () => typeof(GlyphRun),
                248 => () => typeof(GlyphRunDrawing),
                249 => () => typeof(GlyphTypeface),
                250 => () => typeof(Glyphs),
                251 => () => typeof(GradientBrush),
                252 => () => typeof(GradientStop),
                253 => () => typeof(GradientStopCollection),
                254 => () => typeof(Grid),
                255 => () => typeof(GridLength),
                256 => () => typeof(GridLengthConverter),
                257 => () => typeof(GridSplitter),
                258 => () => typeof(GridView),
                259 => () => typeof(GridViewColumn),
                260 => () => typeof(GridViewColumnHeader),
                261 => () => typeof(GridViewHeaderRowPresenter),
                262 => () => typeof(GridViewRowPresenter),
                263 => () => typeof(GridViewRowPresenterBase),
                264 => () => typeof(GroupBox),
                265 => () => typeof(GroupItem),
                266 => () => typeof(Guid),
                267 => () => typeof(GuidConverter),
                268 => () => typeof(GuidelineSet),
                269 => () => typeof(HeaderedContentControl),
                270 => () => typeof(HeaderedItemsControl),
                271 => () => typeof(HierarchicalDataTemplate),
                272 => () => typeof(HostVisual),
                273 => () => typeof(Hyperlink),
                274 => () => typeof(IAddChild),
                275 => () => typeof(IAddChildInternal),
                276 => () => typeof(ICommand),
                277 => () => typeof(IComponentConnector),
                278 => () => typeof(INameScope),
                279 => () => typeof(IStyleConnector),
                280 => () => typeof(IconBitmapDecoder),
                281 => () => typeof(Image),
                282 => () => typeof(ImageBrush),
                283 => () => typeof(ImageDrawing),
                284 => () => typeof(ImageMetadata),
                285 => () => typeof(ImageSource),
                286 => () => typeof(ImageSourceConverter),
                287 => () => typeof(InPlaceBitmapMetadataWriter),
                288 => () => typeof(InkCanvas),
                289 => () => typeof(InkPresenter),
                290 => () => typeof(Inline),
                291 => () => typeof(InlineCollection),
                292 => () => typeof(InlineUIContainer),
                293 => () => typeof(InputBinding),
                294 => () => typeof(InputDevice),
                295 => () => typeof(InputLanguageManager),
                296 => () => typeof(InputManager),
                297 => () => typeof(InputMethod),
                298 => () => typeof(InputScope),
                299 => () => typeof(InputScopeConverter),
                300 => () => typeof(InputScopeName),
                301 => () => typeof(InputScopeNameConverter),
                302 => () => typeof(short),
                303 => () => typeof(Int16Animation),
                304 => () => typeof(Int16AnimationBase),
                305 => () => typeof(Int16AnimationUsingKeyFrames),
                306 => () => typeof(Int16Converter),
                307 => () => typeof(Int16KeyFrame),
                308 => () => typeof(Int16KeyFrameCollection),
                309 => () => typeof(int),
                310 => () => typeof(Int32Animation),
                311 => () => typeof(Int32AnimationBase),
                312 => () => typeof(Int32AnimationUsingKeyFrames),
                313 => () => typeof(Int32Collection),
                314 => () => typeof(Int32CollectionConverter),
                315 => () => typeof(Int32Converter),
                316 => () => typeof(Int32KeyFrame),
                317 => () => typeof(Int32KeyFrameCollection),
                318 => () => typeof(Int32Rect),
                319 => () => typeof(Int32RectConverter),
                320 => () => typeof(long),
                321 => () => typeof(Int64Animation),
                322 => () => typeof(Int64AnimationBase),
                323 => () => typeof(Int64AnimationUsingKeyFrames),
                324 => () => typeof(Int64Converter),
                325 => () => typeof(Int64KeyFrame),
                326 => () => typeof(Int64KeyFrameCollection),
                327 => () => typeof(Italic),
                328 => () => typeof(ItemCollection),
                329 => () => typeof(ItemsControl),
                330 => () => typeof(ItemsPanelTemplate),
                331 => () => typeof(ItemsPresenter),
                332 => () => typeof(JournalEntry),
                333 => () => typeof(JournalEntryListConverter),
                334 => () => typeof(JournalEntryUnifiedViewConverter),
                335 => () => typeof(JpegBitmapDecoder),
                336 => () => typeof(JpegBitmapEncoder),
                337 => () => typeof(KeyBinding),
                338 => () => typeof(KeyConverter),
                339 => () => typeof(KeyGesture),
                340 => () => typeof(KeyGestureConverter),
                341 => () => typeof(KeySpline),
                342 => () => typeof(KeySplineConverter),
                343 => () => typeof(KeyTime),
                344 => () => typeof(KeyTimeConverter),
                345 => () => typeof(KeyboardDevice),
                346 => () => typeof(Label),
                347 => () => typeof(LateBoundBitmapDecoder),
                348 => () => typeof(LengthConverter),
                349 => () => typeof(Light),
                350 => () => typeof(Line),
                351 => () => typeof(LineBreak),
                352 => () => typeof(LineGeometry),
                353 => () => typeof(LineSegment),
                354 => () => typeof(LinearByteKeyFrame),
                355 => () => typeof(LinearColorKeyFrame),
                356 => () => typeof(LinearDecimalKeyFrame),
                357 => () => typeof(LinearDoubleKeyFrame),
                358 => () => typeof(LinearGradientBrush),
                359 => () => typeof(LinearInt16KeyFrame),
                360 => () => typeof(LinearInt32KeyFrame),
                361 => () => typeof(LinearInt64KeyFrame),
                362 => () => typeof(LinearPoint3DKeyFrame),
                363 => () => typeof(LinearPointKeyFrame),
                364 => () => typeof(LinearQuaternionKeyFrame),
                365 => () => typeof(LinearRectKeyFrame),
                366 => () => typeof(LinearRotation3DKeyFrame),
                367 => () => typeof(LinearSingleKeyFrame),
                368 => () => typeof(LinearSizeKeyFrame),
                369 => () => typeof(LinearThicknessKeyFrame),
                370 => () => typeof(LinearVector3DKeyFrame),
                371 => () => typeof(LinearVectorKeyFrame),
                372 => () => typeof(List),
                373 => () => typeof(ListBox),
                374 => () => typeof(ListBoxItem),
                375 => () => typeof(ListCollectionView),
                376 => () => typeof(ListItem),
                377 => () => typeof(ListView),
                378 => () => typeof(ListViewItem),
                379 => () => typeof(Localization),
                380 => () => typeof(LostFocusEventManager),
                381 => () => typeof(MarkupExtension),
                382 => () => typeof(Material),
                383 => () => typeof(MaterialCollection),
                384 => () => typeof(MaterialGroup),
                385 => () => typeof(Matrix),
                386 => () => typeof(Matrix3D),
                387 => () => typeof(Matrix3DConverter),
                388 => () => typeof(MatrixAnimationBase),
                389 => () => typeof(MatrixAnimationUsingKeyFrames),
                390 => () => typeof(MatrixAnimationUsingPath),
                391 => () => typeof(MatrixCamera),
                392 => () => typeof(MatrixConverter),
                393 => () => typeof(MatrixKeyFrame),
                394 => () => typeof(MatrixKeyFrameCollection),
                395 => () => typeof(MatrixTransform),
                396 => () => typeof(MatrixTransform3D),
                397 => () => typeof(MediaClock),
                398 => () => typeof(MediaElement),
                399 => () => typeof(MediaPlayer),
                400 => () => typeof(MediaTimeline),
                401 => () => typeof(Menu),
                402 => () => typeof(MenuBase),
                403 => () => typeof(MenuItem),
                404 => () => typeof(MenuScrollingVisibilityConverter),
                405 => () => typeof(MeshGeometry3D),
                406 => () => typeof(Model3D),
                407 => () => typeof(Model3DCollection),
                408 => () => typeof(Model3DGroup),
                409 => () => typeof(ModelVisual3D),
                410 => () => typeof(ModifierKeysConverter),
                411 => () => typeof(MouseActionConverter),
                412 => () => typeof(MouseBinding),
                413 => () => typeof(MouseDevice),
                414 => () => typeof(MouseGesture),
                415 => () => typeof(MouseGestureConverter),
                416 => () => typeof(MultiBinding),
                417 => () => typeof(MultiBindingExpression),
                418 => () => typeof(MultiDataTrigger),
                419 => () => typeof(MultiTrigger),
                420 => () => typeof(NameScope),
                421 => () => typeof(NavigationWindow),
                422 => () => typeof(NullExtension),
                423 => () => typeof(NullableBoolConverter),
                424 => () => typeof(NullableConverter),
                425 => () => typeof(NumberSubstitution),
                426 => () => typeof(object),
                427 => () => typeof(ObjectAnimationBase),
                428 => () => typeof(ObjectAnimationUsingKeyFrames),
                429 => () => typeof(ObjectDataProvider),
                430 => () => typeof(ObjectKeyFrame),
                431 => () => typeof(ObjectKeyFrameCollection),
                432 => () => typeof(OrthographicCamera),
                433 => () => typeof(OuterGlowBitmapEffect),
                434 => () => typeof(Page),
                435 => () => typeof(PageContent),
                436 => () => typeof(PageFunctionBase),
                437 => () => typeof(Panel),
                438 => () => typeof(Paragraph),
                439 => () => typeof(ParallelTimeline),
                440 => () => typeof(ParserContext),
                441 => () => typeof(PasswordBox),
                442 => () => typeof(Path),
                443 => () => typeof(PathFigure),
                444 => () => typeof(PathFigureCollection),
                445 => () => typeof(PathFigureCollectionConverter),
                446 => () => typeof(PathGeometry),
                447 => () => typeof(PathSegment),
                448 => () => typeof(PathSegmentCollection),
                449 => () => typeof(PauseStoryboard),
                450 => () => typeof(Pen),
                451 => () => typeof(PerspectiveCamera),
                452 => () => typeof(PixelFormat),
                453 => () => typeof(PixelFormatConverter),
                454 => () => typeof(PngBitmapDecoder),
                455 => () => typeof(PngBitmapEncoder),
                456 => () => typeof(Point),
                457 => () => typeof(Point3D),
                458 => () => typeof(Point3DAnimation),
                459 => () => typeof(Point3DAnimationBase),
                460 => () => typeof(Point3DAnimationUsingKeyFrames),
                461 => () => typeof(Point3DCollection),
                462 => () => typeof(Point3DCollectionConverter),
                463 => () => typeof(Point3DConverter),
                464 => () => typeof(Point3DKeyFrame),
                465 => () => typeof(Point3DKeyFrameCollection),
                466 => () => typeof(Point4D),
                467 => () => typeof(Point4DConverter),
                468 => () => typeof(PointAnimation),
                469 => () => typeof(PointAnimationBase),
                470 => () => typeof(PointAnimationUsingKeyFrames),
                471 => () => typeof(PointAnimationUsingPath),
                472 => () => typeof(PointCollection),
                473 => () => typeof(PointCollectionConverter),
                474 => () => typeof(PointConverter),
                475 => () => typeof(PointIListConverter),
                476 => () => typeof(PointKeyFrame),
                477 => () => typeof(PointKeyFrameCollection),
                478 => () => typeof(PointLight),
                479 => () => typeof(PointLightBase),
                480 => () => typeof(PolyBezierSegment),
                481 => () => typeof(PolyLineSegment),
                482 => () => typeof(PolyQuadraticBezierSegment),
                483 => () => typeof(Polygon),
                484 => () => typeof(Polyline),
                485 => () => typeof(Popup),
                486 => () => typeof(PresentationSource),
                487 => () => typeof(PriorityBinding),
                488 => () => typeof(PriorityBindingExpression),
                489 => () => typeof(ProgressBar),
                490 => () => typeof(ProjectionCamera),
                491 => () => typeof(PropertyPath),
                492 => () => typeof(PropertyPathConverter),
                493 => () => typeof(QuadraticBezierSegment),
                494 => () => typeof(Quaternion),
                495 => () => typeof(QuaternionAnimation),
                496 => () => typeof(QuaternionAnimationBase),
                497 => () => typeof(QuaternionAnimationUsingKeyFrames),
                498 => () => typeof(QuaternionConverter),
                499 => () => typeof(QuaternionKeyFrame),
                500 => () => typeof(QuaternionKeyFrameCollection),
                501 => () => typeof(QuaternionRotation3D),
                502 => () => typeof(RadialGradientBrush),
                503 => () => typeof(RadioButton),
                504 => () => typeof(RangeBase),
                505 => () => typeof(Rect),
                506 => () => typeof(Rect3D),
                507 => () => typeof(Rect3DConverter),
                508 => () => typeof(RectAnimation),
                509 => () => typeof(RectAnimationBase),
                510 => () => typeof(RectAnimationUsingKeyFrames),
                511 => () => typeof(RectConverter),
                512 => () => typeof(RectKeyFrame),
                513 => () => typeof(RectKeyFrameCollection),
                514 => () => typeof(Rectangle),
                515 => () => typeof(RectangleGeometry),
                516 => () => typeof(RelativeSource),
                517 => () => typeof(RemoveStoryboard),
                518 => () => typeof(RenderOptions),
                519 => () => typeof(RenderTargetBitmap),
                520 => () => typeof(RepeatBehavior),
                521 => () => typeof(RepeatBehaviorConverter),
                522 => () => typeof(RepeatButton),
                523 => () => typeof(ResizeGrip),
                524 => () => typeof(ResourceDictionary),
                525 => () => typeof(ResourceKey),
                526 => () => typeof(ResumeStoryboard),
                527 => () => typeof(RichTextBox),
                528 => () => typeof(RotateTransform),
                529 => () => typeof(RotateTransform3D),
                530 => () => typeof(Rotation3D),
                531 => () => typeof(Rotation3DAnimation),
                532 => () => typeof(Rotation3DAnimationBase),
                533 => () => typeof(Rotation3DAnimationUsingKeyFrames),
                534 => () => typeof(Rotation3DKeyFrame),
                535 => () => typeof(Rotation3DKeyFrameCollection),
                536 => () => typeof(RoutedCommand),
                537 => () => typeof(RoutedEvent),
                538 => () => typeof(RoutedEventConverter),
                539 => () => typeof(RoutedUICommand),
                540 => () => typeof(RoutingStrategy),
                541 => () => typeof(RowDefinition),
                542 => () => typeof(Run),
                543 => () => typeof(RuntimeNamePropertyAttribute),
                544 => () => typeof(sbyte),
                545 => () => typeof(SByteConverter),
                546 => () => typeof(ScaleTransform),
                547 => () => typeof(ScaleTransform3D),
                548 => () => typeof(ScrollBar),
                549 => () => typeof(ScrollContentPresenter),
                550 => () => typeof(ScrollViewer),
                551 => () => typeof(Section),
                552 => () => typeof(SeekStoryboard),
                553 => () => typeof(Selector),
                554 => () => typeof(Separator),
                555 => () => typeof(SetStoryboardSpeedRatio),
                556 => () => typeof(Setter),
                557 => () => typeof(SetterBase),
                558 => () => typeof(Shape),
                559 => () => typeof(float),
                560 => () => typeof(SingleAnimation),
                561 => () => typeof(SingleAnimationBase),
                562 => () => typeof(SingleAnimationUsingKeyFrames),
                563 => () => typeof(SingleConverter),
                564 => () => typeof(SingleKeyFrame),
                565 => () => typeof(SingleKeyFrameCollection),
                566 => () => typeof(Size),
                567 => () => typeof(Size3D),
                568 => () => typeof(Size3DConverter),
                569 => () => typeof(SizeAnimation),
                570 => () => typeof(SizeAnimationBase),
                571 => () => typeof(SizeAnimationUsingKeyFrames),
                572 => () => typeof(SizeConverter),
                573 => () => typeof(SizeKeyFrame),
                574 => () => typeof(SizeKeyFrameCollection),
                575 => () => typeof(SkewTransform),
                576 => () => typeof(SkipStoryboardToFill),
                577 => () => typeof(Slider),
                578 => () => typeof(SolidColorBrush),
                579 => () => typeof(SoundPlayerAction),
                580 => () => typeof(Span),
                581 => () => typeof(SpecularMaterial),
                582 => () => typeof(SpellCheck),
                583 => () => typeof(SplineByteKeyFrame),
                584 => () => typeof(SplineColorKeyFrame),
                585 => () => typeof(SplineDecimalKeyFrame),
                586 => () => typeof(SplineDoubleKeyFrame),
                587 => () => typeof(SplineInt16KeyFrame),
                588 => () => typeof(SplineInt32KeyFrame),
                589 => () => typeof(SplineInt64KeyFrame),
                590 => () => typeof(SplinePoint3DKeyFrame),
                591 => () => typeof(SplinePointKeyFrame),
                592 => () => typeof(SplineQuaternionKeyFrame),
                593 => () => typeof(SplineRectKeyFrame),
                594 => () => typeof(SplineRotation3DKeyFrame),
                595 => () => typeof(SplineSingleKeyFrame),
                596 => () => typeof(SplineSizeKeyFrame),
                597 => () => typeof(SplineThicknessKeyFrame),
                598 => () => typeof(SplineVector3DKeyFrame),
                599 => () => typeof(SplineVectorKeyFrame),
                600 => () => typeof(SpotLight),
                601 => () => typeof(StackPanel),
                602 => () => typeof(StaticExtension),
                603 => () => typeof(StaticResourceExtension),
                604 => () => typeof(StatusBar),
                605 => () => typeof(StatusBarItem),
                606 => () => typeof(StickyNoteControl),
                607 => () => typeof(StopStoryboard),
                608 => () => typeof(Storyboard),
                609 => () => typeof(StreamGeometry),
                610 => () => typeof(StreamGeometryContext),
                611 => () => typeof(StreamResourceInfo),
                612 => () => typeof(string),
                613 => () => typeof(StringAnimationBase),
                614 => () => typeof(StringAnimationUsingKeyFrames),
                615 => () => typeof(StringConverter),
                616 => () => typeof(StringKeyFrame),
                617 => () => typeof(StringKeyFrameCollection),
                618 => () => typeof(StrokeCollection),
                619 => () => typeof(StrokeCollectionConverter),
                620 => () => typeof(Style),
                621 => () => typeof(Stylus),
                622 => () => typeof(StylusDevice),
                623 => () => typeof(TabControl),
                624 => () => typeof(TabItem),
                625 => () => typeof(TabPanel),
                626 => () => typeof(Table),
                627 => () => typeof(TableCell),
                628 => () => typeof(TableColumn),
                629 => () => typeof(TableRow),
                630 => () => typeof(TableRowGroup),
                631 => () => typeof(TabletDevice),
                632 => () => typeof(TemplateBindingExpression),
                633 => () => typeof(TemplateBindingExpressionConverter),
                634 => () => typeof(TemplateBindingExtension),
                635 => () => typeof(TemplateBindingExtensionConverter),
                636 => () => typeof(TemplateKey),
                637 => () => typeof(TemplateKeyConverter),
                638 => () => typeof(TextBlock),
                639 => () => typeof(TextBox),
                640 => () => typeof(TextBoxBase),
                641 => () => typeof(TextComposition),
                642 => () => typeof(TextCompositionManager),
                643 => () => typeof(TextDecoration),
                644 => () => typeof(TextDecorationCollection),
                645 => () => typeof(TextDecorationCollectionConverter),
                646 => () => typeof(TextEffect),
                647 => () => typeof(TextEffectCollection),
                648 => () => typeof(TextElement),
                649 => () => typeof(TextSearch),
                650 => () => typeof(ThemeDictionaryExtension),
                651 => () => typeof(Thickness),
                652 => () => typeof(ThicknessAnimation),
                653 => () => typeof(ThicknessAnimationBase),
                654 => () => typeof(ThicknessAnimationUsingKeyFrames),
                655 => () => typeof(ThicknessConverter),
                656 => () => typeof(ThicknessKeyFrame),
                657 => () => typeof(ThicknessKeyFrameCollection),
                658 => () => typeof(Thumb),
                659 => () => typeof(TickBar),
                660 => () => typeof(TiffBitmapDecoder),
                661 => () => typeof(TiffBitmapEncoder),
                662 => () => typeof(TileBrush),
                663 => () => typeof(TimeSpan),
                664 => () => typeof(TimeSpanConverter),
                665 => () => typeof(Timeline),
                666 => () => typeof(TimelineCollection),
                667 => () => typeof(TimelineGroup),
                668 => () => typeof(ToggleButton),
                669 => () => typeof(ToolBar),
                670 => () => typeof(ToolBarOverflowPanel),
                671 => () => typeof(ToolBarPanel),
                672 => () => typeof(ToolBarTray),
                673 => () => typeof(ToolTip),
                674 => () => typeof(ToolTipService),
                675 => () => typeof(Track),
                676 => () => typeof(Transform),
                677 => () => typeof(Transform3D),
                678 => () => typeof(Transform3DCollection),
                679 => () => typeof(Transform3DGroup),
                680 => () => typeof(TransformCollection),
                681 => () => typeof(TransformConverter),
                682 => () => typeof(TransformGroup),
                683 => () => typeof(TransformedBitmap),
                684 => () => typeof(TranslateTransform),
                685 => () => typeof(TranslateTransform3D),
                686 => () => typeof(TreeView),
                687 => () => typeof(TreeViewItem),
                688 => () => typeof(Trigger),
                689 => () => typeof(TriggerAction),
                690 => () => typeof(TriggerBase),
                691 => () => typeof(TypeExtension),
                692 => () => typeof(TypeTypeConverter),
                693 => () => typeof(Typography),
                694 => () => typeof(UIElement),
                695 => () => typeof(ushort),
                696 => () => typeof(UInt16Converter),
                697 => () => typeof(uint),
                698 => () => typeof(UInt32Converter),
                699 => () => typeof(ulong),
                700 => () => typeof(UInt64Converter),
                701 => () => typeof(UShortIListConverter),
                702 => () => typeof(Underline),
                703 => () => typeof(UniformGrid),
                704 => () => typeof(Uri),
                705 => () => typeof(UriTypeConverter),
                706 => () => typeof(UserControl),
                707 => () => typeof(Validation),
                708 => () => typeof(Vector),
                709 => () => typeof(Vector3D),
                710 => () => typeof(Vector3DAnimation),
                711 => () => typeof(Vector3DAnimationBase),
                712 => () => typeof(Vector3DAnimationUsingKeyFrames),
                713 => () => typeof(Vector3DCollection),
                714 => () => typeof(Vector3DCollectionConverter),
                715 => () => typeof(Vector3DConverter),
                716 => () => typeof(Vector3DKeyFrame),
                717 => () => typeof(Vector3DKeyFrameCollection),
                718 => () => typeof(VectorAnimation),
                719 => () => typeof(VectorAnimationBase),
                720 => () => typeof(VectorAnimationUsingKeyFrames),
                721 => () => typeof(VectorCollection),
                722 => () => typeof(VectorCollectionConverter),
                723 => () => typeof(VectorConverter),
                724 => () => typeof(VectorKeyFrame),
                725 => () => typeof(VectorKeyFrameCollection),
                726 => () => typeof(VideoDrawing),
                727 => () => typeof(ViewBase),
                728 => () => typeof(Viewbox),
                729 => () => typeof(Viewport3D),
                730 => () => typeof(Viewport3DVisual),
                731 => () => typeof(VirtualizingPanel),
                732 => () => typeof(VirtualizingStackPanel),
                733 => () => typeof(Visual),
                734 => () => typeof(Visual3D),
                735 => () => typeof(VisualBrush),
                736 => () => typeof(VisualTarget),
                737 => () => typeof(WeakEventManager),
                738 => () => typeof(WhitespaceSignificantCollectionAttribute),
                739 => () => typeof(Window),
                740 => () => typeof(WmpBitmapDecoder),
                741 => () => typeof(WmpBitmapEncoder),
                742 => () => typeof(WrapPanel),
                743 => () => typeof(WriteableBitmap),
                744 => () => typeof(XamlBrushSerializer),
                745 => () => typeof(XamlInt32CollectionSerializer),
                746 => () => typeof(XamlPathDataSerializer),
                747 => () => typeof(XamlPoint3DCollectionSerializer),
                748 => () => typeof(XamlPointCollectionSerializer),
                749 => () => typeof(XamlReader),
                750 => () => typeof(XamlStyleSerializer),
                751 => () => typeof(XamlTemplateSerializer),
                752 => () => typeof(XamlVector3DCollectionSerializer),
                753 => () => typeof(XamlWriter),
                754 => () => typeof(XmlDataProvider),
                755 => () => typeof(XmlLangPropertyAttribute),
                756 => () => typeof(XmlLanguage),
                757 => () => typeof(XmlLanguageConverter),
                758 => () => typeof(XmlNamespaceMapping),
                759 => () => typeof(ZoomPercentageConverter),
                _ => () => null
            };
            return t();
        }

        // Initialize known object types
        internal static TypeConverter CreateKnownTypeConverter(short converterId)
        {
            TypeConverter o = null;
            switch (converterId)
            {
                case -42: o = new BoolIListConverter(); break;
                case -46: o = new BooleanConverter(); break;
                case -53: o = new BrushConverter(); break;
                case -61: o = new ByteConverter(); break;
                case -70: o = new CharConverter(); break;
                case -71: o = new CharIListConverter(); break;
                case -87: o = new ColorConverter(); break;
                case -94: o = new CommandConverter(); break;
                case -96: o = new ComponentResourceKeyConverter(); break;
                case -111: o = new CornerRadiusConverter(); break;
                case -114: o = new CultureInfoConverter(); break;
                case -115: o = new CultureInfoIetfLanguageTagConverter(); break;
                case -117: o = new CursorConverter(); break;
                case -124: o = new DateTimeConverter(); break;
                case -125: o = new DateTimeConverter2(); break;
                case -130: o = new DecimalConverter(); break;
                case -137: o = new DependencyPropertyConverter(); break;
                case -138: o = new DialogResultConverter(); break;
                case -174: o = new DoubleCollectionConverter(); break;
                case -175: o = new DoubleConverter(); break;
                case -176: o = new DoubleIListConverter(); break;
                case -188: o = new DurationConverter(); break;
                case -190: o = new DynamicResourceExtensionConverter(); break;
                case -201: o = new ExpressionConverter(); break;
                case -204: o = new FigureLengthConverter(); break;
                case -215: o = new FontFamilyConverter(); break;
                case -216: o = new FontSizeConverter(); break;
                case -218: o = new FontStretchConverter(); break;
                case -220: o = new FontStyleConverter(); break;
                case -222: o = new FontWeightConverter(); break;
                case -240: o = new GeometryConverter(); break;
                case -256: o = new GridLengthConverter(); break;
                case -267: o = new GuidConverter(); break;
                case -286: o = new ImageSourceConverter(); break;
                case -299: o = new InputScopeConverter(); break;
                case -301: o = new InputScopeNameConverter(); break;
                case -306: o = new Int16Converter(); break;
                case -314: o = new Int32CollectionConverter(); break;
                case -315: o = new Int32Converter(); break;
                case -319: o = new Int32RectConverter(); break;
                case -324: o = new Int64Converter(); break;
                case -338: o = new KeyConverter(); break;
                case -340: o = new KeyGestureConverter(); break;
                case -342: o = new KeySplineConverter(); break;
                case -344: o = new KeyTimeConverter(); break;
                case -348: o = new LengthConverter(); break;
                case -387: o = new Matrix3DConverter(); break;
                case -392: o = new MatrixConverter(); break;
                case -410: o = new ModifierKeysConverter(); break;
                case -411: o = new MouseActionConverter(); break;
                case -415: o = new MouseGestureConverter(); break;
                case -423: o = new NullableBoolConverter(); break;
                case -445: o = new PathFigureCollectionConverter(); break;
                case -453: o = new PixelFormatConverter(); break;
                case -462: o = new Point3DCollectionConverter(); break;
                case -463: o = new Point3DConverter(); break;
                case -467: o = new Point4DConverter(); break;
                case -473: o = new PointCollectionConverter(); break;
                case -474: o = new PointConverter(); break;
                case -475: o = new PointIListConverter(); break;
                case -492: o = new PropertyPathConverter(); break;
                case -498: o = new QuaternionConverter(); break;
                case -507: o = new Rect3DConverter(); break;
                case -511: o = new RectConverter(); break;
                case -521: o = new RepeatBehaviorConverter(); break;
                case -538: o = new RoutedEventConverter(); break;
                case -545: o = new SByteConverter(); break;
                case -563: o = new SingleConverter(); break;
                case -568: o = new Size3DConverter(); break;
                case -572: o = new SizeConverter(); break;
                case -615: o = new StringConverter(); break;
                case -619: o = new StrokeCollectionConverter(); break;
                case -633: o = new TemplateBindingExpressionConverter(); break;
                case -635: o = new TemplateBindingExtensionConverter(); break;
                case -637: o = new TemplateKeyConverter(); break;
                case -645: o = new TextDecorationCollectionConverter(); break;
                case -655: o = new ThicknessConverter(); break;
                case -664: o = new TimeSpanConverter(); break;
                case -681: o = new TransformConverter(); break;
                case -692: o = new TypeTypeConverter(); break;
                case -696: o = new UInt16Converter(); break;
                case -698: o = new UInt32Converter(); break;
                case -700: o = new UInt64Converter(); break;
                case -701: o = new UShortIListConverter(); break;
                case -705: o = new UriTypeConverter(); break;
                case -714: o = new Vector3DCollectionConverter(); break;
                case -715: o = new Vector3DConverter(); break;
                case -722: o = new VectorCollectionConverter(); break;
                case -723: o = new VectorConverter(); break;
                case -757: o = new XmlLanguageConverter(); break;
            }

            return o;
        }


        public static bool GetKnownProperty(short propertyId, out short typeId, out string propertyName)
        {
            switch (propertyId)
            {
                case -1: //AccessText.Text
                    typeId = -1;
                    propertyName = "Text";
                    break;
                case -2: //BeginStoryboard.Storyboard
                    typeId = -17;
                    propertyName = "Storyboard";
                    break;
                case -3: //BitmapEffectGroup.Children
                    typeId = -28;
                    propertyName = "Children";
                    break;
                case -4: //Border.Background
                    typeId = -50;
                    propertyName = "Background";
                    break;
                case -5: //Border.BorderBrush
                    typeId = -50;
                    propertyName = "BorderBrush";
                    break;
                case -6: //Border.BorderThickness
                    typeId = -50;
                    propertyName = "BorderThickness";
                    break;
                case -7: //ButtonBase.Command
                    typeId = -56;
                    propertyName = "Command";
                    break;
                case -8: //ButtonBase.CommandParameter
                    typeId = -56;
                    propertyName = "CommandParameter";
                    break;
                case -9: //ButtonBase.CommandTarget
                    typeId = -56;
                    propertyName = "CommandTarget";
                    break;
                case -10: //ButtonBase.IsPressed
                    typeId = -56;
                    propertyName = "IsPressed";
                    break;
                case -11: //ColumnDefinition.MaxWidth
                    typeId = -90;
                    propertyName = "MaxWidth";
                    break;
                case -12: //ColumnDefinition.MinWidth
                    typeId = -90;
                    propertyName = "MinWidth";
                    break;
                case -13: //ColumnDefinition.Width
                    typeId = -90;
                    propertyName = "Width";
                    break;
                case -14: //ContentControl.Content
                    typeId = -100;
                    propertyName = "Content";
                    break;
                case -15: //ContentControl.ContentTemplate
                    typeId = -100;
                    propertyName = "ContentTemplate";
                    break;
                case -16: //ContentControl.ContentTemplateSelector
                    typeId = -100;
                    propertyName = "ContentTemplateSelector";
                    break;
                case -17: //ContentControl.HasContent
                    typeId = -100;
                    propertyName = "HasContent";
                    break;
                case -18: //ContentElement.Focusable
                    typeId = -101;
                    propertyName = "Focusable";
                    break;
                case -19: //ContentPresenter.Content
                    typeId = -102;
                    propertyName = "Content";
                    break;
                case -20: //ContentPresenter.ContentSource
                    typeId = -102;
                    propertyName = "ContentSource";
                    break;
                case -21: //ContentPresenter.ContentTemplate
                    typeId = -102;
                    propertyName = "ContentTemplate";
                    break;
                case -22: //ContentPresenter.ContentTemplateSelector
                    typeId = -102;
                    propertyName = "ContentTemplateSelector";
                    break;
                case -23: //ContentPresenter.RecognizesAccessKey
                    typeId = -102;
                    propertyName = "RecognizesAccessKey";
                    break;
                case -24: //Control.Background
                    typeId = -107;
                    propertyName = "Background";
                    break;
                case -25: //Control.BorderBrush
                    typeId = -107;
                    propertyName = "BorderBrush";
                    break;
                case -26: //Control.BorderThickness
                    typeId = -107;
                    propertyName = "BorderThickness";
                    break;
                case -27: //Control.FontFamily
                    typeId = -107;
                    propertyName = "FontFamily";
                    break;
                case -28: //Control.FontSize
                    typeId = -107;
                    propertyName = "FontSize";
                    break;
                case -29: //Control.FontStretch
                    typeId = -107;
                    propertyName = "FontStretch";
                    break;
                case -30: //Control.FontStyle
                    typeId = -107;
                    propertyName = "FontStyle";
                    break;
                case -31: //Control.FontWeight
                    typeId = -107;
                    propertyName = "FontWeight";
                    break;
                case -32: //Control.Foreground
                    typeId = -107;
                    propertyName = "Foreground";
                    break;
                case -33: //Control.HorizontalContentAlignment
                    typeId = -107;
                    propertyName = "HorizontalContentAlignment";
                    break;
                case -34: //Control.IsTabStop
                    typeId = -107;
                    propertyName = "IsTabStop";
                    break;
                case -35: //Control.Padding
                    typeId = -107;
                    propertyName = "Padding";
                    break;
                case -36: //Control.TabIndex
                    typeId = -107;
                    propertyName = "TabIndex";
                    break;
                case -37: //Control.Template
                    typeId = -107;
                    propertyName = "Template";
                    break;
                case -38: //Control.VerticalContentAlignment
                    typeId = -107;
                    propertyName = "VerticalContentAlignment";
                    break;
                case -39: //DockPanel.Dock
                    typeId = -163;
                    propertyName = "Dock";
                    break;
                case -40: //DockPanel.LastChildFill
                    typeId = -163;
                    propertyName = "LastChildFill";
                    break;
                case -41: //DocumentViewerBase.Document
                    typeId = -167;
                    propertyName = "Document";
                    break;
                case -42: //DrawingGroup.Children
                    typeId = -183;
                    propertyName = "Children";
                    break;
                case -43: //FlowDocumentReader.Document
                    typeId = -211;
                    propertyName = "Document";
                    break;
                case -44: //FlowDocumentScrollViewer.Document
                    typeId = -212;
                    propertyName = "Document";
                    break;
                case -45: //FrameworkContentElement.Style
                    typeId = -225;
                    propertyName = "Style";
                    break;
                case -46: //FrameworkElement.FlowDirection
                    typeId = -226;
                    propertyName = "FlowDirection";
                    break;
                case -47: //FrameworkElement.Height
                    typeId = -226;
                    propertyName = "Height";
                    break;
                case -48: //FrameworkElement.HorizontalAlignment
                    typeId = -226;
                    propertyName = "HorizontalAlignment";
                    break;
                case -49: //FrameworkElement.Margin
                    typeId = -226;
                    propertyName = "Margin";
                    break;
                case -50: //FrameworkElement.MaxHeight
                    typeId = -226;
                    propertyName = "MaxHeight";
                    break;
                case -51: //FrameworkElement.MaxWidth
                    typeId = -226;
                    propertyName = "MaxWidth";
                    break;
                case -52: //FrameworkElement.MinHeight
                    typeId = -226;
                    propertyName = "MinHeight";
                    break;
                case -53: //FrameworkElement.MinWidth
                    typeId = -226;
                    propertyName = "MinWidth";
                    break;
                case -54: //FrameworkElement.Name
                    typeId = -226;
                    propertyName = "Name";
                    break;
                case -55: //FrameworkElement.Style
                    typeId = -226;
                    propertyName = "Style";
                    break;
                case -56: //FrameworkElement.VerticalAlignment
                    typeId = -226;
                    propertyName = "VerticalAlignment";
                    break;
                case -57: //FrameworkElement.Width
                    typeId = -226;
                    propertyName = "Width";
                    break;
                case -58: //GeneralTransformGroup.Children
                    typeId = -236;
                    propertyName = "Children";
                    break;
                case -59: //GeometryGroup.Children
                    typeId = -242;
                    propertyName = "Children";
                    break;
                case -60: //GradientBrush.GradientStops
                    typeId = -251;
                    propertyName = "GradientStops";
                    break;
                case -61: //Grid.Column
                    typeId = -254;
                    propertyName = "Column";
                    break;
                case -62: //Grid.ColumnSpan
                    typeId = -254;
                    propertyName = "ColumnSpan";
                    break;
                case -63: //Grid.Row
                    typeId = -254;
                    propertyName = "Row";
                    break;
                case -64: //Grid.RowSpan
                    typeId = -254;
                    propertyName = "RowSpan";
                    break;
                case -65: //GridViewColumn.Header
                    typeId = -259;
                    propertyName = "Header";
                    break;
                case -66: //HeaderedContentControl.HasHeader
                    typeId = -269;
                    propertyName = "HasHeader";
                    break;
                case -67: //HeaderedContentControl.Header
                    typeId = -269;
                    propertyName = "Header";
                    break;
                case -68: //HeaderedContentControl.HeaderTemplate
                    typeId = -269;
                    propertyName = "HeaderTemplate";
                    break;
                case -69: //HeaderedContentControl.HeaderTemplateSelector
                    typeId = -269;
                    propertyName = "HeaderTemplateSelector";
                    break;
                case -70: //HeaderedItemsControl.HasHeader
                    typeId = -270;
                    propertyName = "HasHeader";
                    break;
                case -71: //HeaderedItemsControl.Header
                    typeId = -270;
                    propertyName = "Header";
                    break;
                case -72: //HeaderedItemsControl.HeaderTemplate
                    typeId = -270;
                    propertyName = "HeaderTemplate";
                    break;
                case -73: //HeaderedItemsControl.HeaderTemplateSelector
                    typeId = -270;
                    propertyName = "HeaderTemplateSelector";
                    break;
                case -74: //Hyperlink.NavigateUri
                    typeId = -273;
                    propertyName = "NavigateUri";
                    break;
                case -75: //Image.Source
                    typeId = -281;
                    propertyName = "Source";
                    break;
                case -76: //Image.Stretch
                    typeId = -281;
                    propertyName = "Stretch";
                    break;
                case -77: //ItemsControl.ItemContainerStyle
                    typeId = -329;
                    propertyName = "ItemContainerStyle";
                    break;
                case -78: //ItemsControl.ItemContainerStyleSelector
                    typeId = -329;
                    propertyName = "ItemContainerStyleSelector";
                    break;
                case -79: //ItemsControl.ItemTemplate
                    typeId = -329;
                    propertyName = "ItemTemplate";
                    break;
                case -80: //ItemsControl.ItemTemplateSelector
                    typeId = -329;
                    propertyName = "ItemTemplateSelector";
                    break;
                case -81: //ItemsControl.ItemsPanel
                    typeId = -329;
                    propertyName = "ItemsPanel";
                    break;
                case -82: //ItemsControl.ItemsSource
                    typeId = -329;
                    propertyName = "ItemsSource";
                    break;
                case -83: //MaterialGroup.Children
                    typeId = -384;
                    propertyName = "Children";
                    break;
                case -84: //Model3DGroup.Children
                    typeId = -408;
                    propertyName = "Children";
                    break;
                case -85: //Page.Content
                    typeId = -434;
                    propertyName = "Content";
                    break;
                case -86: //Panel.Background
                    typeId = -437;
                    propertyName = "Background";
                    break;
                case -87: //Path.Data
                    typeId = -442;
                    propertyName = "Data";
                    break;
                case -88: //PathFigure.Segments
                    typeId = -443;
                    propertyName = "Segments";
                    break;
                case -89: //PathGeometry.Figures
                    typeId = -446;
                    propertyName = "Figures";
                    break;
                case -90: //Popup.Child
                    typeId = -485;
                    propertyName = "Child";
                    break;
                case -91: //Popup.IsOpen
                    typeId = -485;
                    propertyName = "IsOpen";
                    break;
                case -92: //Popup.Placement
                    typeId = -485;
                    propertyName = "Placement";
                    break;
                case -93: //Popup.PopupAnimation
                    typeId = -485;
                    propertyName = "PopupAnimation";
                    break;
                case -94: //RowDefinition.Height
                    typeId = -541;
                    propertyName = "Height";
                    break;
                case -95: //RowDefinition.MaxHeight
                    typeId = -541;
                    propertyName = "MaxHeight";
                    break;
                case -96: //RowDefinition.MinHeight
                    typeId = -541;
                    propertyName = "MinHeight";
                    break;
                case -97: //ScrollViewer.CanContentScroll
                    typeId = -550;
                    propertyName = "CanContentScroll";
                    break;
                case -98: //ScrollViewer.HorizontalScrollBarVisibility
                    typeId = -550;
                    propertyName = "HorizontalScrollBarVisibility";
                    break;
                case -99: //ScrollViewer.VerticalScrollBarVisibility
                    typeId = -550;
                    propertyName = "VerticalScrollBarVisibility";
                    break;
                case -100: //Shape.Fill
                    typeId = -558;
                    propertyName = "Fill";
                    break;
                case -101: //Shape.Stroke
                    typeId = -558;
                    propertyName = "Stroke";
                    break;
                case -102: //Shape.StrokeThickness
                    typeId = -558;
                    propertyName = "StrokeThickness";
                    break;
                case -103: //TextBlock.Background
                    typeId = -638;
                    propertyName = "Background";
                    break;
                case -104: //TextBlock.FontFamily
                    typeId = -638;
                    propertyName = "FontFamily";
                    break;
                case -105: //TextBlock.FontSize
                    typeId = -638;
                    propertyName = "FontSize";
                    break;
                case -106: //TextBlock.FontStretch
                    typeId = -638;
                    propertyName = "FontStretch";
                    break;
                case -107: //TextBlock.FontStyle
                    typeId = -638;
                    propertyName = "FontStyle";
                    break;
                case -108: //TextBlock.FontWeight
                    typeId = -638;
                    propertyName = "FontWeight";
                    break;
                case -109: //TextBlock.Foreground
                    typeId = -638;
                    propertyName = "Foreground";
                    break;
                case -110: //TextBlock.Text
                    typeId = -638;
                    propertyName = "Text";
                    break;
                case -111: //TextBlock.TextDecorations
                    typeId = -638;
                    propertyName = "TextDecorations";
                    break;
                case -112: //TextBlock.TextTrimming
                    typeId = -638;
                    propertyName = "TextTrimming";
                    break;
                case -113: //TextBlock.TextWrapping
                    typeId = -638;
                    propertyName = "TextWrapping";
                    break;
                case -114: //TextBox.Text
                    typeId = -639;
                    propertyName = "Text";
                    break;
                case -115: //TextElement.Background
                    typeId = -648;
                    propertyName = "Background";
                    break;
                case -116: //TextElement.FontFamily
                    typeId = -648;
                    propertyName = "FontFamily";
                    break;
                case -117: //TextElement.FontSize
                    typeId = -648;
                    propertyName = "FontSize";
                    break;
                case -118: //TextElement.FontStretch
                    typeId = -648;
                    propertyName = "FontStretch";
                    break;
                case -119: //TextElement.FontStyle
                    typeId = -648;
                    propertyName = "FontStyle";
                    break;
                case -120: //TextElement.FontWeight
                    typeId = -648;
                    propertyName = "FontWeight";
                    break;
                case -121: //TextElement.Foreground
                    typeId = -648;
                    propertyName = "Foreground";
                    break;
                case -122: //TimelineGroup.Children
                    typeId = -667;
                    propertyName = "Children";
                    break;
                case -123: //Track.IsDirectionReversed
                    typeId = -675;
                    propertyName = "IsDirectionReversed";
                    break;
                case -124: //Track.Maximum
                    typeId = -675;
                    propertyName = "Maximum";
                    break;
                case -125: //Track.Minimum
                    typeId = -675;
                    propertyName = "Minimum";
                    break;
                case -126: //Track.Orientation
                    typeId = -675;
                    propertyName = "Orientation";
                    break;
                case -127: //Track.Value
                    typeId = -675;
                    propertyName = "Value";
                    break;
                case -128: //Track.ViewportSize
                    typeId = -675;
                    propertyName = "ViewportSize";
                    break;
                case -129: //Transform3DGroup.Children
                    typeId = -679;
                    propertyName = "Children";
                    break;
                case -130: //TransformGroup.Children
                    typeId = -682;
                    propertyName = "Children";
                    break;
                case -131: //UIElement.ClipToBounds
                    typeId = -694;
                    propertyName = "ClipToBounds";
                    break;
                case -132: //UIElement.Focusable
                    typeId = -694;
                    propertyName = "Focusable";
                    break;
                case -133: //UIElement.IsEnabled
                    typeId = -694;
                    propertyName = "IsEnabled";
                    break;
                case -134: //UIElement.RenderTransform
                    typeId = -694;
                    propertyName = "RenderTransform";
                    break;
                case -135: //UIElement.Visibility
                    typeId = -694;
                    propertyName = "Visibility";
                    break;
                case -136: //Viewport3D.Children
                    typeId = -729;
                    propertyName = "Children";
                    break;
                case -138: //AdornedElementPlaceholder.Child
                    typeId = -2;
                    propertyName = "Child";
                    break;
                case -139: //AdornerDecorator.Child
                    typeId = -4;
                    propertyName = "Child";
                    break;
                case -140: //AnchoredBlock.Blocks
                    typeId = -8;
                    propertyName = "Blocks";
                    break;
                case -141: //ArrayExtension.Items
                    typeId = -14;
                    propertyName = "Items";
                    break;
                case -142: //BlockUIContainer.Child
                    typeId = -37;
                    propertyName = "Child";
                    break;
                case -143: //Bold.Inlines
                    typeId = -41;
                    propertyName = "Inlines";
                    break;
                case -144: //BooleanAnimationUsingKeyFrames.KeyFrames
                    typeId = -45;
                    propertyName = "KeyFrames";
                    break;
                case -145: //Border.Child
                    typeId = -50;
                    propertyName = "Child";
                    break;
                case -146: //BulletDecorator.Child
                    typeId = -54;
                    propertyName = "Child";
                    break;
                case -147: //Button.Content
                    typeId = -55;
                    propertyName = "Content";
                    break;
                case -148: //ButtonBase.Content
                    typeId = -56;
                    propertyName = "Content";
                    break;
                case -149: //ByteAnimationUsingKeyFrames.KeyFrames
                    typeId = -60;
                    propertyName = "KeyFrames";
                    break;
                case -150: //Canvas.Children
                    typeId = -66;
                    propertyName = "Children";
                    break;
                case -151: //CharAnimationUsingKeyFrames.KeyFrames
                    typeId = -69;
                    propertyName = "KeyFrames";
                    break;
                case -152: //CheckBox.Content
                    typeId = -74;
                    propertyName = "Content";
                    break;
                case -153: //ColorAnimationUsingKeyFrames.KeyFrames
                    typeId = -84;
                    propertyName = "KeyFrames";
                    break;
                case -154: //ComboBox.Items
                    typeId = -92;
                    propertyName = "Items";
                    break;
                case -155: //ComboBoxItem.Content
                    typeId = -93;
                    propertyName = "Content";
                    break;
                case -156: //ContextMenu.Items
                    typeId = -105;
                    propertyName = "Items";
                    break;
                case -157: //ControlTemplate.VisualTree
                    typeId = -108;
                    propertyName = "VisualTree";
                    break;
                case -158: //DataTemplate.VisualTree
                    typeId = -120;
                    propertyName = "VisualTree";
                    break;
                case -159: //DataTrigger.Setters
                    typeId = -122;
                    propertyName = "Setters";
                    break;
                case -160: //DecimalAnimationUsingKeyFrames.KeyFrames
                    typeId = -129;
                    propertyName = "KeyFrames";
                    break;
                case -161: //Decorator.Child
                    typeId = -133;
                    propertyName = "Child";
                    break;
                case -162: //DockPanel.Children
                    typeId = -163;
                    propertyName = "Children";
                    break;
                case -163: //DocumentViewer.Document
                    typeId = -166;
                    propertyName = "Document";
                    break;
                case -164: //DoubleAnimationUsingKeyFrames.KeyFrames
                    typeId = -171;
                    propertyName = "KeyFrames";
                    break;
                case -165: //EventTrigger.Actions
                    typeId = -198;
                    propertyName = "Actions";
                    break;
                case -166: //Expander.Content
                    typeId = -199;
                    propertyName = "Content";
                    break;
                case -167: //Figure.Blocks
                    typeId = -202;
                    propertyName = "Blocks";
                    break;
                case -168: //FixedDocument.Pages
                    typeId = -205;
                    propertyName = "Pages";
                    break;
                case -169: //FixedDocumentSequence.References
                    typeId = -206;
                    propertyName = "References";
                    break;
                case -170: //FixedPage.Children
                    typeId = -207;
                    propertyName = "Children";
                    break;
                case -171: //Floater.Blocks
                    typeId = -208;
                    propertyName = "Blocks";
                    break;
                case -172: //FlowDocument.Blocks
                    typeId = -209;
                    propertyName = "Blocks";
                    break;
                case -173: //FlowDocumentPageViewer.Document
                    typeId = -210;
                    propertyName = "Document";
                    break;
                case -174: //FrameworkTemplate.VisualTree
                    typeId = -231;
                    propertyName = "VisualTree";
                    break;
                case -175: //Grid.Children
                    typeId = -254;
                    propertyName = "Children";
                    break;
                case -176: //GridView.Columns
                    typeId = -258;
                    propertyName = "Columns";
                    break;
                case -177: //GridViewColumnHeader.Content
                    typeId = -260;
                    propertyName = "Content";
                    break;
                case -178: //GroupBox.Content
                    typeId = -264;
                    propertyName = "Content";
                    break;
                case -179: //GroupItem.Content
                    typeId = -265;
                    propertyName = "Content";
                    break;
                case -180: //HeaderedContentControl.Content
                    typeId = -269;
                    propertyName = "Content";
                    break;
                case -181: //HeaderedItemsControl.Items
                    typeId = -270;
                    propertyName = "Items";
                    break;
                case -182: //HierarchicalDataTemplate.VisualTree
                    typeId = -271;
                    propertyName = "VisualTree";
                    break;
                case -183: //Hyperlink.Inlines
                    typeId = -273;
                    propertyName = "Inlines";
                    break;
                case -184: //InkCanvas.Children
                    typeId = -288;
                    propertyName = "Children";
                    break;
                case -185: //InkPresenter.Child
                    typeId = -289;
                    propertyName = "Child";
                    break;
                case -186: //InlineUIContainer.Child
                    typeId = -292;
                    propertyName = "Child";
                    break;
                case -187: //InputScopeName.NameValue
                    typeId = -300;
                    propertyName = "NameValue";
                    break;
                case -188: //Int16AnimationUsingKeyFrames.KeyFrames
                    typeId = -305;
                    propertyName = "KeyFrames";
                    break;
                case -189: //Int32AnimationUsingKeyFrames.KeyFrames
                    typeId = -312;
                    propertyName = "KeyFrames";
                    break;
                case -190: //Int64AnimationUsingKeyFrames.KeyFrames
                    typeId = -323;
                    propertyName = "KeyFrames";
                    break;
                case -191: //Italic.Inlines
                    typeId = -327;
                    propertyName = "Inlines";
                    break;
                case -192: //ItemsControl.Items
                    typeId = -329;
                    propertyName = "Items";
                    break;
                case -193: //ItemsPanelTemplate.VisualTree
                    typeId = -330;
                    propertyName = "VisualTree";
                    break;
                case -194: //Label.Content
                    typeId = -346;
                    propertyName = "Content";
                    break;
                case -195: //LinearGradientBrush.GradientStops
                    typeId = -358;
                    propertyName = "GradientStops";
                    break;
                case -196: //List.ListItems
                    typeId = -372;
                    propertyName = "ListItems";
                    break;
                case -197: //ListBox.Items
                    typeId = -373;
                    propertyName = "Items";
                    break;
                case -198: //ListBoxItem.Content
                    typeId = -374;
                    propertyName = "Content";
                    break;
                case -199: //ListItem.Blocks
                    typeId = -376;
                    propertyName = "Blocks";
                    break;
                case -200: //ListView.Items
                    typeId = -377;
                    propertyName = "Items";
                    break;
                case -201: //ListViewItem.Content
                    typeId = -378;
                    propertyName = "Content";
                    break;
                case -202: //MatrixAnimationUsingKeyFrames.KeyFrames
                    typeId = -389;
                    propertyName = "KeyFrames";
                    break;
                case -203: //Menu.Items
                    typeId = -401;
                    propertyName = "Items";
                    break;
                case -204: //MenuBase.Items
                    typeId = -402;
                    propertyName = "Items";
                    break;
                case -205: //MenuItem.Items
                    typeId = -403;
                    propertyName = "Items";
                    break;
                case -206: //ModelVisual3D.Children
                    typeId = -409;
                    propertyName = "Children";
                    break;
                case -207: //MultiBinding.Bindings
                    typeId = -416;
                    propertyName = "Bindings";
                    break;
                case -208: //MultiDataTrigger.Setters
                    typeId = -418;
                    propertyName = "Setters";
                    break;
                case -209: //MultiTrigger.Setters
                    typeId = -419;
                    propertyName = "Setters";
                    break;
                case -210: //ObjectAnimationUsingKeyFrames.KeyFrames
                    typeId = -428;
                    propertyName = "KeyFrames";
                    break;
                case -211: //PageContent.Child
                    typeId = -435;
                    propertyName = "Child";
                    break;
                case -212: //PageFunctionBase.Content
                    typeId = -436;
                    propertyName = "Content";
                    break;
                case -213: //Panel.Children
                    typeId = -437;
                    propertyName = "Children";
                    break;
                case -214: //Paragraph.Inlines
                    typeId = -438;
                    propertyName = "Inlines";
                    break;
                case -215: //ParallelTimeline.Children
                    typeId = -439;
                    propertyName = "Children";
                    break;
                case -216: //Point3DAnimationUsingKeyFrames.KeyFrames
                    typeId = -460;
                    propertyName = "KeyFrames";
                    break;
                case -217: //PointAnimationUsingKeyFrames.KeyFrames
                    typeId = -470;
                    propertyName = "KeyFrames";
                    break;
                case -218: //PriorityBinding.Bindings
                    typeId = -487;
                    propertyName = "Bindings";
                    break;
                case -219: //QuaternionAnimationUsingKeyFrames.KeyFrames
                    typeId = -497;
                    propertyName = "KeyFrames";
                    break;
                case -220: //RadialGradientBrush.GradientStops
                    typeId = -502;
                    propertyName = "GradientStops";
                    break;
                case -221: //RadioButton.Content
                    typeId = -503;
                    propertyName = "Content";
                    break;
                case -222: //RectAnimationUsingKeyFrames.KeyFrames
                    typeId = -510;
                    propertyName = "KeyFrames";
                    break;
                case -223: //RepeatButton.Content
                    typeId = -522;
                    propertyName = "Content";
                    break;
                case -224: //RichTextBox.Document
                    typeId = -527;
                    propertyName = "Document";
                    break;
                case -225: //Rotation3DAnimationUsingKeyFrames.KeyFrames
                    typeId = -533;
                    propertyName = "KeyFrames";
                    break;
                case -226: //Run.Text
                    typeId = -542;
                    propertyName = "Text";
                    break;
                case -227: //ScrollViewer.Content
                    typeId = -550;
                    propertyName = "Content";
                    break;
                case -228: //Section.Blocks
                    typeId = -551;
                    propertyName = "Blocks";
                    break;
                case -229: //Selector.Items
                    typeId = -553;
                    propertyName = "Items";
                    break;
                case -230: //SingleAnimationUsingKeyFrames.KeyFrames
                    typeId = -562;
                    propertyName = "KeyFrames";
                    break;
                case -231: //SizeAnimationUsingKeyFrames.KeyFrames
                    typeId = -571;
                    propertyName = "KeyFrames";
                    break;
                case -232: //Span.Inlines
                    typeId = -580;
                    propertyName = "Inlines";
                    break;
                case -233: //StackPanel.Children
                    typeId = -601;
                    propertyName = "Children";
                    break;
                case -234: //StatusBar.Items
                    typeId = -604;
                    propertyName = "Items";
                    break;
                case -235: //StatusBarItem.Content
                    typeId = -605;
                    propertyName = "Content";
                    break;
                case -236: //Storyboard.Children
                    typeId = -608;
                    propertyName = "Children";
                    break;
                case -237: //StringAnimationUsingKeyFrames.KeyFrames
                    typeId = -614;
                    propertyName = "KeyFrames";
                    break;
                case -238: //Style.Setters
                    typeId = -620;
                    propertyName = "Setters";
                    break;
                case -239: //TabControl.Items
                    typeId = -623;
                    propertyName = "Items";
                    break;
                case -240: //TabItem.Content
                    typeId = -624;
                    propertyName = "Content";
                    break;
                case -241: //TabPanel.Children
                    typeId = -625;
                    propertyName = "Children";
                    break;
                case -242: //Table.RowGroups
                    typeId = -626;
                    propertyName = "RowGroups";
                    break;
                case -243: //TableCell.Blocks
                    typeId = -627;
                    propertyName = "Blocks";
                    break;
                case -244: //TableRow.Cells
                    typeId = -629;
                    propertyName = "Cells";
                    break;
                case -245: //TableRowGroup.Rows
                    typeId = -630;
                    propertyName = "Rows";
                    break;
                case -246: //TextBlock.Inlines
                    typeId = -638;
                    propertyName = "Inlines";
                    break;
                case -247: //ThicknessAnimationUsingKeyFrames.KeyFrames
                    typeId = -654;
                    propertyName = "KeyFrames";
                    break;
                case -248: //ToggleButton.Content
                    typeId = -668;
                    propertyName = "Content";
                    break;
                case -249: //ToolBar.Items
                    typeId = -669;
                    propertyName = "Items";
                    break;
                case -250: //ToolBarOverflowPanel.Children
                    typeId = -670;
                    propertyName = "Children";
                    break;
                case -251: //ToolBarPanel.Children
                    typeId = -671;
                    propertyName = "Children";
                    break;
                case -252: //ToolBarTray.ToolBars
                    typeId = -672;
                    propertyName = "ToolBars";
                    break;
                case -253: //ToolTip.Content
                    typeId = -673;
                    propertyName = "Content";
                    break;
                case -254: //TreeView.Items
                    typeId = -686;
                    propertyName = "Items";
                    break;
                case -255: //TreeViewItem.Items
                    typeId = -687;
                    propertyName = "Items";
                    break;
                case -256: //Trigger.Setters
                    typeId = -688;
                    propertyName = "Setters";
                    break;
                case -257: //Underline.Inlines
                    typeId = -702;
                    propertyName = "Inlines";
                    break;
                case -258: //UniformGrid.Children
                    typeId = -703;
                    propertyName = "Children";
                    break;
                case -259: //UserControl.Content
                    typeId = -706;
                    propertyName = "Content";
                    break;
                case -260: //Vector3DAnimationUsingKeyFrames.KeyFrames
                    typeId = -712;
                    propertyName = "KeyFrames";
                    break;
                case -261: //VectorAnimationUsingKeyFrames.KeyFrames
                    typeId = -720;
                    propertyName = "KeyFrames";
                    break;
                case -262: //Viewbox.Child
                    typeId = -728;
                    propertyName = "Child";
                    break;
                case -263: //Viewport3DVisual.Children
                    typeId = -730;
                    propertyName = "Children";
                    break;
                case -264: //VirtualizingPanel.Children
                    typeId = -731;
                    propertyName = "Children";
                    break;
                case -265: //VirtualizingStackPanel.Children
                    typeId = -732;
                    propertyName = "Children";
                    break;
                case -266: //Window.Content
                    typeId = -739;
                    propertyName = "Content";
                    break;
                case -267: //WrapPanel.Children
                    typeId = -742;
                    propertyName = "Children";
                    break;
                case -268: //XmlDataProvider.XmlSerializer
                    typeId = -754;
                    propertyName = "XmlSerializer";
                    break;
                default:
                    typeId = short.MinValue;
                    propertyName = null;
                    break;
            }

            return propertyName != null;
        }

        public static string GetKnownString(short stringId)
        {
            var result = stringId switch
            {
                -1 => "Name",
                -2 => "Uid",
                _ => null
            };
            return result;
        }

        public static Type GetTypeConverterForKnownProperty(short propertyId)
        {
            if (!GetKnownProperty(propertyId, out var declaringTypeId, out var propertyName)) return null;
            var typeConverterType = Markup.KnownTypes.GetKnownTypeConverterIdForProperty(
                (KnownElements)(-1 * declaringTypeId), propertyName);
            if (typeConverterType == KnownElements.UnknownElement) return null;
            return GetKnownType((short)(-1 * (short)typeConverterType));
        }

        // returns null for some known properties which can be either attachable or not
        public static bool? IsKnownPropertyAttachable(short propertyId)
        {
            if (propertyId is >= 0 or < MinKnownProperty) return null;
            return propertyId switch
            {
                //DockPanel.Dock
                -39 => true,
                //FrameworkElement.FlowDirection
                -46 => null,
                //Grid.Column
                -61 => true,
                //Grid.ColumnSpan
                -62 => true,
                //Grid.Row
                -63 => true,
                //Grid.RowSpan
                -64 => true,
                //ScrollViewer.CanContentScroll
                -97 => null,
                //ScrollViewer.HorizontalScrollBarVisibility
                -98 => null,
                //ScrollViewer.VerticalScrollBarVisibility
                -99 => null,
                //TextBlock.FontFamily
                -104 => null,
                //TextBlock.FontSize
                -105 => null,
                //TextBlock.FontStretch
                -106 => null,
                //TextBlock.FontStyle
                -107 => null,
                //TextBlock.FontWeight
                -108 => null,
                //TextBlock.Foreground
                -109 => null,
                //TextElement.FontFamily
                -116 => null,
                //TextElement.FontSize
                -117 => null,
                //TextElement.FontStretch
                -118 => null,
                //TextElement.FontStyle
                -119 => null,
                //TextElement.FontWeight
                -120 => null,
                //TextElement.Foreground
                -121 => null,
                // All other known properties are instance members
                _ => false
            };
        }
    }
}