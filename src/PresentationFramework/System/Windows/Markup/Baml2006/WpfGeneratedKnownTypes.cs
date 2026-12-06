// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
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
using System.Xaml.Schema;
using XamlReader = System.Windows.Markup.XamlReader;
using XamlWriter = System.Windows.Markup.XamlWriter;

namespace System.Windows.Baml2006;

internal partial class WpfSharedBamlSchemaContext : XamlSchemaContext
{
    private const int KnownTypeCount = 759;


    private WpfKnownType CreateKnownBamlType(short bamlNumber, bool isBamlType, bool useV3Rules)
    {
        return bamlNumber switch
        {
            1 => Create_BamlType_AccessText(isBamlType, useV3Rules),
            2 => Create_BamlType_AdornedElementPlaceholder(isBamlType, useV3Rules),
            3 => Create_BamlType_Adorner(isBamlType, useV3Rules),
            4 => Create_BamlType_AdornerDecorator(isBamlType, useV3Rules),
            5 => Create_BamlType_AdornerLayer(isBamlType, useV3Rules),
            6 => Create_BamlType_AffineTransform3D(isBamlType, useV3Rules),
            7 => Create_BamlType_AmbientLight(isBamlType, useV3Rules),
            8 => Create_BamlType_AnchoredBlock(isBamlType, useV3Rules),
            9 => Create_BamlType_Animatable(isBamlType, useV3Rules),
            10 => Create_BamlType_AnimationClock(isBamlType, useV3Rules),
            11 => Create_BamlType_AnimationTimeline(isBamlType, useV3Rules),
            12 => Create_BamlType_Application(isBamlType, useV3Rules),
            13 => Create_BamlType_ArcSegment(isBamlType, useV3Rules),
            14 => Create_BamlType_ArrayExtension(isBamlType, useV3Rules),
            15 => Create_BamlType_AxisAngleRotation3D(isBamlType, useV3Rules),
            16 => Create_BamlType_BaseIListConverter(isBamlType, useV3Rules), // type converter
            17 => Create_BamlType_BeginStoryboard(isBamlType, useV3Rules),
            18 => Create_BamlType_BevelBitmapEffect(isBamlType, useV3Rules),
            19 => Create_BamlType_BezierSegment(isBamlType, useV3Rules),
            20 => Create_BamlType_Binding(isBamlType, useV3Rules),
            21 => Create_BamlType_BindingBase(isBamlType, useV3Rules),
            22 => Create_BamlType_BindingExpression(isBamlType, useV3Rules),
            23 => Create_BamlType_BindingExpressionBase(isBamlType, useV3Rules),
            24 => Create_BamlType_BindingListCollectionView(isBamlType, useV3Rules),
            25 => Create_BamlType_BitmapDecoder(isBamlType, useV3Rules),
            26 => Create_BamlType_BitmapEffect(isBamlType, useV3Rules),
            27 => Create_BamlType_BitmapEffectCollection(isBamlType, useV3Rules),
            28 => Create_BamlType_BitmapEffectGroup(isBamlType, useV3Rules),
            29 => Create_BamlType_BitmapEffectInput(isBamlType, useV3Rules),
            30 => Create_BamlType_BitmapEncoder(isBamlType, useV3Rules),
            31 => Create_BamlType_BitmapFrame(isBamlType, useV3Rules),
            32 => Create_BamlType_BitmapImage(isBamlType, useV3Rules),
            33 => Create_BamlType_BitmapMetadata(isBamlType, useV3Rules),
            34 => Create_BamlType_BitmapPalette(isBamlType, useV3Rules),
            35 => Create_BamlType_BitmapSource(isBamlType, useV3Rules),
            36 => Create_BamlType_Block(isBamlType, useV3Rules),
            37 => Create_BamlType_BlockUIContainer(isBamlType, useV3Rules),
            38 => Create_BamlType_BlurBitmapEffect(isBamlType, useV3Rules),
            39 => Create_BamlType_BmpBitmapDecoder(isBamlType, useV3Rules),
            40 => Create_BamlType_BmpBitmapEncoder(isBamlType, useV3Rules),
            41 => Create_BamlType_Bold(isBamlType, useV3Rules),
            42 => Create_BamlType_BoolIListConverter(isBamlType, useV3Rules), // type converter
            43 => Create_BamlType_Boolean(isBamlType, useV3Rules),
            44 => Create_BamlType_BooleanAnimationBase(isBamlType, useV3Rules),
            45 => Create_BamlType_BooleanAnimationUsingKeyFrames(isBamlType, useV3Rules),
            46 => Create_BamlType_BooleanConverter(isBamlType, useV3Rules), // type converter
            47 => Create_BamlType_BooleanKeyFrame(isBamlType, useV3Rules),
            48 => Create_BamlType_BooleanKeyFrameCollection(isBamlType, useV3Rules),
            49 => Create_BamlType_BooleanToVisibilityConverter(isBamlType, useV3Rules),
            50 => Create_BamlType_Border(isBamlType, useV3Rules),
            51 => Create_BamlType_BorderGapMaskConverter(isBamlType, useV3Rules),
            52 => Create_BamlType_Brush(isBamlType, useV3Rules),
            53 => Create_BamlType_BrushConverter(isBamlType, useV3Rules), // type converter
            54 => Create_BamlType_BulletDecorator(isBamlType, useV3Rules),
            55 => Create_BamlType_Button(isBamlType, useV3Rules),
            56 => Create_BamlType_ButtonBase(isBamlType, useV3Rules),
            57 => Create_BamlType_Byte(isBamlType, useV3Rules),
            58 => Create_BamlType_ByteAnimation(isBamlType, useV3Rules),
            59 => Create_BamlType_ByteAnimationBase(isBamlType, useV3Rules),
            60 => Create_BamlType_ByteAnimationUsingKeyFrames(isBamlType, useV3Rules),
            61 => Create_BamlType_ByteConverter(isBamlType, useV3Rules), // type converter
            62 => Create_BamlType_ByteKeyFrame(isBamlType, useV3Rules),
            63 => Create_BamlType_ByteKeyFrameCollection(isBamlType, useV3Rules),
            64 => Create_BamlType_CachedBitmap(isBamlType, useV3Rules),
            65 => Create_BamlType_Camera(isBamlType, useV3Rules),
            66 => Create_BamlType_Canvas(isBamlType, useV3Rules),
            67 => Create_BamlType_Char(isBamlType, useV3Rules),
            68 => Create_BamlType_CharAnimationBase(isBamlType, useV3Rules),
            69 => Create_BamlType_CharAnimationUsingKeyFrames(isBamlType, useV3Rules),
            70 => Create_BamlType_CharConverter(isBamlType, useV3Rules), // type converter
            71 => Create_BamlType_CharIListConverter(isBamlType, useV3Rules), // type converter
            72 => Create_BamlType_CharKeyFrame(isBamlType, useV3Rules),
            73 => Create_BamlType_CharKeyFrameCollection(isBamlType, useV3Rules),
            74 => Create_BamlType_CheckBox(isBamlType, useV3Rules),
            75 => Create_BamlType_Clock(isBamlType, useV3Rules),
            76 => Create_BamlType_ClockController(isBamlType, useV3Rules),
            77 => Create_BamlType_ClockGroup(isBamlType, useV3Rules),
            78 => Create_BamlType_CollectionContainer(isBamlType, useV3Rules),
            79 => Create_BamlType_CollectionView(isBamlType, useV3Rules),
            80 => Create_BamlType_CollectionViewSource(isBamlType, useV3Rules),
            81 => Create_BamlType_Color(isBamlType, useV3Rules),
            82 => Create_BamlType_ColorAnimation(isBamlType, useV3Rules),
            83 => Create_BamlType_ColorAnimationBase(isBamlType, useV3Rules),
            84 => Create_BamlType_ColorAnimationUsingKeyFrames(isBamlType, useV3Rules),
            85 => Create_BamlType_ColorConvertedBitmap(isBamlType, useV3Rules),
            86 => Create_BamlType_ColorConvertedBitmapExtension(isBamlType, useV3Rules),
            87 => Create_BamlType_ColorConverter(isBamlType, useV3Rules), // type converter
            88 => Create_BamlType_ColorKeyFrame(isBamlType, useV3Rules),
            89 => Create_BamlType_ColorKeyFrameCollection(isBamlType, useV3Rules),
            90 => Create_BamlType_ColumnDefinition(isBamlType, useV3Rules),
            91 => Create_BamlType_CombinedGeometry(isBamlType, useV3Rules),
            92 => Create_BamlType_ComboBox(isBamlType, useV3Rules),
            93 => Create_BamlType_ComboBoxItem(isBamlType, useV3Rules),
            94 => Create_BamlType_CommandConverter(isBamlType, useV3Rules), // type converter
            95 => Create_BamlType_ComponentResourceKey(isBamlType, useV3Rules),
            96 => Create_BamlType_ComponentResourceKeyConverter(isBamlType, useV3Rules), // type converter
            97 => Create_BamlType_CompositionTarget(isBamlType, useV3Rules),
            98 => Create_BamlType_Condition(isBamlType, useV3Rules),
            99 => Create_BamlType_ContainerVisual(isBamlType, useV3Rules),
            100 => Create_BamlType_ContentControl(isBamlType, useV3Rules),
            101 => Create_BamlType_ContentElement(isBamlType, useV3Rules),
            102 => Create_BamlType_ContentPresenter(isBamlType, useV3Rules),
            103 => Create_BamlType_ContentPropertyAttribute(isBamlType, useV3Rules),
            104 => Create_BamlType_ContentWrapperAttribute(isBamlType, useV3Rules),
            105 => Create_BamlType_ContextMenu(isBamlType, useV3Rules),
            106 => Create_BamlType_ContextMenuService(isBamlType, useV3Rules),
            107 => Create_BamlType_Control(isBamlType, useV3Rules),
            108 => Create_BamlType_ControlTemplate(isBamlType, useV3Rules),
            109 => Create_BamlType_ControllableStoryboardAction(isBamlType, useV3Rules),
            110 => Create_BamlType_CornerRadius(isBamlType, useV3Rules),
            111 => Create_BamlType_CornerRadiusConverter(isBamlType, useV3Rules), // type converter
            112 => Create_BamlType_CroppedBitmap(isBamlType, useV3Rules),
            113 => Create_BamlType_CultureInfo(isBamlType, useV3Rules),
            114 => Create_BamlType_CultureInfoConverter(isBamlType, useV3Rules), // type converter
            115 => Create_BamlType_CultureInfoIetfLanguageTagConverter(isBamlType, useV3Rules), // type converter
            116 => Create_BamlType_Cursor(isBamlType, useV3Rules),
            117 => Create_BamlType_CursorConverter(isBamlType, useV3Rules), // type converter
            118 => Create_BamlType_DashStyle(isBamlType, useV3Rules),
            119 => Create_BamlType_DataChangedEventManager(isBamlType, useV3Rules),
            120 => Create_BamlType_DataTemplate(isBamlType, useV3Rules),
            121 => Create_BamlType_DataTemplateKey(isBamlType, useV3Rules),
            122 => Create_BamlType_DataTrigger(isBamlType, useV3Rules),
            123 => Create_BamlType_DateTime(isBamlType, useV3Rules),
            124 => Create_BamlType_DateTimeConverter(isBamlType, useV3Rules), // type converter
            125 => Create_BamlType_DateTimeConverter2(isBamlType, useV3Rules), // type converter
            126 => Create_BamlType_Decimal(isBamlType, useV3Rules),
            127 => Create_BamlType_DecimalAnimation(isBamlType, useV3Rules),
            128 => Create_BamlType_DecimalAnimationBase(isBamlType, useV3Rules),
            129 => Create_BamlType_DecimalAnimationUsingKeyFrames(isBamlType, useV3Rules),
            130 => Create_BamlType_DecimalConverter(isBamlType, useV3Rules), // type converter
            131 => Create_BamlType_DecimalKeyFrame(isBamlType, useV3Rules),
            132 => Create_BamlType_DecimalKeyFrameCollection(isBamlType, useV3Rules),
            133 => Create_BamlType_Decorator(isBamlType, useV3Rules),
            134 => Create_BamlType_DefinitionBase(isBamlType, useV3Rules),
            135 => Create_BamlType_DependencyObject(isBamlType, useV3Rules),
            136 => Create_BamlType_DependencyProperty(isBamlType, useV3Rules),
            137 => Create_BamlType_DependencyPropertyConverter(isBamlType, useV3Rules), // type converter
            138 => Create_BamlType_DialogResultConverter(isBamlType, useV3Rules), // type converter
            139 => Create_BamlType_DiffuseMaterial(isBamlType, useV3Rules),
            140 => Create_BamlType_DirectionalLight(isBamlType, useV3Rules),
            141 => Create_BamlType_DiscreteBooleanKeyFrame(isBamlType, useV3Rules),
            142 => Create_BamlType_DiscreteByteKeyFrame(isBamlType, useV3Rules),
            143 => Create_BamlType_DiscreteCharKeyFrame(isBamlType, useV3Rules),
            144 => Create_BamlType_DiscreteColorKeyFrame(isBamlType, useV3Rules),
            145 => Create_BamlType_DiscreteDecimalKeyFrame(isBamlType, useV3Rules),
            146 => Create_BamlType_DiscreteDoubleKeyFrame(isBamlType, useV3Rules),
            147 => Create_BamlType_DiscreteInt16KeyFrame(isBamlType, useV3Rules),
            148 => Create_BamlType_DiscreteInt32KeyFrame(isBamlType, useV3Rules),
            149 => Create_BamlType_DiscreteInt64KeyFrame(isBamlType, useV3Rules),
            150 => Create_BamlType_DiscreteMatrixKeyFrame(isBamlType, useV3Rules),
            151 => Create_BamlType_DiscreteObjectKeyFrame(isBamlType, useV3Rules),
            152 => Create_BamlType_DiscretePoint3DKeyFrame(isBamlType, useV3Rules),
            153 => Create_BamlType_DiscretePointKeyFrame(isBamlType, useV3Rules),
            154 => Create_BamlType_DiscreteQuaternionKeyFrame(isBamlType, useV3Rules),
            155 => Create_BamlType_DiscreteRectKeyFrame(isBamlType, useV3Rules),
            156 => Create_BamlType_DiscreteRotation3DKeyFrame(isBamlType, useV3Rules),
            157 => Create_BamlType_DiscreteSingleKeyFrame(isBamlType, useV3Rules),
            158 => Create_BamlType_DiscreteSizeKeyFrame(isBamlType, useV3Rules),
            159 => Create_BamlType_DiscreteStringKeyFrame(isBamlType, useV3Rules),
            160 => Create_BamlType_DiscreteThicknessKeyFrame(isBamlType, useV3Rules),
            161 => Create_BamlType_DiscreteVector3DKeyFrame(isBamlType, useV3Rules),
            162 => Create_BamlType_DiscreteVectorKeyFrame(isBamlType, useV3Rules),
            163 => Create_BamlType_DockPanel(isBamlType, useV3Rules),
            164 => Create_BamlType_DocumentPageView(isBamlType, useV3Rules),
            165 => Create_BamlType_DocumentReference(isBamlType, useV3Rules),
            166 => Create_BamlType_DocumentViewer(isBamlType, useV3Rules),
            167 => Create_BamlType_DocumentViewerBase(isBamlType, useV3Rules),
            168 => Create_BamlType_Double(isBamlType, useV3Rules),
            169 => Create_BamlType_DoubleAnimation(isBamlType, useV3Rules),
            170 => Create_BamlType_DoubleAnimationBase(isBamlType, useV3Rules),
            171 => Create_BamlType_DoubleAnimationUsingKeyFrames(isBamlType, useV3Rules),
            172 => Create_BamlType_DoubleAnimationUsingPath(isBamlType, useV3Rules),
            173 => Create_BamlType_DoubleCollection(isBamlType, useV3Rules),
            174 => Create_BamlType_DoubleCollectionConverter(isBamlType, useV3Rules), // type converter
            175 => Create_BamlType_DoubleConverter(isBamlType, useV3Rules), // type converter
            176 => Create_BamlType_DoubleIListConverter(isBamlType, useV3Rules), // type converter
            177 => Create_BamlType_DoubleKeyFrame(isBamlType, useV3Rules),
            178 => Create_BamlType_DoubleKeyFrameCollection(isBamlType, useV3Rules),
            179 => Create_BamlType_Drawing(isBamlType, useV3Rules),
            180 => Create_BamlType_DrawingBrush(isBamlType, useV3Rules),
            181 => Create_BamlType_DrawingCollection(isBamlType, useV3Rules),
            182 => Create_BamlType_DrawingContext(isBamlType, useV3Rules),
            183 => Create_BamlType_DrawingGroup(isBamlType, useV3Rules),
            184 => Create_BamlType_DrawingImage(isBamlType, useV3Rules),
            185 => Create_BamlType_DrawingVisual(isBamlType, useV3Rules),
            186 => Create_BamlType_DropShadowBitmapEffect(isBamlType, useV3Rules),
            187 => Create_BamlType_Duration(isBamlType, useV3Rules),
            188 => Create_BamlType_DurationConverter(isBamlType, useV3Rules), // type converter
            189 => Create_BamlType_DynamicResourceExtension(isBamlType, useV3Rules),
            190 => Create_BamlType_DynamicResourceExtensionConverter(isBamlType, useV3Rules), // type converter
            191 => Create_BamlType_Ellipse(isBamlType, useV3Rules),
            192 => Create_BamlType_EllipseGeometry(isBamlType, useV3Rules),
            193 => Create_BamlType_EmbossBitmapEffect(isBamlType, useV3Rules),
            194 => Create_BamlType_EmissiveMaterial(isBamlType, useV3Rules),
            195 => Create_BamlType_EnumConverter(isBamlType, useV3Rules), // type converter
            196 => Create_BamlType_EventManager(isBamlType, useV3Rules),
            197 => Create_BamlType_EventSetter(isBamlType, useV3Rules),
            198 => Create_BamlType_EventTrigger(isBamlType, useV3Rules),
            199 => Create_BamlType_Expander(isBamlType, useV3Rules),
            200 => Create_BamlType_Expression(isBamlType, useV3Rules),
            201 => Create_BamlType_ExpressionConverter(isBamlType, useV3Rules), // type converter
            202 => Create_BamlType_Figure(isBamlType, useV3Rules),
            203 => Create_BamlType_FigureLength(isBamlType, useV3Rules),
            204 => Create_BamlType_FigureLengthConverter(isBamlType, useV3Rules), // type converter
            205 => Create_BamlType_FixedDocument(isBamlType, useV3Rules),
            206 => Create_BamlType_FixedDocumentSequence(isBamlType, useV3Rules),
            207 => Create_BamlType_FixedPage(isBamlType, useV3Rules),
            208 => Create_BamlType_Floater(isBamlType, useV3Rules),
            209 => Create_BamlType_FlowDocument(isBamlType, useV3Rules),
            210 => Create_BamlType_FlowDocumentPageViewer(isBamlType, useV3Rules),
            211 => Create_BamlType_FlowDocumentReader(isBamlType, useV3Rules),
            212 => Create_BamlType_FlowDocumentScrollViewer(isBamlType, useV3Rules),
            213 => Create_BamlType_FocusManager(isBamlType, useV3Rules),
            214 => Create_BamlType_FontFamily(isBamlType, useV3Rules),
            215 => Create_BamlType_FontFamilyConverter(isBamlType, useV3Rules), // type converter
            216 => Create_BamlType_FontSizeConverter(isBamlType, useV3Rules), // type converter
            217 => Create_BamlType_FontStretch(isBamlType, useV3Rules),
            218 => Create_BamlType_FontStretchConverter(isBamlType, useV3Rules), // type converter
            219 => Create_BamlType_FontStyle(isBamlType, useV3Rules),
            220 => Create_BamlType_FontStyleConverter(isBamlType, useV3Rules), // type converter
            221 => Create_BamlType_FontWeight(isBamlType, useV3Rules),
            222 => Create_BamlType_FontWeightConverter(isBamlType, useV3Rules), // type converter
            223 => Create_BamlType_FormatConvertedBitmap(isBamlType, useV3Rules),
            224 => Create_BamlType_Frame(isBamlType, useV3Rules),
            225 => Create_BamlType_FrameworkContentElement(isBamlType, useV3Rules),
            226 => Create_BamlType_FrameworkElement(isBamlType, useV3Rules),
            227 => Create_BamlType_FrameworkElementFactory(isBamlType, useV3Rules),
            228 => Create_BamlType_FrameworkPropertyMetadata(isBamlType, useV3Rules),
            229 => Create_BamlType_FrameworkPropertyMetadataOptions(isBamlType, useV3Rules),
            230 => Create_BamlType_FrameworkRichTextComposition(isBamlType, useV3Rules),
            231 => Create_BamlType_FrameworkTemplate(isBamlType, useV3Rules),
            232 => Create_BamlType_FrameworkTextComposition(isBamlType, useV3Rules),
            233 => Create_BamlType_Freezable(isBamlType, useV3Rules),
            234 => Create_BamlType_GeneralTransform(isBamlType, useV3Rules),
            235 => Create_BamlType_GeneralTransformCollection(isBamlType, useV3Rules),
            236 => Create_BamlType_GeneralTransformGroup(isBamlType, useV3Rules),
            237 => Create_BamlType_Geometry(isBamlType, useV3Rules),
            238 => Create_BamlType_Geometry3D(isBamlType, useV3Rules),
            239 => Create_BamlType_GeometryCollection(isBamlType, useV3Rules),
            240 => Create_BamlType_GeometryConverter(isBamlType, useV3Rules), // type converter
            241 => Create_BamlType_GeometryDrawing(isBamlType, useV3Rules),
            242 => Create_BamlType_GeometryGroup(isBamlType, useV3Rules),
            243 => Create_BamlType_GeometryModel3D(isBamlType, useV3Rules),
            244 => Create_BamlType_GestureRecognizer(isBamlType, useV3Rules),
            245 => Create_BamlType_GifBitmapDecoder(isBamlType, useV3Rules),
            246 => Create_BamlType_GifBitmapEncoder(isBamlType, useV3Rules),
            247 => Create_BamlType_GlyphRun(isBamlType, useV3Rules),
            248 => Create_BamlType_GlyphRunDrawing(isBamlType, useV3Rules),
            249 => Create_BamlType_GlyphTypeface(isBamlType, useV3Rules),
            250 => Create_BamlType_Glyphs(isBamlType, useV3Rules),
            251 => Create_BamlType_GradientBrush(isBamlType, useV3Rules),
            252 => Create_BamlType_GradientStop(isBamlType, useV3Rules),
            253 => Create_BamlType_GradientStopCollection(isBamlType, useV3Rules),
            254 => Create_BamlType_Grid(isBamlType, useV3Rules),
            255 => Create_BamlType_GridLength(isBamlType, useV3Rules),
            256 => Create_BamlType_GridLengthConverter(isBamlType, useV3Rules), // type converter
            257 => Create_BamlType_GridSplitter(isBamlType, useV3Rules),
            258 => Create_BamlType_GridView(isBamlType, useV3Rules),
            259 => Create_BamlType_GridViewColumn(isBamlType, useV3Rules),
            260 => Create_BamlType_GridViewColumnHeader(isBamlType, useV3Rules),
            261 => Create_BamlType_GridViewHeaderRowPresenter(isBamlType, useV3Rules),
            262 => Create_BamlType_GridViewRowPresenter(isBamlType, useV3Rules),
            263 => Create_BamlType_GridViewRowPresenterBase(isBamlType, useV3Rules),
            264 => Create_BamlType_GroupBox(isBamlType, useV3Rules),
            265 => Create_BamlType_GroupItem(isBamlType, useV3Rules),
            266 => Create_BamlType_Guid(isBamlType, useV3Rules),
            267 => Create_BamlType_GuidConverter(isBamlType, useV3Rules), // type converter
            268 => Create_BamlType_GuidelineSet(isBamlType, useV3Rules),
            269 => Create_BamlType_HeaderedContentControl(isBamlType, useV3Rules),
            270 => Create_BamlType_HeaderedItemsControl(isBamlType, useV3Rules),
            271 => Create_BamlType_HierarchicalDataTemplate(isBamlType, useV3Rules),
            272 => Create_BamlType_HostVisual(isBamlType, useV3Rules),
            273 => Create_BamlType_Hyperlink(isBamlType, useV3Rules),
            274 => Create_BamlType_IAddChild(isBamlType, useV3Rules),
            275 => Create_BamlType_IAddChildInternal(isBamlType, useV3Rules),
            276 => Create_BamlType_ICommand(isBamlType, useV3Rules),
            277 => Create_BamlType_IComponentConnector(isBamlType, useV3Rules),
            278 => Create_BamlType_INameScope(isBamlType, useV3Rules),
            279 => Create_BamlType_IStyleConnector(isBamlType, useV3Rules),
            280 => Create_BamlType_IconBitmapDecoder(isBamlType, useV3Rules),
            281 => Create_BamlType_Image(isBamlType, useV3Rules),
            282 => Create_BamlType_ImageBrush(isBamlType, useV3Rules),
            283 => Create_BamlType_ImageDrawing(isBamlType, useV3Rules),
            284 => Create_BamlType_ImageMetadata(isBamlType, useV3Rules),
            285 => Create_BamlType_ImageSource(isBamlType, useV3Rules),
            286 => Create_BamlType_ImageSourceConverter(isBamlType, useV3Rules), // type converter
            287 => Create_BamlType_InPlaceBitmapMetadataWriter(isBamlType, useV3Rules),
            288 => Create_BamlType_InkCanvas(isBamlType, useV3Rules),
            289 => Create_BamlType_InkPresenter(isBamlType, useV3Rules),
            290 => Create_BamlType_Inline(isBamlType, useV3Rules),
            291 => Create_BamlType_InlineCollection(isBamlType, useV3Rules),
            292 => Create_BamlType_InlineUIContainer(isBamlType, useV3Rules),
            293 => Create_BamlType_InputBinding(isBamlType, useV3Rules),
            294 => Create_BamlType_InputDevice(isBamlType, useV3Rules),
            295 => Create_BamlType_InputLanguageManager(isBamlType, useV3Rules),
            296 => Create_BamlType_InputManager(isBamlType, useV3Rules),
            297 => Create_BamlType_InputMethod(isBamlType, useV3Rules),
            298 => Create_BamlType_InputScope(isBamlType, useV3Rules),
            299 => Create_BamlType_InputScopeConverter(isBamlType, useV3Rules), // type converter
            300 => Create_BamlType_InputScopeName(isBamlType, useV3Rules),
            301 => Create_BamlType_InputScopeNameConverter(isBamlType, useV3Rules), // type converter
            302 => Create_BamlType_Int16(isBamlType, useV3Rules),
            303 => Create_BamlType_Int16Animation(isBamlType, useV3Rules),
            304 => Create_BamlType_Int16AnimationBase(isBamlType, useV3Rules),
            305 => Create_BamlType_Int16AnimationUsingKeyFrames(isBamlType, useV3Rules),
            306 => Create_BamlType_Int16Converter(isBamlType, useV3Rules), // type converter
            307 => Create_BamlType_Int16KeyFrame(isBamlType, useV3Rules),
            308 => Create_BamlType_Int16KeyFrameCollection(isBamlType, useV3Rules),
            309 => Create_BamlType_Int32(isBamlType, useV3Rules),
            310 => Create_BamlType_Int32Animation(isBamlType, useV3Rules),
            311 => Create_BamlType_Int32AnimationBase(isBamlType, useV3Rules),
            312 => Create_BamlType_Int32AnimationUsingKeyFrames(isBamlType, useV3Rules),
            313 => Create_BamlType_Int32Collection(isBamlType, useV3Rules),
            314 => Create_BamlType_Int32CollectionConverter(isBamlType, useV3Rules), // type converter
            315 => Create_BamlType_Int32Converter(isBamlType, useV3Rules), // type converter
            316 => Create_BamlType_Int32KeyFrame(isBamlType, useV3Rules),
            317 => Create_BamlType_Int32KeyFrameCollection(isBamlType, useV3Rules),
            318 => Create_BamlType_Int32Rect(isBamlType, useV3Rules),
            319 => Create_BamlType_Int32RectConverter(isBamlType, useV3Rules), // type converter
            320 => Create_BamlType_Int64(isBamlType, useV3Rules),
            321 => Create_BamlType_Int64Animation(isBamlType, useV3Rules),
            322 => Create_BamlType_Int64AnimationBase(isBamlType, useV3Rules),
            323 => Create_BamlType_Int64AnimationUsingKeyFrames(isBamlType, useV3Rules),
            324 => Create_BamlType_Int64Converter(isBamlType, useV3Rules), // type converter
            325 => Create_BamlType_Int64KeyFrame(isBamlType, useV3Rules),
            326 => Create_BamlType_Int64KeyFrameCollection(isBamlType, useV3Rules),
            327 => Create_BamlType_Italic(isBamlType, useV3Rules),
            328 => Create_BamlType_ItemCollection(isBamlType, useV3Rules),
            329 => Create_BamlType_ItemsControl(isBamlType, useV3Rules),
            330 => Create_BamlType_ItemsPanelTemplate(isBamlType, useV3Rules),
            331 => Create_BamlType_ItemsPresenter(isBamlType, useV3Rules),
            332 => Create_BamlType_JournalEntry(isBamlType, useV3Rules),
            333 => Create_BamlType_JournalEntryListConverter(isBamlType, useV3Rules),
            334 => Create_BamlType_JournalEntryUnifiedViewConverter(isBamlType, useV3Rules),
            335 => Create_BamlType_JpegBitmapDecoder(isBamlType, useV3Rules),
            336 => Create_BamlType_JpegBitmapEncoder(isBamlType, useV3Rules),
            337 => Create_BamlType_KeyBinding(isBamlType, useV3Rules),
            338 => Create_BamlType_KeyConverter(isBamlType, useV3Rules), // type converter
            339 => Create_BamlType_KeyGesture(isBamlType, useV3Rules),
            340 => Create_BamlType_KeyGestureConverter(isBamlType, useV3Rules), // type converter
            341 => Create_BamlType_KeySpline(isBamlType, useV3Rules),
            342 => Create_BamlType_KeySplineConverter(isBamlType, useV3Rules), // type converter
            343 => Create_BamlType_KeyTime(isBamlType, useV3Rules),
            344 => Create_BamlType_KeyTimeConverter(isBamlType, useV3Rules), // type converter
            345 => Create_BamlType_KeyboardDevice(isBamlType, useV3Rules),
            346 => Create_BamlType_Label(isBamlType, useV3Rules),
            347 => Create_BamlType_LateBoundBitmapDecoder(isBamlType, useV3Rules),
            348 => Create_BamlType_LengthConverter(isBamlType, useV3Rules), // type converter
            349 => Create_BamlType_Light(isBamlType, useV3Rules),
            350 => Create_BamlType_Line(isBamlType, useV3Rules),
            351 => Create_BamlType_LineBreak(isBamlType, useV3Rules),
            352 => Create_BamlType_LineGeometry(isBamlType, useV3Rules),
            353 => Create_BamlType_LineSegment(isBamlType, useV3Rules),
            354 => Create_BamlType_LinearByteKeyFrame(isBamlType, useV3Rules),
            355 => Create_BamlType_LinearColorKeyFrame(isBamlType, useV3Rules),
            356 => Create_BamlType_LinearDecimalKeyFrame(isBamlType, useV3Rules),
            357 => Create_BamlType_LinearDoubleKeyFrame(isBamlType, useV3Rules),
            358 => Create_BamlType_LinearGradientBrush(isBamlType, useV3Rules),
            359 => Create_BamlType_LinearInt16KeyFrame(isBamlType, useV3Rules),
            360 => Create_BamlType_LinearInt32KeyFrame(isBamlType, useV3Rules),
            361 => Create_BamlType_LinearInt64KeyFrame(isBamlType, useV3Rules),
            362 => Create_BamlType_LinearPoint3DKeyFrame(isBamlType, useV3Rules),
            363 => Create_BamlType_LinearPointKeyFrame(isBamlType, useV3Rules),
            364 => Create_BamlType_LinearQuaternionKeyFrame(isBamlType, useV3Rules),
            365 => Create_BamlType_LinearRectKeyFrame(isBamlType, useV3Rules),
            366 => Create_BamlType_LinearRotation3DKeyFrame(isBamlType, useV3Rules),
            367 => Create_BamlType_LinearSingleKeyFrame(isBamlType, useV3Rules),
            368 => Create_BamlType_LinearSizeKeyFrame(isBamlType, useV3Rules),
            369 => Create_BamlType_LinearThicknessKeyFrame(isBamlType, useV3Rules),
            370 => Create_BamlType_LinearVector3DKeyFrame(isBamlType, useV3Rules),
            371 => Create_BamlType_LinearVectorKeyFrame(isBamlType, useV3Rules),
            372 => Create_BamlType_List(isBamlType, useV3Rules),
            373 => Create_BamlType_ListBox(isBamlType, useV3Rules),
            374 => Create_BamlType_ListBoxItem(isBamlType, useV3Rules),
            375 => Create_BamlType_ListCollectionView(isBamlType, useV3Rules),
            376 => Create_BamlType_ListItem(isBamlType, useV3Rules),
            377 => Create_BamlType_ListView(isBamlType, useV3Rules),
            378 => Create_BamlType_ListViewItem(isBamlType, useV3Rules),
            379 => Create_BamlType_Localization(isBamlType, useV3Rules),
            380 => Create_BamlType_LostFocusEventManager(isBamlType, useV3Rules),
            381 => Create_BamlType_MarkupExtension(isBamlType, useV3Rules),
            382 => Create_BamlType_Material(isBamlType, useV3Rules),
            383 => Create_BamlType_MaterialCollection(isBamlType, useV3Rules),
            384 => Create_BamlType_MaterialGroup(isBamlType, useV3Rules),
            385 => Create_BamlType_Matrix(isBamlType, useV3Rules),
            386 => Create_BamlType_Matrix3D(isBamlType, useV3Rules),
            387 => Create_BamlType_Matrix3DConverter(isBamlType, useV3Rules), // type converter
            388 => Create_BamlType_MatrixAnimationBase(isBamlType, useV3Rules),
            389 => Create_BamlType_MatrixAnimationUsingKeyFrames(isBamlType, useV3Rules),
            390 => Create_BamlType_MatrixAnimationUsingPath(isBamlType, useV3Rules),
            391 => Create_BamlType_MatrixCamera(isBamlType, useV3Rules),
            392 => Create_BamlType_MatrixConverter(isBamlType, useV3Rules), // type converter
            393 => Create_BamlType_MatrixKeyFrame(isBamlType, useV3Rules),
            394 => Create_BamlType_MatrixKeyFrameCollection(isBamlType, useV3Rules),
            395 => Create_BamlType_MatrixTransform(isBamlType, useV3Rules),
            396 => Create_BamlType_MatrixTransform3D(isBamlType, useV3Rules),
            397 => Create_BamlType_MediaClock(isBamlType, useV3Rules),
            398 => Create_BamlType_MediaElement(isBamlType, useV3Rules),
            399 => Create_BamlType_MediaPlayer(isBamlType, useV3Rules),
            400 => Create_BamlType_MediaTimeline(isBamlType, useV3Rules),
            401 => Create_BamlType_Menu(isBamlType, useV3Rules),
            402 => Create_BamlType_MenuBase(isBamlType, useV3Rules),
            403 => Create_BamlType_MenuItem(isBamlType, useV3Rules),
            404 => Create_BamlType_MenuScrollingVisibilityConverter(isBamlType, useV3Rules),
            405 => Create_BamlType_MeshGeometry3D(isBamlType, useV3Rules),
            406 => Create_BamlType_Model3D(isBamlType, useV3Rules),
            407 => Create_BamlType_Model3DCollection(isBamlType, useV3Rules),
            408 => Create_BamlType_Model3DGroup(isBamlType, useV3Rules),
            409 => Create_BamlType_ModelVisual3D(isBamlType, useV3Rules),
            410 => Create_BamlType_ModifierKeysConverter(isBamlType, useV3Rules), // type converter
            411 => Create_BamlType_MouseActionConverter(isBamlType, useV3Rules), // type converter
            412 => Create_BamlType_MouseBinding(isBamlType, useV3Rules),
            413 => Create_BamlType_MouseDevice(isBamlType, useV3Rules),
            414 => Create_BamlType_MouseGesture(isBamlType, useV3Rules),
            415 => Create_BamlType_MouseGestureConverter(isBamlType, useV3Rules), // type converter
            416 => Create_BamlType_MultiBinding(isBamlType, useV3Rules),
            417 => Create_BamlType_MultiBindingExpression(isBamlType, useV3Rules),
            418 => Create_BamlType_MultiDataTrigger(isBamlType, useV3Rules),
            419 => Create_BamlType_MultiTrigger(isBamlType, useV3Rules),
            420 => Create_BamlType_NameScope(isBamlType, useV3Rules),
            421 => Create_BamlType_NavigationWindow(isBamlType, useV3Rules),
            422 => Create_BamlType_NullExtension(isBamlType, useV3Rules),
            423 => Create_BamlType_NullableBoolConverter(isBamlType, useV3Rules), // type converter
            424 => Create_BamlType_NullableConverter(isBamlType, useV3Rules), // type converter
            425 => Create_BamlType_NumberSubstitution(isBamlType, useV3Rules),
            426 => Create_BamlType_Object(isBamlType, useV3Rules),
            427 => Create_BamlType_ObjectAnimationBase(isBamlType, useV3Rules),
            428 => Create_BamlType_ObjectAnimationUsingKeyFrames(isBamlType, useV3Rules),
            429 => Create_BamlType_ObjectDataProvider(isBamlType, useV3Rules),
            430 => Create_BamlType_ObjectKeyFrame(isBamlType, useV3Rules),
            431 => Create_BamlType_ObjectKeyFrameCollection(isBamlType, useV3Rules),
            432 => Create_BamlType_OrthographicCamera(isBamlType, useV3Rules),
            433 => Create_BamlType_OuterGlowBitmapEffect(isBamlType, useV3Rules),
            434 => Create_BamlType_Page(isBamlType, useV3Rules),
            435 => Create_BamlType_PageContent(isBamlType, useV3Rules),
            436 => Create_BamlType_PageFunctionBase(isBamlType, useV3Rules),
            437 => Create_BamlType_Panel(isBamlType, useV3Rules),
            438 => Create_BamlType_Paragraph(isBamlType, useV3Rules),
            439 => Create_BamlType_ParallelTimeline(isBamlType, useV3Rules),
            440 => Create_BamlType_ParserContext(isBamlType, useV3Rules),
            441 => Create_BamlType_PasswordBox(isBamlType, useV3Rules),
            442 => Create_BamlType_Path(isBamlType, useV3Rules),
            443 => Create_BamlType_PathFigure(isBamlType, useV3Rules),
            444 => Create_BamlType_PathFigureCollection(isBamlType, useV3Rules),
            445 => Create_BamlType_PathFigureCollectionConverter(isBamlType, useV3Rules), // type converter
            446 => Create_BamlType_PathGeometry(isBamlType, useV3Rules),
            447 => Create_BamlType_PathSegment(isBamlType, useV3Rules),
            448 => Create_BamlType_PathSegmentCollection(isBamlType, useV3Rules),
            449 => Create_BamlType_PauseStoryboard(isBamlType, useV3Rules),
            450 => Create_BamlType_Pen(isBamlType, useV3Rules),
            451 => Create_BamlType_PerspectiveCamera(isBamlType, useV3Rules),
            452 => Create_BamlType_PixelFormat(isBamlType, useV3Rules),
            453 => Create_BamlType_PixelFormatConverter(isBamlType, useV3Rules), // type converter
            454 => Create_BamlType_PngBitmapDecoder(isBamlType, useV3Rules),
            455 => Create_BamlType_PngBitmapEncoder(isBamlType, useV3Rules),
            456 => Create_BamlType_Point(isBamlType, useV3Rules),
            457 => Create_BamlType_Point3D(isBamlType, useV3Rules),
            458 => Create_BamlType_Point3DAnimation(isBamlType, useV3Rules),
            459 => Create_BamlType_Point3DAnimationBase(isBamlType, useV3Rules),
            460 => Create_BamlType_Point3DAnimationUsingKeyFrames(isBamlType, useV3Rules),
            461 => Create_BamlType_Point3DCollection(isBamlType, useV3Rules),
            462 => Create_BamlType_Point3DCollectionConverter(isBamlType, useV3Rules), // type converter
            463 => Create_BamlType_Point3DConverter(isBamlType, useV3Rules), // type converter
            464 => Create_BamlType_Point3DKeyFrame(isBamlType, useV3Rules),
            465 => Create_BamlType_Point3DKeyFrameCollection(isBamlType, useV3Rules),
            466 => Create_BamlType_Point4D(isBamlType, useV3Rules),
            467 => Create_BamlType_Point4DConverter(isBamlType, useV3Rules), // type converter
            468 => Create_BamlType_PointAnimation(isBamlType, useV3Rules),
            469 => Create_BamlType_PointAnimationBase(isBamlType, useV3Rules),
            470 => Create_BamlType_PointAnimationUsingKeyFrames(isBamlType, useV3Rules),
            471 => Create_BamlType_PointAnimationUsingPath(isBamlType, useV3Rules),
            472 => Create_BamlType_PointCollection(isBamlType, useV3Rules),
            473 => Create_BamlType_PointCollectionConverter(isBamlType, useV3Rules), // type converter
            474 => Create_BamlType_PointConverter(isBamlType, useV3Rules), // type converter
            475 => Create_BamlType_PointIListConverter(isBamlType, useV3Rules), // type converter
            476 => Create_BamlType_PointKeyFrame(isBamlType, useV3Rules),
            477 => Create_BamlType_PointKeyFrameCollection(isBamlType, useV3Rules),
            478 => Create_BamlType_PointLight(isBamlType, useV3Rules),
            479 => Create_BamlType_PointLightBase(isBamlType, useV3Rules),
            480 => Create_BamlType_PolyBezierSegment(isBamlType, useV3Rules),
            481 => Create_BamlType_PolyLineSegment(isBamlType, useV3Rules),
            482 => Create_BamlType_PolyQuadraticBezierSegment(isBamlType, useV3Rules),
            483 => Create_BamlType_Polygon(isBamlType, useV3Rules),
            484 => Create_BamlType_Polyline(isBamlType, useV3Rules),
            485 => Create_BamlType_Popup(isBamlType, useV3Rules),
            486 => Create_BamlType_PresentationSource(isBamlType, useV3Rules),
            487 => Create_BamlType_PriorityBinding(isBamlType, useV3Rules),
            488 => Create_BamlType_PriorityBindingExpression(isBamlType, useV3Rules),
            489 => Create_BamlType_ProgressBar(isBamlType, useV3Rules),
            490 => Create_BamlType_ProjectionCamera(isBamlType, useV3Rules),
            491 => Create_BamlType_PropertyPath(isBamlType, useV3Rules),
            492 => Create_BamlType_PropertyPathConverter(isBamlType, useV3Rules), // type converter
            493 => Create_BamlType_QuadraticBezierSegment(isBamlType, useV3Rules),
            494 => Create_BamlType_Quaternion(isBamlType, useV3Rules),
            495 => Create_BamlType_QuaternionAnimation(isBamlType, useV3Rules),
            496 => Create_BamlType_QuaternionAnimationBase(isBamlType, useV3Rules),
            497 => Create_BamlType_QuaternionAnimationUsingKeyFrames(isBamlType, useV3Rules),
            498 => Create_BamlType_QuaternionConverter(isBamlType, useV3Rules), // type converter
            499 => Create_BamlType_QuaternionKeyFrame(isBamlType, useV3Rules),
            500 => Create_BamlType_QuaternionKeyFrameCollection(isBamlType, useV3Rules),
            501 => Create_BamlType_QuaternionRotation3D(isBamlType, useV3Rules),
            502 => Create_BamlType_RadialGradientBrush(isBamlType, useV3Rules),
            503 => Create_BamlType_RadioButton(isBamlType, useV3Rules),
            504 => Create_BamlType_RangeBase(isBamlType, useV3Rules),
            505 => Create_BamlType_Rect(isBamlType, useV3Rules),
            506 => Create_BamlType_Rect3D(isBamlType, useV3Rules),
            507 => Create_BamlType_Rect3DConverter(isBamlType, useV3Rules), // type converter
            508 => Create_BamlType_RectAnimation(isBamlType, useV3Rules),
            509 => Create_BamlType_RectAnimationBase(isBamlType, useV3Rules),
            510 => Create_BamlType_RectAnimationUsingKeyFrames(isBamlType, useV3Rules),
            511 => Create_BamlType_RectConverter(isBamlType, useV3Rules), // type converter
            512 => Create_BamlType_RectKeyFrame(isBamlType, useV3Rules),
            513 => Create_BamlType_RectKeyFrameCollection(isBamlType, useV3Rules),
            514 => Create_BamlType_Rectangle(isBamlType, useV3Rules),
            515 => Create_BamlType_RectangleGeometry(isBamlType, useV3Rules),
            516 => Create_BamlType_RelativeSource(isBamlType, useV3Rules),
            517 => Create_BamlType_RemoveStoryboard(isBamlType, useV3Rules),
            518 => Create_BamlType_RenderOptions(isBamlType, useV3Rules),
            519 => Create_BamlType_RenderTargetBitmap(isBamlType, useV3Rules),
            520 => Create_BamlType_RepeatBehavior(isBamlType, useV3Rules),
            521 => Create_BamlType_RepeatBehaviorConverter(isBamlType, useV3Rules), // type converter
            522 => Create_BamlType_RepeatButton(isBamlType, useV3Rules),
            523 => Create_BamlType_ResizeGrip(isBamlType, useV3Rules),
            524 => Create_BamlType_ResourceDictionary(isBamlType, useV3Rules),
            525 => Create_BamlType_ResourceKey(isBamlType, useV3Rules),
            526 => Create_BamlType_ResumeStoryboard(isBamlType, useV3Rules),
            527 => Create_BamlType_RichTextBox(isBamlType, useV3Rules),
            528 => Create_BamlType_RotateTransform(isBamlType, useV3Rules),
            529 => Create_BamlType_RotateTransform3D(isBamlType, useV3Rules),
            530 => Create_BamlType_Rotation3D(isBamlType, useV3Rules),
            531 => Create_BamlType_Rotation3DAnimation(isBamlType, useV3Rules),
            532 => Create_BamlType_Rotation3DAnimationBase(isBamlType, useV3Rules),
            533 => Create_BamlType_Rotation3DAnimationUsingKeyFrames(isBamlType, useV3Rules),
            534 => Create_BamlType_Rotation3DKeyFrame(isBamlType, useV3Rules),
            535 => Create_BamlType_Rotation3DKeyFrameCollection(isBamlType, useV3Rules),
            536 => Create_BamlType_RoutedCommand(isBamlType, useV3Rules),
            537 => Create_BamlType_RoutedEvent(isBamlType, useV3Rules),
            538 => Create_BamlType_RoutedEventConverter(isBamlType, useV3Rules), // type converter
            539 => Create_BamlType_RoutedUICommand(isBamlType, useV3Rules),
            540 => Create_BamlType_RoutingStrategy(isBamlType, useV3Rules),
            541 => Create_BamlType_RowDefinition(isBamlType, useV3Rules),
            542 => Create_BamlType_Run(isBamlType, useV3Rules),
            543 => Create_BamlType_RuntimeNamePropertyAttribute(isBamlType, useV3Rules),
            544 => Create_BamlType_SByte(isBamlType, useV3Rules),
            545 => Create_BamlType_SByteConverter(isBamlType, useV3Rules), // type converter
            546 => Create_BamlType_ScaleTransform(isBamlType, useV3Rules),
            547 => Create_BamlType_ScaleTransform3D(isBamlType, useV3Rules),
            548 => Create_BamlType_ScrollBar(isBamlType, useV3Rules),
            549 => Create_BamlType_ScrollContentPresenter(isBamlType, useV3Rules),
            550 => Create_BamlType_ScrollViewer(isBamlType, useV3Rules),
            551 => Create_BamlType_Section(isBamlType, useV3Rules),
            552 => Create_BamlType_SeekStoryboard(isBamlType, useV3Rules),
            553 => Create_BamlType_Selector(isBamlType, useV3Rules),
            554 => Create_BamlType_Separator(isBamlType, useV3Rules),
            555 => Create_BamlType_SetStoryboardSpeedRatio(isBamlType, useV3Rules),
            556 => Create_BamlType_Setter(isBamlType, useV3Rules),
            557 => Create_BamlType_SetterBase(isBamlType, useV3Rules),
            558 => Create_BamlType_Shape(isBamlType, useV3Rules),
            559 => Create_BamlType_Single(isBamlType, useV3Rules),
            560 => Create_BamlType_SingleAnimation(isBamlType, useV3Rules),
            561 => Create_BamlType_SingleAnimationBase(isBamlType, useV3Rules),
            562 => Create_BamlType_SingleAnimationUsingKeyFrames(isBamlType, useV3Rules),
            563 => Create_BamlType_SingleConverter(isBamlType, useV3Rules), // type converter
            564 => Create_BamlType_SingleKeyFrame(isBamlType, useV3Rules),
            565 => Create_BamlType_SingleKeyFrameCollection(isBamlType, useV3Rules),
            566 => Create_BamlType_Size(isBamlType, useV3Rules),
            567 => Create_BamlType_Size3D(isBamlType, useV3Rules),
            568 => Create_BamlType_Size3DConverter(isBamlType, useV3Rules), // type converter
            569 => Create_BamlType_SizeAnimation(isBamlType, useV3Rules),
            570 => Create_BamlType_SizeAnimationBase(isBamlType, useV3Rules),
            571 => Create_BamlType_SizeAnimationUsingKeyFrames(isBamlType, useV3Rules),
            572 => Create_BamlType_SizeConverter(isBamlType, useV3Rules), // type converter
            573 => Create_BamlType_SizeKeyFrame(isBamlType, useV3Rules),
            574 => Create_BamlType_SizeKeyFrameCollection(isBamlType, useV3Rules),
            575 => Create_BamlType_SkewTransform(isBamlType, useV3Rules),
            576 => Create_BamlType_SkipStoryboardToFill(isBamlType, useV3Rules),
            577 => Create_BamlType_Slider(isBamlType, useV3Rules),
            578 => Create_BamlType_SolidColorBrush(isBamlType, useV3Rules),
            579 => Create_BamlType_SoundPlayerAction(isBamlType, useV3Rules),
            580 => Create_BamlType_Span(isBamlType, useV3Rules),
            581 => Create_BamlType_SpecularMaterial(isBamlType, useV3Rules),
            582 => Create_BamlType_SpellCheck(isBamlType, useV3Rules),
            583 => Create_BamlType_SplineByteKeyFrame(isBamlType, useV3Rules),
            584 => Create_BamlType_SplineColorKeyFrame(isBamlType, useV3Rules),
            585 => Create_BamlType_SplineDecimalKeyFrame(isBamlType, useV3Rules),
            586 => Create_BamlType_SplineDoubleKeyFrame(isBamlType, useV3Rules),
            587 => Create_BamlType_SplineInt16KeyFrame(isBamlType, useV3Rules),
            588 => Create_BamlType_SplineInt32KeyFrame(isBamlType, useV3Rules),
            589 => Create_BamlType_SplineInt64KeyFrame(isBamlType, useV3Rules),
            590 => Create_BamlType_SplinePoint3DKeyFrame(isBamlType, useV3Rules),
            591 => Create_BamlType_SplinePointKeyFrame(isBamlType, useV3Rules),
            592 => Create_BamlType_SplineQuaternionKeyFrame(isBamlType, useV3Rules),
            593 => Create_BamlType_SplineRectKeyFrame(isBamlType, useV3Rules),
            594 => Create_BamlType_SplineRotation3DKeyFrame(isBamlType, useV3Rules),
            595 => Create_BamlType_SplineSingleKeyFrame(isBamlType, useV3Rules),
            596 => Create_BamlType_SplineSizeKeyFrame(isBamlType, useV3Rules),
            597 => Create_BamlType_SplineThicknessKeyFrame(isBamlType, useV3Rules),
            598 => Create_BamlType_SplineVector3DKeyFrame(isBamlType, useV3Rules),
            599 => Create_BamlType_SplineVectorKeyFrame(isBamlType, useV3Rules),
            600 => Create_BamlType_SpotLight(isBamlType, useV3Rules),
            601 => Create_BamlType_StackPanel(isBamlType, useV3Rules),
            602 => Create_BamlType_StaticExtension(isBamlType, useV3Rules),
            603 => Create_BamlType_StaticResourceExtension(isBamlType, useV3Rules),
            604 => Create_BamlType_StatusBar(isBamlType, useV3Rules),
            605 => Create_BamlType_StatusBarItem(isBamlType, useV3Rules),
            606 => Create_BamlType_StickyNoteControl(isBamlType, useV3Rules),
            607 => Create_BamlType_StopStoryboard(isBamlType, useV3Rules),
            608 => Create_BamlType_Storyboard(isBamlType, useV3Rules),
            609 => Create_BamlType_StreamGeometry(isBamlType, useV3Rules),
            610 => Create_BamlType_StreamGeometryContext(isBamlType, useV3Rules),
            611 => Create_BamlType_StreamResourceInfo(isBamlType, useV3Rules),
            612 => Create_BamlType_String(isBamlType, useV3Rules),
            613 => Create_BamlType_StringAnimationBase(isBamlType, useV3Rules),
            614 => Create_BamlType_StringAnimationUsingKeyFrames(isBamlType, useV3Rules),
            615 => Create_BamlType_StringConverter(isBamlType, useV3Rules), // type converter
            616 => Create_BamlType_StringKeyFrame(isBamlType, useV3Rules),
            617 => Create_BamlType_StringKeyFrameCollection(isBamlType, useV3Rules),
            618 => Create_BamlType_StrokeCollection(isBamlType, useV3Rules),
            619 => Create_BamlType_StrokeCollectionConverter(isBamlType, useV3Rules), // type converter
            620 => Create_BamlType_Style(isBamlType, useV3Rules),
            621 => Create_BamlType_Stylus(isBamlType, useV3Rules),
            622 => Create_BamlType_StylusDevice(isBamlType, useV3Rules),
            623 => Create_BamlType_TabControl(isBamlType, useV3Rules),
            624 => Create_BamlType_TabItem(isBamlType, useV3Rules),
            625 => Create_BamlType_TabPanel(isBamlType, useV3Rules),
            626 => Create_BamlType_Table(isBamlType, useV3Rules),
            627 => Create_BamlType_TableCell(isBamlType, useV3Rules),
            628 => Create_BamlType_TableColumn(isBamlType, useV3Rules),
            629 => Create_BamlType_TableRow(isBamlType, useV3Rules),
            630 => Create_BamlType_TableRowGroup(isBamlType, useV3Rules),
            631 => Create_BamlType_TabletDevice(isBamlType, useV3Rules),
            632 => Create_BamlType_TemplateBindingExpression(isBamlType, useV3Rules),
            633 => Create_BamlType_TemplateBindingExpressionConverter(isBamlType, useV3Rules), // type converter
            634 => Create_BamlType_TemplateBindingExtension(isBamlType, useV3Rules),
            635 => Create_BamlType_TemplateBindingExtensionConverter(isBamlType, useV3Rules), // type converter
            636 => Create_BamlType_TemplateKey(isBamlType, useV3Rules),
            637 => Create_BamlType_TemplateKeyConverter(isBamlType, useV3Rules), // type converter
            638 => Create_BamlType_TextBlock(isBamlType, useV3Rules),
            639 => Create_BamlType_TextBox(isBamlType, useV3Rules),
            640 => Create_BamlType_TextBoxBase(isBamlType, useV3Rules),
            641 => Create_BamlType_TextComposition(isBamlType, useV3Rules),
            642 => Create_BamlType_TextCompositionManager(isBamlType, useV3Rules),
            643 => Create_BamlType_TextDecoration(isBamlType, useV3Rules),
            644 => Create_BamlType_TextDecorationCollection(isBamlType, useV3Rules),
            645 => Create_BamlType_TextDecorationCollectionConverter(isBamlType, useV3Rules), // type converter
            646 => Create_BamlType_TextEffect(isBamlType, useV3Rules),
            647 => Create_BamlType_TextEffectCollection(isBamlType, useV3Rules),
            648 => Create_BamlType_TextElement(isBamlType, useV3Rules),
            649 => Create_BamlType_TextSearch(isBamlType, useV3Rules),
            650 => Create_BamlType_ThemeDictionaryExtension(isBamlType, useV3Rules),
            651 => Create_BamlType_Thickness(isBamlType, useV3Rules),
            652 => Create_BamlType_ThicknessAnimation(isBamlType, useV3Rules),
            653 => Create_BamlType_ThicknessAnimationBase(isBamlType, useV3Rules),
            654 => Create_BamlType_ThicknessAnimationUsingKeyFrames(isBamlType, useV3Rules),
            655 => Create_BamlType_ThicknessConverter(isBamlType, useV3Rules), // type converter
            656 => Create_BamlType_ThicknessKeyFrame(isBamlType, useV3Rules),
            657 => Create_BamlType_ThicknessKeyFrameCollection(isBamlType, useV3Rules),
            658 => Create_BamlType_Thumb(isBamlType, useV3Rules),
            659 => Create_BamlType_TickBar(isBamlType, useV3Rules),
            660 => Create_BamlType_TiffBitmapDecoder(isBamlType, useV3Rules),
            661 => Create_BamlType_TiffBitmapEncoder(isBamlType, useV3Rules),
            662 => Create_BamlType_TileBrush(isBamlType, useV3Rules),
            663 => Create_BamlType_TimeSpan(isBamlType, useV3Rules),
            664 => Create_BamlType_TimeSpanConverter(isBamlType, useV3Rules), // type converter
            665 => Create_BamlType_Timeline(isBamlType, useV3Rules),
            666 => Create_BamlType_TimelineCollection(isBamlType, useV3Rules),
            667 => Create_BamlType_TimelineGroup(isBamlType, useV3Rules),
            668 => Create_BamlType_ToggleButton(isBamlType, useV3Rules),
            669 => Create_BamlType_ToolBar(isBamlType, useV3Rules),
            670 => Create_BamlType_ToolBarOverflowPanel(isBamlType, useV3Rules),
            671 => Create_BamlType_ToolBarPanel(isBamlType, useV3Rules),
            672 => Create_BamlType_ToolBarTray(isBamlType, useV3Rules),
            673 => Create_BamlType_ToolTip(isBamlType, useV3Rules),
            674 => Create_BamlType_ToolTipService(isBamlType, useV3Rules),
            675 => Create_BamlType_Track(isBamlType, useV3Rules),
            676 => Create_BamlType_Transform(isBamlType, useV3Rules),
            677 => Create_BamlType_Transform3D(isBamlType, useV3Rules),
            678 => Create_BamlType_Transform3DCollection(isBamlType, useV3Rules),
            679 => Create_BamlType_Transform3DGroup(isBamlType, useV3Rules),
            680 => Create_BamlType_TransformCollection(isBamlType, useV3Rules),
            681 => Create_BamlType_TransformConverter(isBamlType, useV3Rules), // type converter
            682 => Create_BamlType_TransformGroup(isBamlType, useV3Rules),
            683 => Create_BamlType_TransformedBitmap(isBamlType, useV3Rules),
            684 => Create_BamlType_TranslateTransform(isBamlType, useV3Rules),
            685 => Create_BamlType_TranslateTransform3D(isBamlType, useV3Rules),
            686 => Create_BamlType_TreeView(isBamlType, useV3Rules),
            687 => Create_BamlType_TreeViewItem(isBamlType, useV3Rules),
            688 => Create_BamlType_Trigger(isBamlType, useV3Rules),
            689 => Create_BamlType_TriggerAction(isBamlType, useV3Rules),
            690 => Create_BamlType_TriggerBase(isBamlType, useV3Rules),
            691 => Create_BamlType_TypeExtension(isBamlType, useV3Rules),
            692 => Create_BamlType_TypeTypeConverter(isBamlType, useV3Rules), // type converter
            693 => Create_BamlType_Typography(isBamlType, useV3Rules),
            694 => Create_BamlType_UIElement(isBamlType, useV3Rules),
            695 => Create_BamlType_UInt16(isBamlType, useV3Rules),
            696 => Create_BamlType_UInt16Converter(isBamlType, useV3Rules), // type converter
            697 => Create_BamlType_UInt32(isBamlType, useV3Rules),
            698 => Create_BamlType_UInt32Converter(isBamlType, useV3Rules), // type converter
            699 => Create_BamlType_UInt64(isBamlType, useV3Rules),
            700 => Create_BamlType_UInt64Converter(isBamlType, useV3Rules), // type converter
            701 => Create_BamlType_UShortIListConverter(isBamlType, useV3Rules), // type converter
            702 => Create_BamlType_Underline(isBamlType, useV3Rules),
            703 => Create_BamlType_UniformGrid(isBamlType, useV3Rules),
            704 => Create_BamlType_Uri(isBamlType, useV3Rules),
            705 => Create_BamlType_UriTypeConverter(isBamlType, useV3Rules), // type converter
            706 => Create_BamlType_UserControl(isBamlType, useV3Rules),
            707 => Create_BamlType_Validation(isBamlType, useV3Rules),
            708 => Create_BamlType_Vector(isBamlType, useV3Rules),
            709 => Create_BamlType_Vector3D(isBamlType, useV3Rules),
            710 => Create_BamlType_Vector3DAnimation(isBamlType, useV3Rules),
            711 => Create_BamlType_Vector3DAnimationBase(isBamlType, useV3Rules),
            712 => Create_BamlType_Vector3DAnimationUsingKeyFrames(isBamlType, useV3Rules),
            713 => Create_BamlType_Vector3DCollection(isBamlType, useV3Rules),
            714 => Create_BamlType_Vector3DCollectionConverter(isBamlType, useV3Rules), // type converter
            715 => Create_BamlType_Vector3DConverter(isBamlType, useV3Rules), // type converter
            716 => Create_BamlType_Vector3DKeyFrame(isBamlType, useV3Rules),
            717 => Create_BamlType_Vector3DKeyFrameCollection(isBamlType, useV3Rules),
            718 => Create_BamlType_VectorAnimation(isBamlType, useV3Rules),
            719 => Create_BamlType_VectorAnimationBase(isBamlType, useV3Rules),
            720 => Create_BamlType_VectorAnimationUsingKeyFrames(isBamlType, useV3Rules),
            721 => Create_BamlType_VectorCollection(isBamlType, useV3Rules),
            722 => Create_BamlType_VectorCollectionConverter(isBamlType, useV3Rules), // type converter
            723 => Create_BamlType_VectorConverter(isBamlType, useV3Rules), // type converter
            724 => Create_BamlType_VectorKeyFrame(isBamlType, useV3Rules),
            725 => Create_BamlType_VectorKeyFrameCollection(isBamlType, useV3Rules),
            726 => Create_BamlType_VideoDrawing(isBamlType, useV3Rules),
            727 => Create_BamlType_ViewBase(isBamlType, useV3Rules),
            728 => Create_BamlType_Viewbox(isBamlType, useV3Rules),
            729 => Create_BamlType_Viewport3D(isBamlType, useV3Rules),
            730 => Create_BamlType_Viewport3DVisual(isBamlType, useV3Rules),
            731 => Create_BamlType_VirtualizingPanel(isBamlType, useV3Rules),
            732 => Create_BamlType_VirtualizingStackPanel(isBamlType, useV3Rules),
            733 => Create_BamlType_Visual(isBamlType, useV3Rules),
            734 => Create_BamlType_Visual3D(isBamlType, useV3Rules),
            735 => Create_BamlType_VisualBrush(isBamlType, useV3Rules),
            736 => Create_BamlType_VisualTarget(isBamlType, useV3Rules),
            737 => Create_BamlType_WeakEventManager(isBamlType, useV3Rules),
            738 => Create_BamlType_WhitespaceSignificantCollectionAttribute(isBamlType, useV3Rules),
            739 => Create_BamlType_Window(isBamlType, useV3Rules),
            740 => Create_BamlType_WmpBitmapDecoder(isBamlType, useV3Rules),
            741 => Create_BamlType_WmpBitmapEncoder(isBamlType, useV3Rules),
            742 => Create_BamlType_WrapPanel(isBamlType, useV3Rules),
            743 => Create_BamlType_WriteableBitmap(isBamlType, useV3Rules),
            744 => Create_BamlType_XamlBrushSerializer(isBamlType, useV3Rules),
            745 => Create_BamlType_XamlInt32CollectionSerializer(isBamlType, useV3Rules),
            746 => Create_BamlType_XamlPathDataSerializer(isBamlType, useV3Rules),
            747 => Create_BamlType_XamlPoint3DCollectionSerializer(isBamlType, useV3Rules),
            748 => Create_BamlType_XamlPointCollectionSerializer(isBamlType, useV3Rules),
            749 => Create_BamlType_XamlReader(isBamlType, useV3Rules),
            750 => Create_BamlType_XamlStyleSerializer(isBamlType, useV3Rules),
            751 => Create_BamlType_XamlTemplateSerializer(isBamlType, useV3Rules),
            752 => Create_BamlType_XamlVector3DCollectionSerializer(isBamlType, useV3Rules),
            753 => Create_BamlType_XamlWriter(isBamlType, useV3Rules),
            754 => Create_BamlType_XmlDataProvider(isBamlType, useV3Rules),
            755 => Create_BamlType_XmlLangPropertyAttribute(isBamlType, useV3Rules),
            756 => Create_BamlType_XmlLanguage(isBamlType, useV3Rules),
            757 => Create_BamlType_XmlLanguageConverter(isBamlType, useV3Rules), // type converter
            758 => Create_BamlType_XmlNamespaceMapping(isBamlType, useV3Rules),
            759 => Create_BamlType_ZoomPercentageConverter(isBamlType, useV3Rules),
            _ => throw new InvalidOperationException("Invalid BAML number")
        };
    }

    private uint GetTypeNameHash(string typeName)
    {
        uint result = 0;
        for (var i = 0; i < 26 && i < typeName.Length; i++) result = 101 * result + typeName[i];
        return result;
    }

    // The Caller must still check if they received the correct type.
    protected WpfKnownType CreateKnownBamlType(string typeName, bool isBamlType, bool useV3Rules)
    {
        var hash = GetTypeNameHash(typeName);
        return hash switch
        {
            826391 => Create_BamlType_Pen(isBamlType, useV3Rules),
            848409 => Create_BamlType_Run(isBamlType, useV3Rules),
            878704 => Create_BamlType_Uri(isBamlType, useV3Rules),
            7210206 => Create_BamlType_Vector3DKeyFrameCollection(isBamlType, useV3Rules),
            8626695 => Create_BamlType_Typography(isBamlType, useV3Rules),
            10713943 => Create_BamlType_AxisAngleRotation3D(isBamlType, useV3Rules),
            17341202 => Create_BamlType_RectKeyFrameCollection(isBamlType, useV3Rules),
            19590438 => Create_BamlType_ItemsPanelTemplate(isBamlType, useV3Rules),
            21757238 => Create_BamlType_Quaternion(isBamlType, useV3Rules),
            27438720 => Create_BamlType_FigureLength(isBamlType, useV3Rules),
            35895921 => Create_BamlType_ComponentResourceKeyConverter(isBamlType, useV3Rules), // type converter
            44267921 => Create_BamlType_GridViewRowPresenter(isBamlType, useV3Rules),
            50494706 => Create_BamlType_CommandBindingCollection(isBamlType, useV3Rules),
            56425604 => Create_BamlType_SplinePoint3DKeyFrame(isBamlType, useV3Rules),
            69143185 => Create_BamlType_Bold(isBamlType, useV3Rules),
            69246004 => Create_BamlType_Byte(isBamlType, useV3Rules),
            70100982 => Create_BamlType_Char(isBamlType, useV3Rules),
            72192662 => Create_BamlType_MatrixCamera(isBamlType, useV3Rules),
            72224805 => Create_BamlType_Enum(isBamlType, useV3Rules),
            74282775 => Create_BamlType_RotateTransform(isBamlType, useV3Rules),
            74324990 => Create_BamlType_Grid(isBamlType, useV3Rules),
            74355593 => Create_BamlType_Guid(isBamlType, useV3Rules),
            79385192 => Create_BamlType_Line(isBamlType, useV3Rules),
            79385712 => Create_BamlType_List(isBamlType, useV3Rules),
            80374705 => Create_BamlType_Menu(isBamlType, useV3Rules),
            83424081 => Create_BamlType_Page(isBamlType, useV3Rules),
            83425397 => Create_BamlType_Path(isBamlType, useV3Rules),
            85525098 => Create_BamlType_Rect(isBamlType, useV3Rules),
            86598511 => Create_BamlType_Size(isBamlType, useV3Rules),
            86639180 => Create_BamlType_Visual(isBamlType, useV3Rules),
            86667402 => Create_BamlType_Span(isBamlType, useV3Rules),
            92454412 => Create_BamlType_ColorAnimationUsingKeyFrames(isBamlType, useV3Rules),
            95311897 => Create_BamlType_KeyboardDevice(isBamlType, useV3Rules),
            98196275 => Create_BamlType_DoubleConverter(isBamlType, useV3Rules), // type converter
            114848175 => Create_BamlType_XamlPoint3DCollectionSerializer(isBamlType, useV3Rules),
            116324695 => Create_BamlType_SByte(isBamlType, useV3Rules),
            117546261 => Create_BamlType_SplineVector3DKeyFrame(isBamlType, useV3Rules),
            129393695 => Create_BamlType_VectorAnimation(isBamlType, useV3Rules),
            133371900 => Create_BamlType_DoubleIListConverter(isBamlType, useV3Rules), // type converter
            133966438 => Create_BamlType_ScrollContentPresenter(isBamlType, useV3Rules),
            138822808 => Create_BamlType_UIElementCollection(isBamlType, useV3Rules),
            141025390 => Create_BamlType_CharKeyFrame(isBamlType, useV3Rules),
            149784707 => Create_BamlType_TextDecorationCollectionConverter(isBamlType, useV3Rules), // type converter
            150436622 => Create_BamlType_SplineRotation3DKeyFrame(isBamlType, useV3Rules),
            151882568 => Create_BamlType_ModelVisual3D(isBamlType, useV3Rules),
            153543503 => Create_BamlType_CollectionView(isBamlType, useV3Rules),
            155230905 => Create_BamlType_Shape(isBamlType, useV3Rules),
            157696880 => Create_BamlType_BrushConverter(isBamlType, useV3Rules), // type converter
            158646293 => Create_BamlType_TranslateTransform3D(isBamlType, useV3Rules),
            158796542 => Create_BamlType_TileBrush(isBamlType, useV3Rules),
            159112278 => Create_BamlType_DecimalAnimationBase(isBamlType, useV3Rules),
            160906176 => Create_BamlType_GroupItem(isBamlType, useV3Rules),
            162191870 => Create_BamlType_ThicknessKeyFrameCollection(isBamlType, useV3Rules),
            163112773 => Create_BamlType_WmpBitmapEncoder(isBamlType, useV3Rules),
            167522129 => Create_BamlType_EventManager(isBamlType, useV3Rules),
            167785563 => Create_BamlType_XamlInt32CollectionSerializer(isBamlType, useV3Rules),
            167838937 => Create_BamlType_Style(isBamlType, useV3Rules),
            172295577 => Create_BamlType_SeekStoryboard(isBamlType, useV3Rules),
            176201414 => Create_BamlType_BindingListCollectionView(isBamlType, useV3Rules),
            180014290 => Create_BamlType_ProgressBar(isBamlType, useV3Rules),
            185134902 => Create_BamlType_Int16Converter(isBamlType, useV3Rules), // type converter
            185603331 => Create_BamlType_WhitespaceSignificantCollectionAttribute(isBamlType, useV3Rules),
            188925504 => Create_BamlType_DiscreteInt64KeyFrame(isBamlType, useV3Rules),
            193712015 => Create_BamlType_ModifierKeysConverter(isBamlType, useV3Rules), // type converter
            208056328 => Create_BamlType_Int64AnimationBase(isBamlType, useV3Rules),
            220163992 => Create_BamlType_GeometryCollection(isBamlType, useV3Rules),
            230922235 => Create_BamlType_ThicknessAnimationBase(isBamlType, useV3Rules),
            236543168 => Create_BamlType_CultureInfo(isBamlType, useV3Rules),
            240474481 => Create_BamlType_MultiDataTrigger(isBamlType, useV3Rules),
            246620386 => Create_BamlType_HeaderedContentControl(isBamlType, useV3Rules),
            252088996 => Create_BamlType_Table(isBamlType, useV3Rules),
            253854091 => Create_BamlType_DoubleAnimation(isBamlType, useV3Rules),
            254218629 => Create_BamlType_DiscreteVector3DKeyFrame(isBamlType, useV3Rules),
            259495020 => Create_BamlType_Thumb(isBamlType, useV3Rules),
            260974524 => Create_BamlType_KeyGestureConverter(isBamlType, useV3Rules), // type converter
            262392462 => Create_BamlType_TextBox(isBamlType, useV3Rules),
            265347790 => Create_BamlType_OuterGlowBitmapEffect(isBamlType, useV3Rules),
            269593009 => Create_BamlType_Track(isBamlType, useV3Rules),
            278513255 => Create_BamlType_Vector3DAnimationUsingKeyFrames(isBamlType, useV3Rules),
            283659891 => Create_BamlType_PenLineJoin(isBamlType, useV3Rules),
            285954745 => Create_BamlType_TemplateKeyConverter(isBamlType, useV3Rules), // type converter
            291478073 => Create_BamlType_GifBitmapDecoder(isBamlType, useV3Rules),
            297191555 => Create_BamlType_LineSegment(isBamlType, useV3Rules),
            300220768 => Create_BamlType_CharAnimationUsingKeyFrames(isBamlType, useV3Rules),
            314824934 => Create_BamlType_Int32RectConverter(isBamlType, useV3Rules), // type converter
            324370636 => Create_BamlType_Thickness(isBamlType, useV3Rules),
            326446886 => Create_BamlType_DecimalAnimationUsingKeyFrames(isBamlType, useV3Rules),
            333511440 => Create_BamlType_PngBitmapDecoder(isBamlType, useV3Rules),
            337659401 => Create_BamlType_Point3DKeyFrame(isBamlType, useV3Rules),
            339474011 => Create_BamlType_Decimal(isBamlType, useV3Rules),
            339935827 => Create_BamlType_DiscreteByteKeyFrame(isBamlType, useV3Rules),
            340792718 => Create_BamlType_Int16Animation(isBamlType, useV3Rules),
            357673449 => Create_BamlType_RuntimeNamePropertyAttribute(isBamlType, useV3Rules),
            363476966 => Create_BamlType_UInt64Converter(isBamlType, useV3Rules), // type converter
            373217479 => Create_BamlType_TemplateBindingExpression(isBamlType, useV3Rules),
            374151590 => Create_BamlType_BindingBase(isBamlType, useV3Rules),
            374415758 => Create_BamlType_ToggleButton(isBamlType, useV3Rules),
            384741759 => Create_BamlType_RadialGradientBrush(isBamlType, useV3Rules),
            386930200 => Create_BamlType_EmissiveMaterial(isBamlType, useV3Rules),
            387234139 => Create_BamlType_Decorator(isBamlType, useV3Rules),
            390343400 => Create_BamlType_RichTextBox(isBamlType, useV3Rules),
            409173380 => Create_BamlType_Polyline(isBamlType, useV3Rules),
            409221055 => Create_BamlType_LinearThicknessKeyFrame(isBamlType, useV3Rules),
            411745576 => Create_BamlType_StatusBarItem(isBamlType, useV3Rules),
            412334313 => Create_BamlType_DocumentViewer(isBamlType, useV3Rules),
            414460394 => Create_BamlType_MultiBinding(isBamlType, useV3Rules),
            425410901 => Create_BamlType_PresentationSource(isBamlType, useV3Rules),
            431709905 => Create_BamlType_RowDefinitionCollection(isBamlType, useV3Rules),
            433371184 => Create_BamlType_MeshGeometry3D(isBamlType, useV3Rules),
            435869667 => Create_BamlType_ContextMenuService(isBamlType, useV3Rules),
            461968488 => Create_BamlType_RenderTargetBitmap(isBamlType, useV3Rules),
            465416194 => Create_BamlType_AdornedElementPlaceholder(isBamlType, useV3Rules),
            473143590 => Create_BamlType_BitmapEffect(isBamlType, useV3Rules),
            481300314 => Create_BamlType_Int64AnimationUsingKeyFrames(isBamlType, useV3Rules),
            490900943 => Create_BamlType_IAddChildInternal(isBamlType, useV3Rules),
            492584280 => Create_BamlType_MouseGestureConverter(isBamlType, useV3Rules), // type converter
            501987435 => Create_BamlType_Rotation3DAnimation(isBamlType, useV3Rules),
            504184511 => Create_BamlType_ToolBarPanel(isBamlType, useV3Rules),
            507138120 => Create_BamlType_BooleanConverter(isBamlType, useV3Rules), // type converter
            509621479 => Create_BamlType_Double(isBamlType, useV3Rules),
            511076833 => Create_BamlType_Localization(isBamlType, useV3Rules),
            511132298 => Create_BamlType_DynamicResourceExtension(isBamlType, useV3Rules),
            522405838 => Create_BamlType_UShortIListConverter(isBamlType, useV3Rules), // type converter
            525600274 => Create_BamlType_TemplateBindingExtensionConverter(isBamlType, useV3Rules), // type converter
            532150459 => Create_BamlType_DateTimeConverter2(isBamlType, useV3Rules), // type converter
            554920085 => Create_BamlType_FontFamily(isBamlType, useV3Rules),
            563168829 => Create_BamlType_Rect3D(isBamlType, useV3Rules),
            566074239 => Create_BamlType_Expander(isBamlType, useV3Rules),
            568845828 => Create_BamlType_ScrollBarVisibility(isBamlType, useV3Rules),
            571143672 => Create_BamlType_GridViewRowPresenterBase(isBamlType, useV3Rules),
            577530966 => Create_BamlType_DataTrigger(isBamlType, useV3Rules),
            582823334 => Create_BamlType_UniformGrid(isBamlType, useV3Rules),
            585590105 => Create_BamlType_CombinedGeometry(isBamlType, useV3Rules),
            602421868 => Create_BamlType_MouseBinding(isBamlType, useV3Rules),
            603960058 => Create_BamlType_ColorAnimationBase(isBamlType, useV3Rules),
            614788594 => Create_BamlType_ContextMenu(isBamlType, useV3Rules),
            615309592 => Create_BamlType_UIElement(isBamlType, useV3Rules),
            615357807 => Create_BamlType_VectorAnimationUsingKeyFrames(isBamlType, useV3Rules),
            615898683 => Create_BamlType_TypeExtension(isBamlType, useV3Rules),
            620560167 => Create_BamlType_GeneralTransformGroup(isBamlType, useV3Rules),
            620850810 => Create_BamlType_SizeAnimationBase(isBamlType, useV3Rules),
            623567164 => Create_BamlType_PageContent(isBamlType, useV3Rules),
            627070138 => Create_BamlType_SplineColorKeyFrame(isBamlType, useV3Rules),
            640587303 => Create_BamlType_RoutingStrategy(isBamlType, useV3Rules),
            646994170 => Create_BamlType_LinearVectorKeyFrame(isBamlType, useV3Rules),
            649244994 => Create_BamlType_CommandBinding(isBamlType, useV3Rules),
            655979150 => Create_BamlType_SpecularMaterial(isBamlType, useV3Rules),
            664895538 => Create_BamlType_TriggerAction(isBamlType, useV3Rules),
            665996286 => Create_BamlType_QuaternionConverter(isBamlType, useV3Rules), // type converter
            672969529 => Create_BamlType_CornerRadiusConverter(isBamlType, useV3Rules), // type converter
            685428999 => Create_BamlType_PixelFormat(isBamlType, useV3Rules),
            686620977 => Create_BamlType_XamlStyleSerializer(isBamlType, useV3Rules),
            686841832 => Create_BamlType_GeometryConverter(isBamlType, useV3Rules), // type converter
            687971593 => Create_BamlType_JpegBitmapDecoder(isBamlType, useV3Rules),
            698201008 => Create_BamlType_GridLength(isBamlType, useV3Rules),
            712702706 => Create_BamlType_DocumentReference(isBamlType, useV3Rules),
            713325256 => Create_BamlType_FrameworkElementFactory(isBamlType, useV3Rules),
            725957013 => Create_BamlType_Int32AnimationUsingKeyFrames(isBamlType, useV3Rules),
            727501438 => Create_BamlType_JournalOwnership(isBamlType, useV3Rules),
            734249444 => Create_BamlType_BevelBitmapEffect(isBamlType, useV3Rules),
            741421013 => Create_BamlType_DiscreteCharKeyFrame(isBamlType, useV3Rules),
            748275923 => Create_BamlType_UInt16Converter(isBamlType, useV3Rules), // type converter
            749660283 => Create_BamlType_InlineCollection(isBamlType, useV3Rules),
            758538788 => Create_BamlType_ICommand(isBamlType, useV3Rules),
            779609571 => Create_BamlType_ScaleTransform3D(isBamlType, useV3Rules),
            782411712 => Create_BamlType_FrameworkPropertyMetadata(isBamlType, useV3Rules),
            784038997 => Create_BamlType_TextDecoration(isBamlType, useV3Rules),
            784826098 => Create_BamlType_Underline(isBamlType, useV3Rules),
            787776053 => Create_BamlType_IStyleConnector(isBamlType, useV3Rules),
            807830300 => Create_BamlType_DefinitionBase(isBamlType, useV3Rules),
            821654102 => Create_BamlType_QuaternionAnimation(isBamlType, useV3Rules),
            832085183 => Create_BamlType_NullableBoolConverter(isBamlType, useV3Rules), // type converter
            840953286 => Create_BamlType_PointKeyFrameCollection(isBamlType, useV3Rules),
            861523813 => Create_BamlType_PriorityBindingExpression(isBamlType, useV3Rules),
            863295067 => Create_BamlType_ColorConverter(isBamlType, useV3Rules), // type converter
            864192108 => Create_BamlType_ThicknessConverter(isBamlType, useV3Rules), // type converter
            874593556 => Create_BamlType_ClockController(isBamlType, useV3Rules),
            874609234 => Create_BamlType_DoubleAnimationBase(isBamlType, useV3Rules),
            880110784 => Create_BamlType_ExpressionConverter(isBamlType, useV3Rules), // type converter
            896504879 => Create_BamlType_DoubleCollection(isBamlType, useV3Rules),
            897586265 => Create_BamlType_SplineRectKeyFrame(isBamlType, useV3Rules),
            897706848 => Create_BamlType_TextBlock(isBamlType, useV3Rules),
            905080928 => Create_BamlType_FixedDocumentSequence(isBamlType, useV3Rules),
            906240700 => Create_BamlType_UserControl(isBamlType, useV3Rules),
            912040738 => Create_BamlType_TextEffectCollection(isBamlType, useV3Rules),
            916823320 => Create_BamlType_InputDevice(isBamlType, useV3Rules),
            921174220 => Create_BamlType_TriggerCollection(isBamlType, useV3Rules),
            922642898 => Create_BamlType_PointLight(isBamlType, useV3Rules),
            926965831 => Create_BamlType_InputScopeName(isBamlType, useV3Rules),
            936485592 => Create_BamlType_FrameworkRichTextComposition(isBamlType, useV3Rules),
            937814480 => Create_BamlType_StrokeCollectionConverter(isBamlType, useV3Rules), // type converter
            937862401 => Create_BamlType_GlyphTypeface(isBamlType, useV3Rules),
            948576441 => Create_BamlType_ArcSegment(isBamlType, useV3Rules),
            949941650 => Create_BamlType_PropertyPath(isBamlType, useV3Rules),
            959679175 => Create_BamlType_XamlPathDataSerializer(isBamlType, useV3Rules),
            961185762 => Create_BamlType_Border(isBamlType, useV3Rules),
            967604372 => Create_BamlType_FormatConvertedBitmap(isBamlType, useV3Rules),
            977040319 => Create_BamlType_Validation(isBamlType, useV3Rules),
            991727131 => Create_BamlType_MouseActionConverter(isBamlType, useV3Rules), // type converter
            996200203 => Create_BamlType_AnimationTimeline(isBamlType, useV3Rules),
            997254168 => Create_BamlType_Geometry(isBamlType, useV3Rules),
            997998281 => Create_BamlType_ComboBox(isBamlType, useV3Rules),
            1016377725 => Create_BamlType_InputMethod(isBamlType, useV3Rules),
            1018952883 => Create_BamlType_ColorAnimation(isBamlType, useV3Rules),
            1019262156 => Create_BamlType_PathSegmentCollection(isBamlType, useV3Rules),
            1019849924 => Create_BamlType_ThicknessAnimation(isBamlType, useV3Rules),
            1020537735 => Create_BamlType_Material(isBamlType, useV3Rules),
            1021162590 => Create_BamlType_Vector3DConverter(isBamlType, useV3Rules), // type converter
            1029614653 => Create_BamlType_Point3DCollectionConverter(isBamlType, useV3Rules), // type converter
            1042012617 => Create_BamlType_Rectangle(isBamlType, useV3Rules),
            1043347506 => Create_BamlType_BorderGapMaskConverter(isBamlType, useV3Rules),
            1049460504 => Create_BamlType_XmlNamespaceMappingCollection(isBamlType, useV3Rules),
            1054011130 => Create_BamlType_ThemeDictionaryExtension(isBamlType, useV3Rules),
            1056330559 => Create_BamlType_GifBitmapEncoder(isBamlType, useV3Rules),
            1060097603 => Create_BamlType_ColumnDefinitionCollection(isBamlType, useV3Rules),
            1067429912 => Create_BamlType_ObjectDataProvider(isBamlType, useV3Rules),
            1069777608 => Create_BamlType_MouseGesture(isBamlType, useV3Rules),
            1082938778 => Create_BamlType_TableColumn(isBamlType, useV3Rules),
            1083837605 => Create_BamlType_KeyboardNavigation(isBamlType, useV3Rules),
            1083922042 => Create_BamlType_PageFunctionBase(isBamlType, useV3Rules),
            1085414201 => Create_BamlType_LateBoundBitmapDecoder(isBamlType, useV3Rules),
            1094052145 => Create_BamlType_RectAnimationBase(isBamlType, useV3Rules),
            1098363926 => Create_BamlType_PngBitmapEncoder(isBamlType, useV3Rules),
            1104645377 => Create_BamlType_ContentElement(isBamlType, useV3Rules),
            1107478903 => Create_BamlType_DecimalConverter(isBamlType, useV3Rules), // type converter
            1117366565 => Create_BamlType_PointAnimationUsingPath(isBamlType, useV3Rules),
            1130648825 => Create_BamlType_SplineInt16KeyFrame(isBamlType, useV3Rules),
            1150413556 => Create_BamlType_WriteableBitmap(isBamlType, useV3Rules),
            1158811630 => Create_BamlType_ListViewItem(isBamlType, useV3Rules),
            1159768689 => Create_BamlType_LinearRectKeyFrame(isBamlType, useV3Rules),
            1176820406 => Create_BamlType_Vector3DAnimation(isBamlType, useV3Rules),
            1178626248 => Create_BamlType_InlineUIContainer(isBamlType, useV3Rules),
            1183725611 => Create_BamlType_ContainerVisual(isBamlType, useV3Rules),
            1184273902 => Create_BamlType_MediaElement(isBamlType, useV3Rules),
            1186185889 => Create_BamlType_MarkupExtension(isBamlType, useV3Rules),
            1209646082 => Create_BamlType_TranslateTransform(isBamlType, useV3Rules),
            1210722572 => Create_BamlType_BaseIListConverter(isBamlType, useV3Rules), // type converter
            1210906771 => Create_BamlType_VectorCollection(isBamlType, useV3Rules),
            1221854500 => Create_BamlType_FontStyleConverter(isBamlType, useV3Rules), // type converter
            1227117227 => Create_BamlType_FontWeightConverter(isBamlType, useV3Rules), // type converter
            1239296217 => Create_BamlType_TextComposition(isBamlType, useV3Rules),
            1253725583 => Create_BamlType_BulletDecorator(isBamlType, useV3Rules),
            1263136719 => Create_BamlType_DecimalAnimation(isBamlType, useV3Rules),
            1263268373 => Create_BamlType_Model3DGroup(isBamlType, useV3Rules),
            1283950600 => Create_BamlType_ResizeGrip(isBamlType, useV3Rules),
            1285079965 => Create_BamlType_DashStyle(isBamlType, useV3Rules),
            1285743637 => Create_BamlType_StreamGeometryContext(isBamlType, useV3Rules),
            1291553535 => Create_BamlType_SplineInt32KeyFrame(isBamlType, useV3Rules),
            1305993458 => Create_BamlType_TextEffect(isBamlType, useV3Rules),
            1318104087 => Create_BamlType_BooleanAnimationBase(isBamlType, useV3Rules),
            1318159567 => Create_BamlType_ImageDrawing(isBamlType, useV3Rules),
            1337691186 => Create_BamlType_LinearColorKeyFrame(isBamlType, useV3Rules),
            1338939476 => Create_BamlType_TemplateBindingExtension(isBamlType, useV3Rules),
            1339394931 => Create_BamlType_ToolBar(isBamlType, useV3Rules),
            1339579355 => Create_BamlType_ToolTip(isBamlType, useV3Rules),
            1347486791 => Create_BamlType_ColorKeyFrame(isBamlType, useV3Rules),
            1359074139 => Create_BamlType_Viewport3DVisual(isBamlType, useV3Rules),
            1366171760 => Create_BamlType_ImageMetadata(isBamlType, useV3Rules),
            1369509399 => Create_BamlType_DialogResultConverter(isBamlType, useV3Rules), // type converter
            1370978769 => Create_BamlType_ClockGroup(isBamlType, useV3Rules),
            1373930089 => Create_BamlType_XamlReader(isBamlType, useV3Rules),
            1392278866 => Create_BamlType_Size3DConverter(isBamlType, useV3Rules), // type converter
            1395061043 => Create_BamlType_TreeView(isBamlType, useV3Rules),
            1399972982 => Create_BamlType_SingleKeyFrameCollection(isBamlType, useV3Rules),
            1407254931 => Create_BamlType_Inline(isBamlType, useV3Rules),
            1411264711 => Create_BamlType_PointAnimationUsingKeyFrames(isBamlType, useV3Rules),
            1412280093 => Create_BamlType_GridSplitter(isBamlType, useV3Rules),
            1412505639 => Create_BamlType_CollectionContainer(isBamlType, useV3Rules),
            1412591399 => Create_BamlType_ToolBarTray(isBamlType, useV3Rules),
            1419366049 => Create_BamlType_Camera(isBamlType, useV3Rules),
            1420568068 => Create_BamlType_Canvas(isBamlType, useV3Rules),
            1423253394 => Create_BamlType_ResourceDictionary(isBamlType, useV3Rules),
            1423763428 => Create_BamlType_Point3DAnimationBase(isBamlType, useV3Rules),
            1433323584 => Create_BamlType_TextAlignment(isBamlType, useV3Rules),
            1441084717 => Create_BamlType_GridView(isBamlType, useV3Rules),
            1451810926 => Create_BamlType_ParserContext(isBamlType, useV3Rules),
            1451899428 => Create_BamlType_QuaternionAnimationUsingKeyFrames(isBamlType, useV3Rules),
            1452824079 => Create_BamlType_JpegBitmapEncoder(isBamlType, useV3Rules),
            1453546252 => Create_BamlType_TickBar(isBamlType, useV3Rules),
            1463715626 => Create_BamlType_DependencyPropertyConverter(isBamlType, useV3Rules), // type converter
            1483217979 => Create_BamlType_XamlVector3DCollectionSerializer(isBamlType, useV3Rules),
            1497057972 => Create_BamlType_BlockUIContainer(isBamlType, useV3Rules),
            1503494182 => Create_BamlType_Paragraph(isBamlType, useV3Rules),
            1503988241 => Create_BamlType_Storyboard(isBamlType, useV3Rules),
            1505495632 => Create_BamlType_Freezable(isBamlType, useV3Rules),
            1505896427 => Create_BamlType_FlowDocument(isBamlType, useV3Rules),
            1514216138 => Create_BamlType_PropertyPathConverter(isBamlType, useV3Rules), // type converter
            1518131472 => Create_BamlType_GeometryDrawing(isBamlType, useV3Rules),
            1525454651 => Create_BamlType_ZoomPercentageConverter(isBamlType, useV3Rules),
            1528777786 => Create_BamlType_LengthConverter(isBamlType, useV3Rules), // type converter
            1534031197 => Create_BamlType_MatrixTransform(isBamlType, useV3Rules),
            1551028176 => Create_BamlType_DocumentViewerBase(isBamlType, useV3Rules),
            1553353434 => Create_BamlType_GuidelineSet(isBamlType, useV3Rules),
            1563195901 => Create_BamlType_HierarchicalDataTemplate(isBamlType, useV3Rules),
            1566189877 => Create_BamlType_CornerRadius(isBamlType, useV3Rules),
            1566963134 => Create_BamlType_SplineSizeKeyFrame(isBamlType, useV3Rules),
            1587772992 => Create_BamlType_Button(isBamlType, useV3Rules),
            1587863541 => Create_BamlType_JournalEntryListConverter(isBamlType, useV3Rules),
            1588658228 => Create_BamlType_DiscretePoint3DKeyFrame(isBamlType, useV3Rules),
            1596615863 => Create_BamlType_TextElement(isBamlType, useV3Rules),
            1599263472 => Create_BamlType_KeyTimeConverter(isBamlType, useV3Rules), // type converter
            1610838933 => Create_BamlType_MediaPlayer(isBamlType, useV3Rules),
            1630772625 => Create_BamlType_FixedPage(isBamlType, useV3Rules),
            1636299558 => Create_BamlType_BeginStoryboard(isBamlType, useV3Rules),
            1636350275 => Create_BamlType_VectorKeyFrame(isBamlType, useV3Rules),
            1638466145 => Create_BamlType_JournalEntry(isBamlType, useV3Rules),
            1641446656 => Create_BamlType_AffineTransform3D(isBamlType, useV3Rules),
            1648168330 => Create_BamlType_SpotLight(isBamlType, useV3Rules),
            1648736402 => Create_BamlType_DiscreteVectorKeyFrame(isBamlType, useV3Rules),
            1649262223 => Create_BamlType_Condition(isBamlType, useV3Rules),
            1661775612 => Create_BamlType_TransformConverter(isBamlType, useV3Rules), // type converter
            1665515158 => Create_BamlType_Animatable(isBamlType, useV3Rules),
            1667234335 => Create_BamlType_Glyphs(isBamlType, useV3Rules),
            1669447028 => Create_BamlType_ByteConverter(isBamlType, useV3Rules), // type converter
            1673388557 => Create_BamlType_DiscreteQuaternionKeyFrame(isBamlType, useV3Rules),
            1676692392 => Create_BamlType_GradientStopCollection(isBamlType, useV3Rules),
            1682538720 => Create_BamlType_MediaClock(isBamlType, useV3Rules),
            1683116109 => Create_BamlType_QuaternionRotation3D(isBamlType, useV3Rules),
            1684223221 => Create_BamlType_Rotation3DAnimationUsingKeyFrames(isBamlType, useV3Rules),
            1689931813 => Create_BamlType_Int16AnimationBase(isBamlType, useV3Rules),
            1698047614 => Create_BamlType_KeyboardNavigationMode(isBamlType, useV3Rules),
            1700491611 => Create_BamlType_CompositionTarget(isBamlType, useV3Rules),
            1709260677 => Create_BamlType_Section(isBamlType, useV3Rules),
            1714171663 => Create_BamlType_FrameworkPropertyMetadataOptions(isBamlType, useV3Rules),
            1720156579 => Create_BamlType_TriggerBase(isBamlType, useV3Rules),
            1726725401 => Create_BamlType_Separator(isBamlType, useV3Rules),
            1727243753 => Create_BamlType_XmlLanguage(isBamlType, useV3Rules),
            1730845471 => Create_BamlType_NameScope(isBamlType, useV3Rules),
            1737370437 => Create_BamlType_MouseDevice(isBamlType, useV3Rules),
            1741197127 => Create_BamlType_NullableConverter(isBamlType, useV3Rules), // type converter
            1749703332 => Create_BamlType_Point3DAnimationUsingKeyFrames(isBamlType, useV3Rules),
            1754018176 => Create_BamlType_LineGeometry(isBamlType, useV3Rules),
            1774798759 => Create_BamlType_Transform3DCollection(isBamlType, useV3Rules),
            1784618733 => Create_BamlType_PathGeometry(isBamlType, useV3Rules),
            1792077897 => Create_BamlType_StaticResourceExtension(isBamlType, useV3Rules),
            1798811252 => Create_BamlType_Int32Collection(isBamlType, useV3Rules),
            1799179879 => Create_BamlType_FrameworkContentElement(isBamlType, useV3Rules),
            1810393776 => Create_BamlType_XmlLangPropertyAttribute(isBamlType, useV3Rules),
            1811071644 => Create_BamlType_PageContentCollection(isBamlType, useV3Rules),
            1811729200 => Create_BamlType_BooleanKeyFrame(isBamlType, useV3Rules),
            1813359201 => Create_BamlType_Rect3DConverter(isBamlType, useV3Rules), // type converter
            1815264388 => Create_BamlType_ThicknessKeyFrame(isBamlType, useV3Rules),
            1817616839 => Create_BamlType_RadioButton(isBamlType, useV3Rules),
            1825104844 => Create_BamlType_ByteAnimation(isBamlType, useV3Rules),
            1829145558 => Create_BamlType_LinearSizeKeyFrame(isBamlType, useV3Rules),
            1838328148 => Create_BamlType_TextCompositionManager(isBamlType, useV3Rules),
            1838910454 => Create_BamlType_LinearDoubleKeyFrame(isBamlType, useV3Rules),
            1841269873 => Create_BamlType_LinearInt16KeyFrame(isBamlType, useV3Rules),
            1844348898 => Create_BamlType_RotateTransform3D(isBamlType, useV3Rules),
            1847171633 => Create_BamlType_RoutedEvent(isBamlType, useV3Rules),
            1847800773 => Create_BamlType_RepeatBehaviorConverter(isBamlType, useV3Rules), // type converter
            1851065478 => Create_BamlType_Int16KeyFrame(isBamlType, useV3Rules),
            1857902570 => Create_BamlType_DiscreteColorKeyFrame(isBamlType, useV3Rules),
            1867638374 => Create_BamlType_LinearDecimalKeyFrame(isBamlType, useV3Rules),
            1872596098 => Create_BamlType_GroupBox(isBamlType, useV3Rules),
            1886012771 => Create_BamlType_SByteConverter(isBamlType, useV3Rules), // type converter
            1888712354 => Create_BamlType_SplineVectorKeyFrame(isBamlType, useV3Rules),
            1894131576 => Create_BamlType_ToolTipService(isBamlType, useV3Rules),
            1899232249 => Create_BamlType_DockPanel(isBamlType, useV3Rules),
            1899479598 => Create_BamlType_GeneralTransformCollection(isBamlType, useV3Rules),
            1908047602 => Create_BamlType_InputScope(isBamlType, useV3Rules),
            1908918452 => Create_BamlType_Int32CollectionConverter(isBamlType, useV3Rules), // type converter
            1912422369 => Create_BamlType_LineBreak(isBamlType, useV3Rules),
            1921765486 => Create_BamlType_HostVisual(isBamlType, useV3Rules),
            1930264739 => Create_BamlType_ObjectAnimationUsingKeyFrames(isBamlType, useV3Rules),
            1941591540 => Create_BamlType_ListBoxItem(isBamlType, useV3Rules),
            1949943781 => Create_BamlType_Point3DConverter(isBamlType, useV3Rules), // type converter
            1950874384 => Create_BamlType_Expression(isBamlType, useV3Rules),
            1952565839 => Create_BamlType_BitmapDecoder(isBamlType, useV3Rules),
            1961606018 => Create_BamlType_SingleAnimationUsingKeyFrames(isBamlType, useV3Rules),
            1972001235 => Create_BamlType_PathFigureCollection(isBamlType, useV3Rules),
            1974320711 => Create_BamlType_Rotation3D(isBamlType, useV3Rules),
            1977826323 => Create_BamlType_InputScopeNameConverter(isBamlType, useV3Rules), // type converter
            1978946399 => Create_BamlType_PauseStoryboard(isBamlType, useV3Rules),
            1981708784 => Create_BamlType_MatrixAnimationBase(isBamlType, useV3Rules),
            1982598063 => Create_BamlType_Adorner(isBamlType, useV3Rules),
            1983189101 => Create_BamlType_QuaternionAnimationBase(isBamlType, useV3Rules),
            1987454919 => Create_BamlType_SplineThicknessKeyFrame(isBamlType, useV3Rules),
            1992540733 => Create_BamlType_Stretch(isBamlType, useV3Rules),
            2001481592 => Create_BamlType_Window(isBamlType, useV3Rules),
            2002174583 => Create_BamlType_LinearInt32KeyFrame(isBamlType, useV3Rules),
            2009851621 => Create_BamlType_MatrixKeyFrame(isBamlType, useV3Rules),
            2011970188 => Create_BamlType_Int32KeyFrame(isBamlType, useV3Rules),
            2012322180 => Create_BamlType_PasswordBox(isBamlType, useV3Rules),
            2020314122 => Create_BamlType_Italic(isBamlType, useV3Rules),
            2020350540 => Create_BamlType_GeometryModel3D(isBamlType, useV3Rules),
            2021668905 => Create_BamlType_PointLightBase(isBamlType, useV3Rules),
            2022237748 => Create_BamlType_DiscreteMatrixKeyFrame(isBamlType, useV3Rules),
            2026683522 => Create_BamlType_TransformedBitmap(isBamlType, useV3Rules),
            2042108315 => Create_BamlType_ColumnDefinition(isBamlType, useV3Rules),
            2043908275 => Create_BamlType_PenLineCap(isBamlType, useV3Rules),
            2045195350 => Create_BamlType_StickyNoteControl(isBamlType, useV3Rules),
            2057591265 => Create_BamlType_ColorConvertedBitmapExtension(isBamlType, useV3Rules),
            2082963390 => Create_BamlType_CharKeyFrameCollection(isBamlType, useV3Rules),
            2086386488 => Create_BamlType_MatrixTransform3D(isBamlType, useV3Rules),
            2090698417 => Create_BamlType_ResourceKey(isBamlType, useV3Rules),
            2090772835 => Create_BamlType_CharIListConverter(isBamlType, useV3Rules), // type converter
            2095403106 => Create_BamlType_RectKeyFrame(isBamlType, useV3Rules),
            2105601597 => Create_BamlType_Point3DAnimation(isBamlType, useV3Rules),
            2116926181 => Create_BamlType_ListBox(isBamlType, useV3Rules),
            2118568062 => Create_BamlType_NumberSubstitution(isBamlType, useV3Rules),
            2134177976 => Create_BamlType_DrawingBrush(isBamlType, useV3Rules),
            2145171279 => Create_BamlType_InputLanguageManager(isBamlType, useV3Rules),
            2147133521 => Create_BamlType_RepeatBehavior(isBamlType, useV3Rules),
            2175789292 => Create_BamlType_Trigger(isBamlType, useV3Rules),
            2181752774 => Create_BamlType_Hyperlink(isBamlType, useV3Rules),
            2187607252 => Create_BamlType_ContentControl(isBamlType, useV3Rules),
            2194377413 => Create_BamlType_TimeSpan(isBamlType, useV3Rules),
            2203399086 => Create_BamlType_SetterBase(isBamlType, useV3Rules),
            2213541446 => Create_BamlType_FrameworkTemplate(isBamlType, useV3Rules),
            2220064835 => Create_BamlType_Timeline(isBamlType, useV3Rules),
            2224116138 => Create_BamlType_InputScopeConverter(isBamlType, useV3Rules), // type converter
            2233723591 => Create_BamlType_DoubleKeyFrameCollection(isBamlType, useV3Rules),
            2239188145 => Create_BamlType_ControlTemplate(isBamlType, useV3Rules),
            2242193787 => Create_BamlType_StringKeyFrameCollection(isBamlType, useV3Rules),
            2242877643 => Create_BamlType_GestureRecognizer(isBamlType, useV3Rules),
            2245298560 => Create_BamlType_KeyBinding(isBamlType, useV3Rules),
            2247557147 => Create_BamlType_ContentPresenter(isBamlType, useV3Rules),
            2270334750 => Create_BamlType_XmlDataProvider(isBamlType, useV3Rules),
            2275985883 => Create_BamlType_SizeConverter(isBamlType, useV3Rules), // type converter
            2283191896 => Create_BamlType_TableRow(isBamlType, useV3Rules),
            2286541048 => Create_BamlType_Boolean(isBamlType, useV3Rules),
            2291279447 => Create_BamlType_ItemsControl(isBamlType, useV3Rules),
            2293688015 => Create_BamlType_PolyLineSegment(isBamlType, useV3Rules),
            2303212540 => Create_BamlType_Transform3DGroup(isBamlType, useV3Rules),
            2305986747 => Create_BamlType_IComponentConnector(isBamlType, useV3Rules),
            2309433103 => Create_BamlType_TextSearch(isBamlType, useV3Rules),
            2316123992 => Create_BamlType_DrawingCollection(isBamlType, useV3Rules),
            2325564233 => Create_BamlType_DrawingContext(isBamlType, useV3Rules),
            2338158216 => Create_BamlType_JournalEntryUnifiedViewConverter(isBamlType, useV3Rules),
            2341092446 => Create_BamlType_BitmapMetadata(isBamlType, useV3Rules),
            2357823000 => Create_BamlType_MenuBase(isBamlType, useV3Rules),
            2357963071 => Create_BamlType_ListCollectionView(isBamlType, useV3Rules),
            2359651825 => Create_BamlType_Point3D(isBamlType, useV3Rules),
            2359651926 => Create_BamlType_Point4D(isBamlType, useV3Rules),
            2361481257 => Create_BamlType_DiscreteInt16KeyFrame(isBamlType, useV3Rules),
            2361798307 => Create_BamlType_Int32AnimationBase(isBamlType, useV3Rules),
            2364198568 => Create_BamlType_Matrix3D(isBamlType, useV3Rules),
            2365227520 => Create_BamlType_MenuItem(isBamlType, useV3Rules),
            2366255821 => Create_BamlType_Vector3DAnimationBase(isBamlType, useV3Rules),
            2368443675 => Create_BamlType_DecimalKeyFrameCollection(isBamlType, useV3Rules),
            2371777274 => Create_BamlType_InkPresenter(isBamlType, useV3Rules),
            2372223669 => Create_BamlType_Int64KeyFrameCollection(isBamlType, useV3Rules),
            2375952462 => Create_BamlType_CursorConverter(isBamlType, useV3Rules), // type converter
            2382404033 => Create_BamlType_RectangleGeometry(isBamlType, useV3Rules),
            2384031129 => Create_BamlType_RowDefinition(isBamlType, useV3Rules),
            2387462803 => Create_BamlType_StringKeyFrame(isBamlType, useV3Rules),
            2395439922 => Create_BamlType_Rotation3DAnimationBase(isBamlType, useV3Rules),
            2397363533 => Create_BamlType_DiffuseMaterial(isBamlType, useV3Rules),
            2399848930 => Create_BamlType_DiscreteStringKeyFrame(isBamlType, useV3Rules),
            2401541526 => Create_BamlType_ViewBase(isBamlType, useV3Rules),
            2405666083 => Create_BamlType_AnchoredBlock(isBamlType, useV3Rules),
            2414694242 => Create_BamlType_ProjectionCamera(isBamlType, useV3Rules),
            2419799105 => Create_BamlType_EventSetter(isBamlType, useV3Rules),
            2431400980 => Create_BamlType_ContentWrapperAttribute(isBamlType, useV3Rules),
            2431643699 => Create_BamlType_SizeAnimation(isBamlType, useV3Rules),
            2439005345 => Create_BamlType_SizeAnimationUsingKeyFrames(isBamlType, useV3Rules),
            2464017094 => Create_BamlType_FontSizeConverter(isBamlType, useV3Rules), // type converter
            2480012208 => Create_BamlType_BooleanToVisibilityConverter(isBamlType, useV3Rules),
            2495537998 => Create_BamlType_Ellipse(isBamlType, useV3Rules),
            2496400610 => Create_BamlType_DataTemplate(isBamlType, useV3Rules),
            2500030087 => Create_BamlType_OrthographicCamera(isBamlType, useV3Rules),
            2500854951 => Create_BamlType_Setter(isBamlType, useV3Rules),
            2507216059 => Create_BamlType_Geometry3D(isBamlType, useV3Rules),
            2510108609 => Create_BamlType_Point3DKeyFrameCollection(isBamlType, useV3Rules),
            2510136870 => Create_BamlType_DoubleAnimationUsingPath(isBamlType, useV3Rules),
            2518729620 => Create_BamlType_KeySpline(isBamlType, useV3Rules),
            2522385967 => Create_BamlType_DiscreteInt32KeyFrame(isBamlType, useV3Rules),
            2523498610 => Create_BamlType_UriTypeConverter(isBamlType, useV3Rules), // type converter
            2526122409 => Create_BamlType_KeyConverter(isBamlType, useV3Rules), // type converter
            2537793262 => Create_BamlType_BitmapSource(isBamlType, useV3Rules),
            2540000939 => Create_BamlType_VectorKeyFrameCollection(isBamlType, useV3Rules),
            2546467590 => Create_BamlType_AdornerDecorator(isBamlType, useV3Rules),
            2549694123 => Create_BamlType_GridViewColumn(isBamlType, useV3Rules),
            2563020253 => Create_BamlType_GuidConverter(isBamlType, useV3Rules), // type converter
            2563899293 => Create_BamlType_StaticExtension(isBamlType, useV3Rules),
            2564710999 => Create_BamlType_StopStoryboard(isBamlType, useV3Rules),
            2568847263 => Create_BamlType_CheckBox(isBamlType, useV3Rules),
            2573940685 => Create_BamlType_CachedBitmap(isBamlType, useV3Rules),
            2579083438 => Create_BamlType_EventTrigger(isBamlType, useV3Rules),
            2586667908 => Create_BamlType_MaterialGroup(isBamlType, useV3Rules),
            2588718206 => Create_BamlType_BindingExpressionBase(isBamlType, useV3Rules),
            2590675289 => Create_BamlType_StatusBar(isBamlType, useV3Rules),
            2594318825 => Create_BamlType_EnumConverter(isBamlType, useV3Rules), // type converter
            2599258965 => Create_BamlType_DateTimeConverter(isBamlType, useV3Rules), // type converter
            2603137612 => Create_BamlType_ComponentResourceKey(isBamlType, useV3Rules),
            2604679664 => Create_BamlType_FigureLengthConverter(isBamlType, useV3Rules), // type converter
            2616916250 => Create_BamlType_CroppedBitmap(isBamlType, useV3Rules),
            2622762262 => Create_BamlType_Int16KeyFrameCollection(isBamlType, useV3Rules),
            2625820903 => Create_BamlType_ItemCollection(isBamlType, useV3Rules),
            2630693784 => Create_BamlType_ComboBoxItem(isBamlType, useV3Rules),
            2632968446 => Create_BamlType_SetterBaseCollection(isBamlType, useV3Rules),
            2644858326 => Create_BamlType_SolidColorBrush(isBamlType, useV3Rules),
            2654418985 => Create_BamlType_DrawingGroup(isBamlType, useV3Rules),
            2667804183 => Create_BamlType_FrameworkTextComposition(isBamlType, useV3Rules),
            2677748290 => Create_BamlType_XmlNamespaceMapping(isBamlType, useV3Rules),
            2683039828 => Create_BamlType_Polygon(isBamlType, useV3Rules),
            2685434095 => Create_BamlType_Block(isBamlType, useV3Rules),
            2687716458 => Create_BamlType_PolyQuadraticBezierSegment(isBamlType, useV3Rules),
            2691678720 => Create_BamlType_Brush(isBamlType, useV3Rules),
            2695798729 => Create_BamlType_DiscreteRectKeyFrame(isBamlType, useV3Rules),
            2697498068 => Create_BamlType_StreamGeometry(isBamlType, useV3Rules),
            2697933609 => Create_BamlType_SplinePointKeyFrame(isBamlType, useV3Rules),
            2704854826 => Create_BamlType_MultiBindingExpression(isBamlType, useV3Rules),
            2707718720 => Create_BamlType_AdornerLayer(isBamlType, useV3Rules),
            2712654300 => Create_BamlType_KeyGesture(isBamlType, useV3Rules),
            2714912374 => Create_BamlType_ColorConvertedBitmap(isBamlType, useV3Rules),
            2717418325 => Create_BamlType_BitmapEncoder(isBamlType, useV3Rules),
            2723992168 => Create_BamlType_ScrollBar(isBamlType, useV3Rules),
            2727123374 => Create_BamlType_SplineDecimalKeyFrame(isBamlType, useV3Rules),
            2737207145 => Create_BamlType_GeometryGroup(isBamlType, useV3Rules),
            2741821828 => Create_BamlType_DependencyProperty(isBamlType, useV3Rules),
            2745869284 => Create_BamlType_TabletDevice(isBamlType, useV3Rules),
            2750913568 => Create_BamlType_TabControl(isBamlType, useV3Rules),
            2752355982 => Create_BamlType_Vector3DKeyFrame(isBamlType, useV3Rules),
            2764779975 => Create_BamlType_SizeKeyFrame(isBamlType, useV3Rules),
            2770480768 => Create_BamlType_FontStretchConverter(isBamlType, useV3Rules), // type converter
            2775858686 => Create_BamlType_DiscreteRotation3DKeyFrame(isBamlType, useV3Rules),
            2779938702 => Create_BamlType_ByteAnimationUsingKeyFrames(isBamlType, useV3Rules),
            2789494496 => Create_BamlType_Clock(isBamlType, useV3Rules),
            2792556015 => Create_BamlType_Color(isBamlType, useV3Rules),
            2821657175 => Create_BamlType_StringConverter(isBamlType, useV3Rules), // type converter
            2823948821 => Create_BamlType_PointAnimationBase(isBamlType, useV3Rules),
            2825488812 => Create_BamlType_CollectionViewSource(isBamlType, useV3Rules),
            2828266559 => Create_BamlType_DoubleKeyFrame(isBamlType, useV3Rules),
            2829278862 => Create_BamlType_BmpBitmapDecoder(isBamlType, useV3Rules),
            2830133971 => Create_BamlType_InputBindingCollection(isBamlType, useV3Rules),
            2833582507 => Create_BamlType_PathFigure(isBamlType, useV3Rules),
            2836690659 => Create_BamlType_SplineByteKeyFrame(isBamlType, useV3Rules),
            2840652686 => Create_BamlType_DiscreteDoubleKeyFrame(isBamlType, useV3Rules),
            2853214736 => Create_BamlType_NavigationWindow(isBamlType, useV3Rules),
            2854085569 => Create_BamlType_Control(isBamlType, useV3Rules),
            2855103477 => Create_BamlType_LinearQuaternionKeyFrame(isBamlType, useV3Rules),
            2856553785 => Create_BamlType_GlyphRunDrawing(isBamlType, useV3Rules),
            2857244043 => Create_BamlType_DrawingImage(isBamlType, useV3Rules),
            2865322288 => Create_BamlType_CultureInfoConverter(isBamlType, useV3Rules), // type converter
            2867809997 => Create_BamlType_QuaternionKeyFrameCollection(isBamlType, useV3Rules),
            2872636339 => Create_BamlType_RemoveStoryboard(isBamlType, useV3Rules),
            2880449407 => Create_BamlType_DataTemplateKey(isBamlType, useV3Rules),
            2884063696 => Create_BamlType_FontStretch(isBamlType, useV3Rules),
            2884746986 => Create_BamlType_WrapPanel(isBamlType, useV3Rules),
            2892711692 => Create_BamlType_TiffBitmapDecoder(isBamlType, useV3Rules),
            2906462199 => Create_BamlType_DiscreteThicknessKeyFrame(isBamlType, useV3Rules),
            2910782830 => Create_BamlType_Single(isBamlType, useV3Rules),
            2923120250 => Create_BamlType_Size3D(isBamlType, useV3Rules),
            2953557280 => Create_BamlType_TableCell(isBamlType, useV3Rules),
            2954759040 => Create_BamlType_KeyTime(isBamlType, useV3Rules),
            2958853687 => Create_BamlType_ObjectKeyFrame(isBamlType, useV3Rules),
            2971239814 => Create_BamlType_DiscreteObjectKeyFrame(isBamlType, useV3Rules),
            2979874461 => Create_BamlType_LinearSingleKeyFrame(isBamlType, useV3Rules),
            2990868428 => Create_BamlType_IconBitmapDecoder(isBamlType, useV3Rules),
            2992435596 => Create_BamlType_Orientation(isBamlType, useV3Rules),
            2997528560 => Create_BamlType_PathFigureCollectionConverter(isBamlType, useV3Rules), // type converter
            3000815496 => Create_BamlType_Viewbox(isBamlType, useV3Rules),
            3005129221 => Create_BamlType_SingleAnimationBase(isBamlType, useV3Rules),
            3005265189 => Create_BamlType_TextBoxBase(isBamlType, useV3Rules),
            3008357171 => Create_BamlType_DecimalKeyFrame(isBamlType, useV3Rules),
            3016322347 => Create_BamlType_DoubleAnimationUsingKeyFrames(isBamlType, useV3Rules),
            3017582335 => Create_BamlType_ObjectKeyFrameCollection(isBamlType, useV3Rules),
            3024874406 => Create_BamlType_VectorAnimationBase(isBamlType, useV3Rules),
            3031820371 => Create_BamlType_VideoDrawing(isBamlType, useV3Rules),
            3035410420 => Create_BamlType_TypeTypeConverter(isBamlType, useV3Rules), // type converter
            3040108565 => Create_BamlType_HeaderedItemsControl(isBamlType, useV3Rules),
            3040714245 => Create_BamlType_BoolIListConverter(isBamlType, useV3Rules), // type converter
            3042527602 => Create_BamlType_ResumeStoryboard(isBamlType, useV3Rules),
            3055664686 => Create_BamlType_SkewTransform(isBamlType, useV3Rules),
            3056264338 => Create_BamlType_GridViewHeaderRowPresenter(isBamlType, useV3Rules),
            3061725932 => Create_BamlType_FrameworkElement(isBamlType, useV3Rules),
            3062728027 => Create_BamlType_DiscreteBooleanKeyFrame(isBamlType, useV3Rules),
            3077777987 => Create_BamlType_MediaTimeline(isBamlType, useV3Rules),
            3078955044 => Create_BamlType_FontStyle(isBamlType, useV3Rules),
            3080628638 => Create_BamlType_SplineDoubleKeyFrame(isBamlType, useV3Rules),
            3087488479 => Create_BamlType_Object(isBamlType, useV3Rules),
            3091177486 => Create_BamlType_PointCollection(isBamlType, useV3Rules),
            3098873083 => Create_BamlType_LinearByteKeyFrame(isBamlType, useV3Rules),
            3100133790 => Create_BamlType_Rotation3DKeyFrameCollection(isBamlType, useV3Rules),
            3107715695 => Create_BamlType_Frame(isBamlType, useV3Rules),
            3109717207 => Create_BamlType_Int16AnimationUsingKeyFrames(isBamlType, useV3Rules),
            3114475758 => Create_BamlType_FlowDocumentPageViewer(isBamlType, useV3Rules),
            3114500727 => Create_BamlType_BindingExpression(isBamlType, useV3Rules),
            3119883437 => Create_BamlType_XamlPointCollectionSerializer(isBamlType, useV3Rules),
            3120891186 => Create_BamlType_DurationConverter(isBamlType, useV3Rules), // type converter
            3124512808 => Create_BamlType_StreamResourceInfo(isBamlType, useV3Rules),
            3131559342 => Create_BamlType_QuaternionKeyFrame(isBamlType, useV3Rules),
            3131853152 => Create_BamlType_XamlBrushSerializer(isBamlType, useV3Rules),
            3133507978 => Create_BamlType_TabItem(isBamlType, useV3Rules),
            3134642154 => Create_BamlType_SkipStoryboardToFill(isBamlType, useV3Rules),
            3150804609 => Create_BamlType_InPlaceBitmapMetadataWriter(isBamlType, useV3Rules),
            3156616619 => Create_BamlType_TimelineCollection(isBamlType, useV3Rules),
            3157049388 => Create_BamlType_BitmapPalette(isBamlType, useV3Rules),
            3160936067 => Create_BamlType_ByteAnimationBase(isBamlType, useV3Rules),
            3168456847 => Create_BamlType_ColorKeyFrameCollection(isBamlType, useV3Rules),
            3179498907 => Create_BamlType_DoubleCollectionConverter(isBamlType, useV3Rules), // type converter
            3184112475 => Create_BamlType_ThicknessAnimationUsingKeyFrames(isBamlType, useV3Rules),
            3187081615 => Create_BamlType_BitmapEffectGroup(isBamlType, useV3Rules),
            3191294337 => Create_BamlType_SetStoryboardSpeedRatio(isBamlType, useV3Rules),
            3213500826 => Create_BamlType_MenuScrollingVisibilityConverter(isBamlType, useV3Rules),
            3217781231 => Create_BamlType_Slider(isBamlType, useV3Rules),
            3223906597 => Create_BamlType_ScrollViewer(isBamlType, useV3Rules),
            3225341700 => Create_BamlType_BitmapFrame(isBamlType, useV3Rules),
            3232444943 => Create_BamlType_SizeKeyFrameCollection(isBamlType, useV3Rules),
            3239409257 => Create_BamlType_Point3DCollection(isBamlType, useV3Rules),
            3245663526 => Create_BamlType_ItemsPresenter(isBamlType, useV3Rules),
            3249372079 => Create_BamlType_ItemContainerTemplateKey(isBamlType, useV3Rules),
            3251319004 => Create_BamlType_StylusDevice(isBamlType, useV3Rules),
            3253060368 => Create_BamlType_SplineInt64KeyFrame(isBamlType, useV3Rules),
            3254666903 => Create_BamlType_BlurBitmapEffect(isBamlType, useV3Rules),
            3269592841 => Create_BamlType_TimeSpanConverter(isBamlType, useV3Rules), // type converter
            3273980620 => Create_BamlType_ByteKeyFrameCollection(isBamlType, useV3Rules),
            3277780192 => Create_BamlType_StrokeCollection(isBamlType, useV3Rules),
            3310116788 => Create_BamlType_Model3DCollection(isBamlType, useV3Rules),
            3319196847 => Create_BamlType_ControllableStoryboardAction(isBamlType, useV3Rules),
            3326778732 => Create_BamlType_Int32KeyFrameCollection(isBamlType, useV3Rules),
            3332504754 => Create_BamlType_DirectionalLight(isBamlType, useV3Rules),
            3335227078 => Create_BamlType_TemplateBindingExpressionConverter(isBamlType, useV3Rules), // type converter
            3337633457 => Create_BamlType_MatrixConverter(isBamlType, useV3Rules), // type converter
            3337984719 => Create_BamlType_Visual3D(isBamlType, useV3Rules),
            3342933789 => Create_BamlType_SplineQuaternionKeyFrame(isBamlType, useV3Rules),
            3347030199 => Create_BamlType_MultiTrigger(isBamlType, useV3Rules),
            3361683901 => Create_BamlType_XmlLanguageConverter(isBamlType, useV3Rules), // type converter
            3363408079 => Create_BamlType_ListItem(isBamlType, useV3Rules),
            3365175598 => Create_BamlType_DiscreteSizeKeyFrame(isBamlType, useV3Rules),
            3376689791 => Create_BamlType_ListView(isBamlType, useV3Rules),
            3388398850 => Create_BamlType_RectConverter(isBamlType, useV3Rules), // type converter
            3391091418 => Create_BamlType_BitmapEffectInput(isBamlType, useV3Rules),
            3402641106 => Create_BamlType_ItemContainerTemplate(isBamlType, useV3Rules),
            3402758583 => Create_BamlType_ButtonBase(isBamlType, useV3Rules),
            3402930733 => Create_BamlType_CharAnimationBase(isBamlType, useV3Rules),
            3404714779 => Create_BamlType_CommandConverter(isBamlType, useV3Rules), // type converter
            3408554657 => Create_BamlType_LinearPointKeyFrame(isBamlType, useV3Rules),
            3414744787 => Create_BamlType_Image(isBamlType, useV3Rules),
            3415963406 => Create_BamlType_Int16(isBamlType, useV3Rules),
            3415963604 => Create_BamlType_Int32(isBamlType, useV3Rules),
            3415963909 => Create_BamlType_Int64(isBamlType, useV3Rules),
            3418350262 => Create_BamlType_PointKeyFrame(isBamlType, useV3Rules),
            3421308423 => Create_BamlType_UInt16(isBamlType, useV3Rules),
            3421308621 => Create_BamlType_UInt32(isBamlType, useV3Rules),
            3421308926 => Create_BamlType_UInt64(isBamlType, useV3Rules),
            3431074367 => Create_BamlType_ToolBarOverflowPanel(isBamlType, useV3Rules),
            3440459974 => Create_BamlType_InkCanvas(isBamlType, useV3Rules),
            3446789391 => Create_BamlType_FocusManager(isBamlType, useV3Rules),
            3448499789 => Create_BamlType_Matrix(isBamlType, useV3Rules),
            3462744685 => Create_BamlType_Floater(isBamlType, useV3Rules),
            3491907900 => Create_BamlType_LinearPoint3DKeyFrame(isBamlType, useV3Rules),
            3493262121 => Create_BamlType_DropShadowBitmapEffect(isBamlType, useV3Rules),
            3503874477 => Create_BamlType_LinearVector3DKeyFrame(isBamlType, useV3Rules),
            3505868102 => Create_BamlType_Cursor(isBamlType, useV3Rules),
            3515909783 => Create_BamlType_Viewport3D(isBamlType, useV3Rules),
            3517750932 => Create_BamlType_ParallelTimeline(isBamlType, useV3Rules),
            3521445823 => Create_BamlType_StringAnimationUsingKeyFrames(isBamlType, useV3Rules),
            3523046863 => Create_BamlType_MaterialCollection(isBamlType, useV3Rules),
            3527208580 => Create_BamlType_RenderOptions(isBamlType, useV3Rules),
            3532370792 => Create_BamlType_BitmapImage(isBamlType, useV3Rules),
            3538186783 => Create_BamlType_Binding(isBamlType, useV3Rules),
            3544056666 => Create_BamlType_RectAnimation(isBamlType, useV3Rules),
            3545069055 => Create_BamlType_FontWeight(isBamlType, useV3Rules),
            3545729620 => Create_BamlType_KeySplineConverter(isBamlType, useV3Rules), // type converter
            3551608724 => Create_BamlType_Int32Converter(isBamlType, useV3Rules), // type converter
            3557950823 => Create_BamlType_VisualTarget(isBamlType, useV3Rules),
            3564716316 => Create_BamlType_RangeBase(isBamlType, useV3Rules),
            3564745150 => Create_BamlType_CharConverter(isBamlType, useV3Rules), // type converter
            3567044273 => Create_BamlType_MatrixAnimationUsingKeyFrames(isBamlType, useV3Rules),
            3574070525 => Create_BamlType_RepeatButton(isBamlType, useV3Rules),
            3578060752 => Create_BamlType_RoutedUICommand(isBamlType, useV3Rules),
            3580418462 => Create_BamlType_Point4DConverter(isBamlType, useV3Rules), // type converter
            3581886304 => Create_BamlType_PolyBezierSegment(isBamlType, useV3Rules),
            3594131348 => Create_BamlType_BmpBitmapEncoder(isBamlType, useV3Rules),
            3597588278 => Create_BamlType_StringAnimationBase(isBamlType, useV3Rules),
            3603120821 => Create_BamlType_TemplateKey(isBamlType, useV3Rules),
            3610917888 => Create_BamlType_FlowDocumentScrollViewer(isBamlType, useV3Rules),
            3613077086 => Create_BamlType_GeneralTransform(isBamlType, useV3Rules),
            3626508971 => Create_BamlType_InputBinding(isBamlType, useV3Rules),
            3626720937 => Create_BamlType_TableRowGroup(isBamlType, useV3Rules),
            3627100744 => Create_BamlType_AnimationClock(isBamlType, useV3Rules),
            3633058264 => Create_BamlType_Drawing(isBamlType, useV3Rules),
            3638153921 => Create_BamlType_RelativeSource(isBamlType, useV3Rules),
            3639115055 => Create_BamlType_BooleanAnimationUsingKeyFrames(isBamlType, useV3Rules),
            3646628024 => Create_BamlType_Matrix3DConverter(isBamlType, useV3Rules), // type converter
            3656924396 => Create_BamlType_PathSegment(isBamlType, useV3Rules),
            3657564178 => Create_BamlType_TiffBitmapEncoder(isBamlType, useV3Rules),
            3660631367 => Create_BamlType_TabPanel(isBamlType, useV3Rules),
            3661012133 => Create_BamlType_LinearGradientBrush(isBamlType, useV3Rules),
            3666191229 => Create_BamlType_Selector(isBamlType, useV3Rules),
            3666411286 => Create_BamlType_SingleConverter(isBamlType, useV3Rules), // type converter
            3670807738 => Create_BamlType_GradientBrush(isBamlType, useV3Rules),
            3681601765 => Create_BamlType_GlyphRun(isBamlType, useV3Rules),
            3692579028 => Create_BamlType_Application(isBamlType, useV3Rules),
            3693227583 => Create_BamlType_WmpBitmapDecoder(isBamlType, useV3Rules),
            3705322145 => Create_BamlType_DateTime(isBamlType, useV3Rules),
            3707266540 => Create_BamlType_Int32Animation(isBamlType, useV3Rules),
            3711361102 => Create_BamlType_Figure(isBamlType, useV3Rules),
            3714572384 => Create_BamlType_Label(isBamlType, useV3Rules),
            3722866108 => Create_BamlType_Light(isBamlType, useV3Rules),
            3725053631 => Create_BamlType_EmbossBitmapEffect(isBamlType, useV3Rules),
            3726867806 => Create_BamlType_FlowDocumentReader(isBamlType, useV3Rules),
            3734175699 => Create_BamlType_PixelFormatConverter(isBamlType, useV3Rules), // type converter
            3741909743 => Create_BamlType_FixedDocument(isBamlType, useV3Rules),
            3743141867 => Create_BamlType_PointIListConverter(isBamlType, useV3Rules), // type converter
            3746015879 => Create_BamlType_XamlWriter(isBamlType, useV3Rules),
            3746078580 => Create_BamlType_RectAnimationUsingKeyFrames(isBamlType, useV3Rules),
            3761318360 => Create_BamlType_ContentPropertyAttribute(isBamlType, useV3Rules),
            3780531133 => Create_BamlType_TransformGroup(isBamlType, useV3Rules),
            3797319853 => Create_BamlType_TextDecorationCollection(isBamlType, useV3Rules),
            3800911244 => Create_BamlType_Vector3DCollectionConverter(isBamlType, useV3Rules), // type converter
            3822069102 => Create_BamlType_SingleAnimation(isBamlType, useV3Rules),
            3831772414 => Create_BamlType_Int32Rect(isBamlType, useV3Rules),
            3850431872 => Create_BamlType_ScaleTransform(isBamlType, useV3Rules),
            3862075430 => Create_BamlType_PointConverter(isBamlType, useV3Rules), // type converter
            3870219055 => Create_BamlType_LostFocusEventManager(isBamlType, useV3Rules),
            3870757565 => Create_BamlType_MatrixKeyFrameCollection(isBamlType, useV3Rules),
            3894194634 => Create_BamlType_IAddChild(isBamlType, useV3Rules),
            3894580134 => Create_BamlType_EllipseGeometry(isBamlType, useV3Rules),
            3895289908 => Create_BamlType_AmbientLight(isBamlType, useV3Rules),
            3903386330 => Create_BamlType_RelativeSourceMode(isBamlType, useV3Rules),
            3908473888 => Create_BamlType_SoundPlayerAction(isBamlType, useV3Rules),
            3908606180 => Create_BamlType_DrawingVisual(isBamlType, useV3Rules),
            3921789478 => Create_BamlType_Vector3DCollection(isBamlType, useV3Rules),
            3924959263 => Create_BamlType_Transform3D(isBamlType, useV3Rules),
            3925684252 => Create_BamlType_Transform(isBamlType, useV3Rules),
            3927457614 => Create_BamlType_QuadraticBezierSegment(isBamlType, useV3Rules),
            3928766041 => Create_BamlType_DiscretePointKeyFrame(isBamlType, useV3Rules),
            3938642252 => Create_BamlType_GridViewColumnHeader(isBamlType, useV3Rules),
            3944256480 => Create_BamlType_NullExtension(isBamlType, useV3Rules),
            3948871275 => Create_BamlType_Vector(isBamlType, useV3Rules),
            3950543104 => Create_BamlType_ImageSourceConverter(isBamlType, useV3Rules), // type converter
            3957573606 => Create_BamlType_LinearRotation3DKeyFrame(isBamlType, useV3Rules),
            3963681416 => Create_BamlType_LinearInt64KeyFrame(isBamlType, useV3Rules),
            3965893796 => Create_BamlType_DocumentReferenceCollection(isBamlType, useV3Rules),
            3969230566 => Create_BamlType_SingleKeyFrame(isBamlType, useV3Rules),
            3973477021 => Create_BamlType_Int64KeyFrame(isBamlType, useV3Rules),
            3977525494 => Create_BamlType_NavigationUIVisibility(isBamlType, useV3Rules),
            3981616693 => Create_BamlType_DiscreteSingleKeyFrame(isBamlType, useV3Rules),
            3991721253 => Create_BamlType_RoutedEventConverter(isBamlType, useV3Rules), // type converter
            4017733246 => Create_BamlType_PointAnimation(isBamlType, useV3Rules),
            4029087036 => Create_BamlType_VirtualizingPanel(isBamlType, useV3Rules),
            4029842000 => Create_BamlType_ImageSource(isBamlType, useV3Rules),
            4034507500 => Create_BamlType_ByteKeyFrame(isBamlType, useV3Rules),
            4035632042 => Create_BamlType_ObjectAnimationBase(isBamlType, useV3Rules),
            4039072664 => Create_BamlType_XamlTemplateSerializer(isBamlType, useV3Rules),
            4043614448 => Create_BamlType_CultureInfoIetfLanguageTagConverter(isBamlType, useV3Rules), // type converter
            4048739983 => Create_BamlType_VectorCollectionConverter(isBamlType, useV3Rules), // type converter
            4056415476 => Create_BamlType_BezierSegment(isBamlType, useV3Rules),
            4056944842 => Create_BamlType_SpellCheck(isBamlType, useV3Rules),
            4059589051 => Create_BamlType_String(isBamlType, useV3Rules),
            4059695088 => Create_BamlType_BooleanKeyFrameCollection(isBamlType, useV3Rules),
            4061092706 => Create_BamlType_TreeViewItem(isBamlType, useV3Rules),
            4064409625 => Create_BamlType_FontFamilyConverter(isBamlType, useV3Rules), // type converter
            4066832480 => Create_BamlType_Stylus(isBamlType, useV3Rules),
            4070164174 => Create_BamlType_DependencyObject(isBamlType, useV3Rules),
            4080336864 => Create_BamlType_GridLengthConverter(isBamlType, useV3Rules), // type converter
            4083954870 => Create_BamlType_BitmapEffectCollection(isBamlType, useV3Rules),
            4093700264 => Create_BamlType_GradientStop(isBamlType, useV3Rules),
            4095303241 => Create_BamlType_Int64Converter(isBamlType, useV3Rules), // type converter
            4099991372 => Create_BamlType_INameScope(isBamlType, useV3Rules),
            4114749745 => Create_BamlType_UInt32Converter(isBamlType, useV3Rules), // type converter
            4130936400 => Create_BamlType_Panel(isBamlType, useV3Rules),
            4135277332 => Create_BamlType_Model3D(isBamlType, useV3Rules),
            4138410030 => Create_BamlType_VirtualizingStackPanel(isBamlType, useV3Rules),
            4145310526 => Create_BamlType_Point(isBamlType, useV3Rules),
            4145382636 => Create_BamlType_Popup(isBamlType, useV3Rules),
            4147170844 => Create_BamlType_MatrixAnimationUsingPath(isBamlType, useV3Rules),
            4147517467 => Create_BamlType_InputManager(isBamlType, useV3Rules),
            4156353754 => Create_BamlType_Duration(isBamlType, useV3Rules),
            4156625073 => Create_BamlType_DataChangedEventManager(isBamlType, useV3Rules),
            4199195260 => Create_BamlType_TransformCollection(isBamlType, useV3Rules),
            4200653599 => Create_BamlType_DocumentPageView(isBamlType, useV3Rules),
            4202675952 => Create_BamlType_TimelineGroup(isBamlType, useV3Rules),
            4205340967 => Create_BamlType_PerspectiveCamera(isBamlType, useV3Rules),
            4212267451 => Create_BamlType_AccessText(isBamlType, useV3Rules),
            4219821822 => Create_BamlType_RoutedCommand(isBamlType, useV3Rules),
            4221592645 => Create_BamlType_SplineSingleKeyFrame(isBamlType, useV3Rules),
            4227383631 => Create_BamlType_ImageBrush(isBamlType, useV3Rules),
            4232579606 => Create_BamlType_Vector3D(isBamlType, useV3Rules),
            4233318098 => Create_BamlType_StackPanel(isBamlType, useV3Rules),
            4234029471 => Create_BamlType_Rotation3DKeyFrame(isBamlType, useV3Rules),
            4239529341 => Create_BamlType_PriorityBinding(isBamlType, useV3Rules),
            4243618870 => Create_BamlType_PointCollectionConverter(isBamlType, useV3Rules), // type converter
            4250838544 => Create_BamlType_ArrayExtension(isBamlType, useV3Rules),
            4250961057 => Create_BamlType_Int64Animation(isBamlType, useV3Rules),
            4259355998 => Create_BamlType_DiscreteDecimalKeyFrame(isBamlType, useV3Rules),
            4260680252 => Create_BamlType_VisualBrush(isBamlType, useV3Rules),
            4265248728 => Create_BamlType_DynamicResourceExtensionConverter(isBamlType, useV3Rules), // type converter
            4268703175 => Create_BamlType_VectorConverter(isBamlType, useV3Rules), // type converter
            4291638393 => Create_BamlType_WeakEventManager(isBamlType, useV3Rules),
            _ => null
        };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_AccessText(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            1, "AccessText",
            typeof(AccessText),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new AccessText(); },
            ContentPropertyName = "Text",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_AdornedElementPlaceholder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            2, "AdornedElementPlaceholder",
            typeof(AdornedElementPlaceholder),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new AdornedElementPlaceholder(); },
            ContentPropertyName = "Child",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Adorner(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            3, "Adorner",
            typeof(Adorner),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_AdornerDecorator(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            4, "AdornerDecorator",
            typeof(AdornerDecorator),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new AdornerDecorator(); },
            ContentPropertyName = "Child",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_AdornerLayer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            5, "AdornerLayer",
            typeof(AdornerLayer),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_AffineTransform3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            6, "AffineTransform3D",
            typeof(AffineTransform3D),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_AmbientLight(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            7, "AmbientLight",
            typeof(AmbientLight),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new AmbientLight(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_AnchoredBlock(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            8, "AnchoredBlock",
            typeof(AnchoredBlock),
            isBamlType, useV3Rules)
        {
            ContentPropertyName = "Blocks",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Animatable(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            9, "Animatable",
            typeof(Animatable),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_AnimationClock(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            10, "AnimationClock",
            typeof(AnimationClock),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_AnimationTimeline(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            11, "AnimationTimeline",
            typeof(AnimationTimeline),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Application(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            12, "Application",
            typeof(Application),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Application(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ArcSegment(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            13, "ArcSegment",
            typeof(ArcSegment),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ArcSegment(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ArrayExtension(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            14, "ArrayExtension",
            typeof(ArrayExtension),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ArrayExtension(); },
            ContentPropertyName = "Items"
        };
        bamlType.Constructors.Add(1, new Baml6ConstructorInfo(
            new List<Type> { typeof(Type) },
            delegate(object[] arguments)
            {
                return new ArrayExtension(
                    (Type)arguments[0]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_AxisAngleRotation3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            15, "AxisAngleRotation3D",
            typeof(AxisAngleRotation3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new AxisAngleRotation3D(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BaseIListConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            16, "BaseIListConverter",
            typeof(BaseIListConverter),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BeginStoryboard(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            17, "BeginStoryboard",
            typeof(BeginStoryboard),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BeginStoryboard(); },
            ContentPropertyName = "Storyboard",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BevelBitmapEffect(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            18, "BevelBitmapEffect",
            typeof(BevelBitmapEffect),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BevelBitmapEffect(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BezierSegment(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            19, "BezierSegment",
            typeof(BezierSegment),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BezierSegment(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Binding(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            20, "Binding",
            typeof(Binding),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Binding(); }
        };
        bamlType.Constructors.Add(1, new Baml6ConstructorInfo(
            new List<Type> { typeof(string) },
            delegate(object[] arguments)
            {
                return new Binding(
                    (string)arguments[0]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BindingBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            21, "BindingBase",
            typeof(BindingBase),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BindingExpression(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            22, "BindingExpression",
            typeof(BindingExpression),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(ExpressionConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BindingExpressionBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            23, "BindingExpressionBase",
            typeof(BindingExpressionBase),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(ExpressionConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BindingListCollectionView(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            24, "BindingListCollectionView",
            typeof(BindingListCollectionView),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BitmapDecoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            25, "BitmapDecoder",
            typeof(BitmapDecoder),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BitmapEffect(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            26, "BitmapEffect",
            typeof(BitmapEffect),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BitmapEffectCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            27, "BitmapEffectCollection",
            typeof(BitmapEffectCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BitmapEffectCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BitmapEffectGroup(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            28, "BitmapEffectGroup",
            typeof(BitmapEffectGroup),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BitmapEffectGroup(); },
            ContentPropertyName = "Children"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BitmapEffectInput(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            29, "BitmapEffectInput",
            typeof(BitmapEffectInput),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BitmapEffectInput(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BitmapEncoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            30, "BitmapEncoder",
            typeof(BitmapEncoder),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BitmapFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            31, "BitmapFrame",
            typeof(BitmapFrame),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BitmapImage(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            32, "BitmapImage",
            typeof(BitmapImage),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BitmapImage(); },
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BitmapMetadata(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            33, "BitmapMetadata",
            typeof(BitmapMetadata),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BitmapPalette(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            34, "BitmapPalette",
            typeof(BitmapPalette),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BitmapSource(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            35, "BitmapSource",
            typeof(BitmapSource),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Block(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            36, "Block",
            typeof(Block),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BlockUIContainer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            37, "BlockUIContainer",
            typeof(BlockUIContainer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BlockUIContainer(); },
            ContentPropertyName = "Child",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BlurBitmapEffect(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            38, "BlurBitmapEffect",
            typeof(BlurBitmapEffect),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BlurBitmapEffect(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BmpBitmapDecoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            39, "BmpBitmapDecoder",
            typeof(BmpBitmapDecoder),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BmpBitmapEncoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            40, "BmpBitmapEncoder",
            typeof(BmpBitmapEncoder),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BmpBitmapEncoder(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Bold(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            41, "Bold",
            typeof(Bold),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Bold(); },
            ContentPropertyName = "Inlines",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BoolIListConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            42, "BoolIListConverter",
            typeof(BoolIListConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BoolIListConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Boolean(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            43, "Boolean",
            typeof(bool),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new bool(); },
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BooleanAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            44, "BooleanAnimationBase",
            typeof(BooleanAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BooleanAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            45, "BooleanAnimationUsingKeyFrames",
            typeof(BooleanAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BooleanAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BooleanConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            46, "BooleanConverter",
            typeof(BooleanConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BooleanConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BooleanKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            47, "BooleanKeyFrame",
            typeof(BooleanKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BooleanKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            48, "BooleanKeyFrameCollection",
            typeof(BooleanKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BooleanKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BooleanToVisibilityConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            49, "BooleanToVisibilityConverter",
            typeof(BooleanToVisibilityConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BooleanToVisibilityConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Border(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            50, "Border",
            typeof(Border),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Border(); },
            ContentPropertyName = "Child",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BorderGapMaskConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            51, "BorderGapMaskConverter",
            typeof(BorderGapMaskConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BorderGapMaskConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Brush(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            52, "Brush",
            typeof(Brush),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BrushConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            53, "BrushConverter",
            typeof(BrushConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BrushConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_BulletDecorator(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            54, "BulletDecorator",
            typeof(BulletDecorator),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new BulletDecorator(); },
            ContentPropertyName = "Child",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Button(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            55, "Button",
            typeof(Button),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Button(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ButtonBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            56, "ButtonBase",
            typeof(ButtonBase),
            isBamlType, useV3Rules)
        {
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Byte(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            57, "Byte",
            typeof(byte),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new byte(); },
            TypeConverterType = typeof(ByteConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ByteAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            58, "ByteAnimation",
            typeof(ByteAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ByteAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ByteAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            59, "ByteAnimationBase",
            typeof(ByteAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ByteAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            60, "ByteAnimationUsingKeyFrames",
            typeof(ByteAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ByteAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ByteConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            61, "ByteConverter",
            typeof(ByteConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ByteConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ByteKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            62, "ByteKeyFrame",
            typeof(ByteKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ByteKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            63, "ByteKeyFrameCollection",
            typeof(ByteKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ByteKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CachedBitmap(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            64, "CachedBitmap",
            typeof(CachedBitmap),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Camera(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            65, "Camera",
            typeof(Camera),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Canvas(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            66, "Canvas",
            typeof(Canvas),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Canvas(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Char(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            67, "Char",
            typeof(char),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new char(); },
            TypeConverterType = typeof(CharConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CharAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            68, "CharAnimationBase",
            typeof(CharAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CharAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            69, "CharAnimationUsingKeyFrames",
            typeof(CharAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CharAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CharConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            70, "CharConverter",
            typeof(CharConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CharConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CharIListConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            71, "CharIListConverter",
            typeof(CharIListConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CharIListConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CharKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            72, "CharKeyFrame",
            typeof(CharKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CharKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            73, "CharKeyFrameCollection",
            typeof(CharKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CharKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CheckBox(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            74, "CheckBox",
            typeof(CheckBox),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CheckBox(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Clock(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            75, "Clock",
            typeof(Clock),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ClockController(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            76, "ClockController",
            typeof(ClockController),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ClockGroup(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            77, "ClockGroup",
            typeof(ClockGroup),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CollectionContainer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            78, "CollectionContainer",
            typeof(CollectionContainer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CollectionContainer(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CollectionView(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            79, "CollectionView",
            typeof(CollectionView),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CollectionViewSource(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            80, "CollectionViewSource",
            typeof(CollectionViewSource),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CollectionViewSource(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Color(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            81, "Color",
            typeof(Color),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Color(); },
            TypeConverterType = typeof(ColorConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ColorAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            82, "ColorAnimation",
            typeof(ColorAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ColorAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ColorAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            83, "ColorAnimationBase",
            typeof(ColorAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ColorAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            84, "ColorAnimationUsingKeyFrames",
            typeof(ColorAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ColorAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ColorConvertedBitmap(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            85, "ColorConvertedBitmap",
            typeof(ColorConvertedBitmap),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ColorConvertedBitmap(); },
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ColorConvertedBitmapExtension(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            86, "ColorConvertedBitmapExtension",
            typeof(ColorConvertedBitmapExtension),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ColorConvertedBitmapExtension(); }
        };
        bamlType.Constructors.Add(1, new Baml6ConstructorInfo(
            new List<Type> { typeof(object) },
            delegate(object[] arguments)
            {
                return new ColorConvertedBitmapExtension(
                    arguments[0]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ColorConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            87, "ColorConverter",
            typeof(ColorConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ColorConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ColorKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            88, "ColorKeyFrame",
            typeof(ColorKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ColorKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            89, "ColorKeyFrameCollection",
            typeof(ColorKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ColorKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ColumnDefinition(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            90, "ColumnDefinition",
            typeof(ColumnDefinition),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ColumnDefinition(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CombinedGeometry(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            91, "CombinedGeometry",
            typeof(CombinedGeometry),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CombinedGeometry(); },
            TypeConverterType = typeof(GeometryConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ComboBox(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            92, "ComboBox",
            typeof(ComboBox),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ComboBox(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ComboBoxItem(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            93, "ComboBoxItem",
            typeof(ComboBoxItem),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ComboBoxItem(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CommandConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            94, "CommandConverter",
            typeof(CommandConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CommandConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ComponentResourceKey(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            95, "ComponentResourceKey",
            typeof(ComponentResourceKey),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ComponentResourceKey(); },
            TypeConverterType = typeof(ComponentResourceKeyConverter)
        };
        bamlType.Constructors.Add(2, new Baml6ConstructorInfo(
            new List<Type> { typeof(Type), typeof(object) },
            delegate(object[] arguments)
            {
                return new ComponentResourceKey(
                    (Type)arguments[0],
                    arguments[1]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ComponentResourceKeyConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            96, "ComponentResourceKeyConverter",
            typeof(ComponentResourceKeyConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ComponentResourceKeyConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CompositionTarget(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            97, "CompositionTarget",
            typeof(CompositionTarget),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Condition(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            98, "Condition",
            typeof(Condition),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Condition(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ContainerVisual(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            99, "ContainerVisual",
            typeof(ContainerVisual),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ContainerVisual(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ContentControl(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            100, "ContentControl",
            typeof(ContentControl),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ContentControl(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ContentElement(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            101, "ContentElement",
            typeof(ContentElement),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ContentElement(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ContentPresenter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            102, "ContentPresenter",
            typeof(ContentPresenter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ContentPresenter(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ContentPropertyAttribute(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            103, "ContentPropertyAttribute",
            typeof(ContentPropertyAttribute),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ContentPropertyAttribute(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ContentWrapperAttribute(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            104, "ContentWrapperAttribute",
            typeof(ContentWrapperAttribute),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ContextMenu(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            105, "ContextMenu",
            typeof(ContextMenu),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ContextMenu(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ContextMenuService(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            106, "ContextMenuService",
            typeof(ContextMenuService),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Control(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            107, "Control",
            typeof(Control),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Control(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ControlTemplate(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            108, "ControlTemplate",
            typeof(ControlTemplate),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ControlTemplate(); },
            ContentPropertyName = "Template",
            DictionaryKeyPropertyName = "TargetType"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ControllableStoryboardAction(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            109, "ControllableStoryboardAction",
            typeof(ControllableStoryboardAction),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CornerRadius(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            110, "CornerRadius",
            typeof(CornerRadius),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CornerRadius(); },
            TypeConverterType = typeof(CornerRadiusConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CornerRadiusConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            111, "CornerRadiusConverter",
            typeof(CornerRadiusConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CornerRadiusConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CroppedBitmap(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            112, "CroppedBitmap",
            typeof(CroppedBitmap),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CroppedBitmap(); },
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CultureInfo(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            113, "CultureInfo",
            typeof(CultureInfo),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(CultureInfoConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CultureInfoConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            114, "CultureInfoConverter",
            typeof(CultureInfoConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CultureInfoConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CultureInfoIetfLanguageTagConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            115, "CultureInfoIetfLanguageTagConverter",
            typeof(CultureInfoIetfLanguageTagConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CultureInfoIetfLanguageTagConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Cursor(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            116, "Cursor",
            typeof(Cursor),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(CursorConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CursorConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            117, "CursorConverter",
            typeof(CursorConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CursorConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DashStyle(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            118, "DashStyle",
            typeof(DashStyle),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DashStyle(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DataChangedEventManager(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            119, "DataChangedEventManager",
            typeof(DataChangedEventManager),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DataTemplate(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            120, "DataTemplate",
            typeof(DataTemplate),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DataTemplate(); },
            ContentPropertyName = "Template",
            DictionaryKeyPropertyName = "DataTemplateKey"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DataTemplateKey(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            121, "DataTemplateKey",
            typeof(DataTemplateKey),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DataTemplateKey(); },
            TypeConverterType = typeof(TemplateKeyConverter)
        };
        bamlType.Constructors.Add(1, new Baml6ConstructorInfo(
            new List<Type> { typeof(object) },
            delegate(object[] arguments)
            {
                return new DataTemplateKey(
                    arguments[0]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DataTrigger(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            122, "DataTrigger",
            typeof(DataTrigger),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DataTrigger(); },
            ContentPropertyName = "Setters"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DateTime(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            123, "DateTime",
            typeof(DateTime),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DateTime(); },
            HasSpecialValueConverter = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DateTimeConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            124, "DateTimeConverter",
            typeof(DateTimeConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DateTimeConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DateTimeConverter2(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            125, "DateTimeConverter2",
            typeof(DateTimeConverter2),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DateTimeConverter2(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Decimal(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            126, "Decimal",
            typeof(decimal),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new decimal(); },
            TypeConverterType = typeof(DecimalConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DecimalAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            127, "DecimalAnimation",
            typeof(DecimalAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DecimalAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DecimalAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            128, "DecimalAnimationBase",
            typeof(DecimalAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DecimalAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            129, "DecimalAnimationUsingKeyFrames",
            typeof(DecimalAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DecimalAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DecimalConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            130, "DecimalConverter",
            typeof(DecimalConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DecimalConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DecimalKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            131, "DecimalKeyFrame",
            typeof(DecimalKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DecimalKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            132, "DecimalKeyFrameCollection",
            typeof(DecimalKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DecimalKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Decorator(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            133, "Decorator",
            typeof(Decorator),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Decorator(); },
            ContentPropertyName = "Child",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DefinitionBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            134, "DefinitionBase",
            typeof(DefinitionBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DependencyObject(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            135, "DependencyObject",
            typeof(DependencyObject),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DependencyObject(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DependencyProperty(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            136, "DependencyProperty",
            typeof(DependencyProperty),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(DependencyPropertyConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DependencyPropertyConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            137, "DependencyPropertyConverter",
            typeof(DependencyPropertyConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DependencyPropertyConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DialogResultConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            138, "DialogResultConverter",
            typeof(DialogResultConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DialogResultConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiffuseMaterial(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            139, "DiffuseMaterial",
            typeof(DiffuseMaterial),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiffuseMaterial(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DirectionalLight(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            140, "DirectionalLight",
            typeof(DirectionalLight),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DirectionalLight(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteBooleanKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            141, "DiscreteBooleanKeyFrame",
            typeof(DiscreteBooleanKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteBooleanKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteByteKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            142, "DiscreteByteKeyFrame",
            typeof(DiscreteByteKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteByteKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteCharKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            143, "DiscreteCharKeyFrame",
            typeof(DiscreteCharKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteCharKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteColorKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            144, "DiscreteColorKeyFrame",
            typeof(DiscreteColorKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteColorKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteDecimalKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            145, "DiscreteDecimalKeyFrame",
            typeof(DiscreteDecimalKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteDecimalKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteDoubleKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            146, "DiscreteDoubleKeyFrame",
            typeof(DiscreteDoubleKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteDoubleKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteInt16KeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            147, "DiscreteInt16KeyFrame",
            typeof(DiscreteInt16KeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteInt16KeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteInt32KeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            148, "DiscreteInt32KeyFrame",
            typeof(DiscreteInt32KeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteInt32KeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteInt64KeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            149, "DiscreteInt64KeyFrame",
            typeof(DiscreteInt64KeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteInt64KeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteMatrixKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            150, "DiscreteMatrixKeyFrame",
            typeof(DiscreteMatrixKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteMatrixKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteObjectKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            151, "DiscreteObjectKeyFrame",
            typeof(DiscreteObjectKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteObjectKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscretePoint3DKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            152, "DiscretePoint3DKeyFrame",
            typeof(DiscretePoint3DKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscretePoint3DKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscretePointKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            153, "DiscretePointKeyFrame",
            typeof(DiscretePointKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscretePointKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteQuaternionKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            154, "DiscreteQuaternionKeyFrame",
            typeof(DiscreteQuaternionKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteQuaternionKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteRectKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            155, "DiscreteRectKeyFrame",
            typeof(DiscreteRectKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteRectKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteRotation3DKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            156, "DiscreteRotation3DKeyFrame",
            typeof(DiscreteRotation3DKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteRotation3DKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteSingleKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            157, "DiscreteSingleKeyFrame",
            typeof(DiscreteSingleKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteSingleKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteSizeKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            158, "DiscreteSizeKeyFrame",
            typeof(DiscreteSizeKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteSizeKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteStringKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            159, "DiscreteStringKeyFrame",
            typeof(DiscreteStringKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteStringKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteThicknessKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            160, "DiscreteThicknessKeyFrame",
            typeof(DiscreteThicknessKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteThicknessKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteVector3DKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            161, "DiscreteVector3DKeyFrame",
            typeof(DiscreteVector3DKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteVector3DKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DiscreteVectorKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            162, "DiscreteVectorKeyFrame",
            typeof(DiscreteVectorKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DiscreteVectorKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DockPanel(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            163, "DockPanel",
            typeof(DockPanel),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DockPanel(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DocumentPageView(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            164, "DocumentPageView",
            typeof(DocumentPageView),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DocumentPageView(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DocumentReference(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            165, "DocumentReference",
            typeof(DocumentReference),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DocumentReference(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DocumentViewer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            166, "DocumentViewer",
            typeof(DocumentViewer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DocumentViewer(); },
            ContentPropertyName = "Document",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DocumentViewerBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            167, "DocumentViewerBase",
            typeof(DocumentViewerBase),
            isBamlType, useV3Rules)
        {
            ContentPropertyName = "Document",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Double(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            168, "Double",
            typeof(double),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new double(); },
            TypeConverterType = typeof(DoubleConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DoubleAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            169, "DoubleAnimation",
            typeof(DoubleAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DoubleAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DoubleAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            170, "DoubleAnimationBase",
            typeof(DoubleAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DoubleAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            171, "DoubleAnimationUsingKeyFrames",
            typeof(DoubleAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DoubleAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DoubleAnimationUsingPath(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            172, "DoubleAnimationUsingPath",
            typeof(DoubleAnimationUsingPath),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DoubleAnimationUsingPath(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DoubleCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            173, "DoubleCollection",
            typeof(DoubleCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DoubleCollection(); },
            TypeConverterType = typeof(DoubleCollectionConverter),
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DoubleCollectionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            174, "DoubleCollectionConverter",
            typeof(DoubleCollectionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DoubleCollectionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DoubleConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            175, "DoubleConverter",
            typeof(DoubleConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DoubleConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DoubleIListConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            176, "DoubleIListConverter",
            typeof(DoubleIListConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DoubleIListConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DoubleKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            177, "DoubleKeyFrame",
            typeof(DoubleKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DoubleKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            178, "DoubleKeyFrameCollection",
            typeof(DoubleKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DoubleKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Drawing(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            179, "Drawing",
            typeof(Media.Drawing),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DrawingBrush(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            180, "DrawingBrush",
            typeof(DrawingBrush),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DrawingBrush(); },
            TypeConverterType = typeof(BrushConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DrawingCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            181, "DrawingCollection",
            typeof(DrawingCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DrawingCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DrawingContext(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            182, "DrawingContext",
            typeof(DrawingContext),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DrawingGroup(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            183, "DrawingGroup",
            typeof(DrawingGroup),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DrawingGroup(); },
            ContentPropertyName = "Children"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DrawingImage(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            184, "DrawingImage",
            typeof(DrawingImage),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DrawingImage(); },
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DrawingVisual(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            185, "DrawingVisual",
            typeof(DrawingVisual),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DrawingVisual(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DropShadowBitmapEffect(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            186, "DropShadowBitmapEffect",
            typeof(DropShadowBitmapEffect),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DropShadowBitmapEffect(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Duration(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            187, "Duration",
            typeof(Duration),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Duration(); },
            TypeConverterType = typeof(DurationConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DurationConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            188, "DurationConverter",
            typeof(DurationConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DurationConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DynamicResourceExtension(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            189, "DynamicResourceExtension",
            typeof(DynamicResourceExtension),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DynamicResourceExtension(); },
            TypeConverterType = typeof(DynamicResourceExtensionConverter)
        };
        bamlType.Constructors.Add(1, new Baml6ConstructorInfo(
            new List<Type> { typeof(object) },
            delegate(object[] arguments)
            {
                return new DynamicResourceExtension(
                    arguments[0]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DynamicResourceExtensionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            190, "DynamicResourceExtensionConverter",
            typeof(DynamicResourceExtensionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new DynamicResourceExtensionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Ellipse(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            191, "Ellipse",
            typeof(Ellipse),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Ellipse(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_EllipseGeometry(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            192, "EllipseGeometry",
            typeof(EllipseGeometry),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new EllipseGeometry(); },
            TypeConverterType = typeof(GeometryConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_EmbossBitmapEffect(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            193, "EmbossBitmapEffect",
            typeof(EmbossBitmapEffect),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new EmbossBitmapEffect(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_EmissiveMaterial(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            194, "EmissiveMaterial",
            typeof(EmissiveMaterial),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new EmissiveMaterial(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_EnumConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            195, "EnumConverter",
            typeof(EnumConverter),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_EventManager(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            196, "EventManager",
            typeof(EventManager),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_EventSetter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            197, "EventSetter",
            typeof(EventSetter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new EventSetter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_EventTrigger(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            198, "EventTrigger",
            typeof(EventTrigger),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new EventTrigger(); },
            ContentPropertyName = "Actions"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Expander(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            199, "Expander",
            typeof(Expander),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Expander(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Expression(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            200, "Expression",
            typeof(Expression),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(ExpressionConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ExpressionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            201, "ExpressionConverter",
            typeof(ExpressionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ExpressionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Figure(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            202, "Figure",
            typeof(Figure),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Figure(); },
            ContentPropertyName = "Blocks",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FigureLength(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            203, "FigureLength",
            typeof(FigureLength),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FigureLength(); },
            TypeConverterType = typeof(FigureLengthConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FigureLengthConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            204, "FigureLengthConverter",
            typeof(FigureLengthConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FigureLengthConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FixedDocument(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            205, "FixedDocument",
            typeof(FixedDocument),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FixedDocument(); },
            ContentPropertyName = "Pages",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FixedDocumentSequence(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            206, "FixedDocumentSequence",
            typeof(FixedDocumentSequence),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FixedDocumentSequence(); },
            ContentPropertyName = "References",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FixedPage(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            207, "FixedPage",
            typeof(FixedPage),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FixedPage(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Floater(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            208, "Floater",
            typeof(Floater),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Floater(); },
            ContentPropertyName = "Blocks",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FlowDocument(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            209, "FlowDocument",
            typeof(FlowDocument),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FlowDocument(); },
            ContentPropertyName = "Blocks",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FlowDocumentPageViewer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            210, "FlowDocumentPageViewer",
            typeof(FlowDocumentPageViewer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FlowDocumentPageViewer(); },
            ContentPropertyName = "Document",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FlowDocumentReader(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            211, "FlowDocumentReader",
            typeof(FlowDocumentReader),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FlowDocumentReader(); },
            ContentPropertyName = "Document",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FlowDocumentScrollViewer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            212, "FlowDocumentScrollViewer",
            typeof(FlowDocumentScrollViewer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FlowDocumentScrollViewer(); },
            ContentPropertyName = "Document",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FocusManager(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            213, "FocusManager",
            typeof(FocusManager),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FontFamily(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            214, "FontFamily",
            typeof(FontFamily),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FontFamily(); },
            TypeConverterType = typeof(FontFamilyConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FontFamilyConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            215, "FontFamilyConverter",
            typeof(FontFamilyConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FontFamilyConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FontSizeConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            216, "FontSizeConverter",
            typeof(FontSizeConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FontSizeConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FontStretch(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            217, "FontStretch",
            typeof(FontStretch),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FontStretch(); },
            TypeConverterType = typeof(FontStretchConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FontStretchConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            218, "FontStretchConverter",
            typeof(FontStretchConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FontStretchConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FontStyle(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            219, "FontStyle",
            typeof(FontStyle),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FontStyle(); },
            TypeConverterType = typeof(FontStyleConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FontStyleConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            220, "FontStyleConverter",
            typeof(FontStyleConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FontStyleConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FontWeight(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            221, "FontWeight",
            typeof(FontWeight),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FontWeight(); },
            TypeConverterType = typeof(FontWeightConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FontWeightConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            222, "FontWeightConverter",
            typeof(FontWeightConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FontWeightConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FormatConvertedBitmap(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            223, "FormatConvertedBitmap",
            typeof(FormatConvertedBitmap),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FormatConvertedBitmap(); },
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Frame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            224, "Frame",
            typeof(Frame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Frame(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FrameworkContentElement(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            225, "FrameworkContentElement",
            typeof(FrameworkContentElement),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FrameworkContentElement(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FrameworkElement(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            226, "FrameworkElement",
            typeof(FrameworkElement),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FrameworkElement(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FrameworkElementFactory(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            227, "FrameworkElementFactory",
            typeof(FrameworkElementFactory),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FrameworkElementFactory(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FrameworkPropertyMetadata(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            228, "FrameworkPropertyMetadata",
            typeof(FrameworkPropertyMetadata),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FrameworkPropertyMetadata(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FrameworkPropertyMetadataOptions(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            229, "FrameworkPropertyMetadataOptions",
            typeof(FrameworkPropertyMetadataOptions),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new FrameworkPropertyMetadataOptions(); },
            TypeConverterType = typeof(FrameworkPropertyMetadataOptions)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FrameworkRichTextComposition(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            230, "FrameworkRichTextComposition",
            typeof(FrameworkRichTextComposition),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FrameworkTemplate(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            231, "FrameworkTemplate",
            typeof(FrameworkTemplate),
            isBamlType, useV3Rules)
        {
            ContentPropertyName = "Template"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_FrameworkTextComposition(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            232, "FrameworkTextComposition",
            typeof(FrameworkTextComposition),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Freezable(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            233, "Freezable",
            typeof(Freezable),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GeneralTransform(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            234, "GeneralTransform",
            typeof(GeneralTransform),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GeneralTransformCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            235, "GeneralTransformCollection",
            typeof(GeneralTransformCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GeneralTransformCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GeneralTransformGroup(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            236, "GeneralTransformGroup",
            typeof(GeneralTransformGroup),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GeneralTransformGroup(); },
            ContentPropertyName = "Children"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Geometry(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            237, "Geometry",
            typeof(Geometry),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(GeometryConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Geometry3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            238, "Geometry3D",
            typeof(Geometry3D),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GeometryCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            239, "GeometryCollection",
            typeof(GeometryCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GeometryCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GeometryConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            240, "GeometryConverter",
            typeof(GeometryConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GeometryConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GeometryDrawing(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            241, "GeometryDrawing",
            typeof(GeometryDrawing),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GeometryDrawing(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GeometryGroup(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            242, "GeometryGroup",
            typeof(GeometryGroup),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GeometryGroup(); },
            ContentPropertyName = "Children",
            TypeConverterType = typeof(GeometryConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GeometryModel3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            243, "GeometryModel3D",
            typeof(GeometryModel3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GeometryModel3D(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GestureRecognizer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            244, "GestureRecognizer",
            typeof(GestureRecognizer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GestureRecognizer(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GifBitmapDecoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            245, "GifBitmapDecoder",
            typeof(GifBitmapDecoder),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GifBitmapEncoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            246, "GifBitmapEncoder",
            typeof(GifBitmapEncoder),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GifBitmapEncoder(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GlyphRun(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            247, "GlyphRun",
            typeof(GlyphRun),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GlyphRun(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GlyphRunDrawing(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            248, "GlyphRunDrawing",
            typeof(GlyphRunDrawing),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GlyphRunDrawing(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GlyphTypeface(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            249, "GlyphTypeface",
            typeof(GlyphTypeface),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GlyphTypeface(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Glyphs(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            250, "Glyphs",
            typeof(Glyphs),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Glyphs(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GradientBrush(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            251, "GradientBrush",
            typeof(GradientBrush),
            isBamlType, useV3Rules)
        {
            ContentPropertyName = "GradientStops",
            TypeConverterType = typeof(BrushConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GradientStop(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            252, "GradientStop",
            typeof(GradientStop),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GradientStop(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GradientStopCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            253, "GradientStopCollection",
            typeof(GradientStopCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GradientStopCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Grid(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            254, "Grid",
            typeof(Grid),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Grid(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GridLength(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            255, "GridLength",
            typeof(GridLength),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GridLength(); },
            TypeConverterType = typeof(GridLengthConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GridLengthConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            256, "GridLengthConverter",
            typeof(GridLengthConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GridLengthConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GridSplitter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            257, "GridSplitter",
            typeof(GridSplitter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GridSplitter(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GridView(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            258, "GridView",
            typeof(GridView),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GridView(); },
            ContentPropertyName = "Columns"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GridViewColumn(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            259, "GridViewColumn",
            typeof(GridViewColumn),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GridViewColumn(); },
            ContentPropertyName = "Header"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GridViewColumnHeader(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            260, "GridViewColumnHeader",
            typeof(GridViewColumnHeader),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GridViewColumnHeader(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GridViewHeaderRowPresenter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            261, "GridViewHeaderRowPresenter",
            typeof(GridViewHeaderRowPresenter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GridViewHeaderRowPresenter(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GridViewRowPresenter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            262, "GridViewRowPresenter",
            typeof(GridViewRowPresenter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GridViewRowPresenter(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GridViewRowPresenterBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            263, "GridViewRowPresenterBase",
            typeof(GridViewRowPresenterBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GroupBox(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            264, "GroupBox",
            typeof(GroupBox),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GroupBox(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GroupItem(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            265, "GroupItem",
            typeof(GroupItem),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GroupItem(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Guid(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            266, "Guid",
            typeof(Guid),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Guid(); },
            TypeConverterType = typeof(GuidConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GuidConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            267, "GuidConverter",
            typeof(GuidConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GuidConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_GuidelineSet(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            268, "GuidelineSet",
            typeof(GuidelineSet),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new GuidelineSet(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_HeaderedContentControl(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            269, "HeaderedContentControl",
            typeof(HeaderedContentControl),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new HeaderedContentControl(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_HeaderedItemsControl(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            270, "HeaderedItemsControl",
            typeof(HeaderedItemsControl),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new HeaderedItemsControl(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_HierarchicalDataTemplate(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            271, "HierarchicalDataTemplate",
            typeof(HierarchicalDataTemplate),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new HierarchicalDataTemplate(); },
            ContentPropertyName = "Template",
            DictionaryKeyPropertyName = "DataTemplateKey"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_HostVisual(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            272, "HostVisual",
            typeof(HostVisual),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new HostVisual(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Hyperlink(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            273, "Hyperlink",
            typeof(Hyperlink),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Hyperlink(); },
            ContentPropertyName = "Inlines",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_IAddChild(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            274, "IAddChild",
            typeof(IAddChild),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_IAddChildInternal(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            275, "IAddChildInternal",
            typeof(IAddChildInternal),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ICommand(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            276, "ICommand",
            typeof(ICommand),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(CommandConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_IComponentConnector(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            277, "IComponentConnector",
            typeof(IComponentConnector),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_INameScope(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            278, "INameScope",
            typeof(INameScope),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_IStyleConnector(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            279, "IStyleConnector",
            typeof(IStyleConnector),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_IconBitmapDecoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            280, "IconBitmapDecoder",
            typeof(IconBitmapDecoder),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Image(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            281, "Image",
            typeof(Image),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Image(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ImageBrush(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            282, "ImageBrush",
            typeof(ImageBrush),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ImageBrush(); },
            TypeConverterType = typeof(BrushConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ImageDrawing(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            283, "ImageDrawing",
            typeof(ImageDrawing),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ImageDrawing(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ImageMetadata(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            284, "ImageMetadata",
            typeof(ImageMetadata),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ImageSource(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            285, "ImageSource",
            typeof(ImageSource),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ImageSourceConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            286, "ImageSourceConverter",
            typeof(ImageSourceConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ImageSourceConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InPlaceBitmapMetadataWriter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            287, "InPlaceBitmapMetadataWriter",
            typeof(InPlaceBitmapMetadataWriter),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InkCanvas(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            288, "InkCanvas",
            typeof(InkCanvas),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new InkCanvas(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InkPresenter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            289, "InkPresenter",
            typeof(InkPresenter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new InkPresenter(); },
            ContentPropertyName = "Child",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Inline(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            290, "Inline",
            typeof(Inline),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InlineCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            291, "InlineCollection",
            typeof(InlineCollection),
            isBamlType, useV3Rules)
        {
            WhitespaceSignificantCollection = true,
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InlineUIContainer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            292, "InlineUIContainer",
            typeof(InlineUIContainer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new InlineUIContainer(); },
            ContentPropertyName = "Child",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InputBinding(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            293, "InputBinding",
            typeof(InputBinding),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InputDevice(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            294, "InputDevice",
            typeof(InputDevice),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InputLanguageManager(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            295, "InputLanguageManager",
            typeof(InputLanguageManager),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InputManager(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            296, "InputManager",
            typeof(InputManager),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InputMethod(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            297, "InputMethod",
            typeof(InputMethod),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InputScope(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            298, "InputScope",
            typeof(InputScope),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new InputScope(); },
            TypeConverterType = typeof(InputScopeConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InputScopeConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            299, "InputScopeConverter",
            typeof(InputScopeConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new InputScopeConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InputScopeName(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            300, "InputScopeName",
            typeof(InputScopeName),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new InputScopeName(); },
            ContentPropertyName = "NameValue",
            TypeConverterType = typeof(InputScopeNameConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InputScopeNameConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            301, "InputScopeNameConverter",
            typeof(InputScopeNameConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new InputScopeNameConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int16(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            302, "Int16",
            typeof(short),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new short(); },
            TypeConverterType = typeof(Int16Converter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int16Animation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            303, "Int16Animation",
            typeof(Int16Animation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int16Animation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int16AnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            304, "Int16AnimationBase",
            typeof(Int16AnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int16AnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            305, "Int16AnimationUsingKeyFrames",
            typeof(Int16AnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int16AnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int16Converter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            306, "Int16Converter",
            typeof(Int16Converter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int16Converter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int16KeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            307, "Int16KeyFrame",
            typeof(Int16KeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int16KeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            308, "Int16KeyFrameCollection",
            typeof(Int16KeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int16KeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int32(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            309, "Int32",
            typeof(int),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new int(); },
            TypeConverterType = typeof(Int32Converter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int32Animation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            310, "Int32Animation",
            typeof(Int32Animation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int32Animation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int32AnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            311, "Int32AnimationBase",
            typeof(Int32AnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int32AnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            312, "Int32AnimationUsingKeyFrames",
            typeof(Int32AnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int32AnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int32Collection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            313, "Int32Collection",
            typeof(Int32Collection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int32Collection(); },
            TypeConverterType = typeof(Int32CollectionConverter),
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int32CollectionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            314, "Int32CollectionConverter",
            typeof(Int32CollectionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int32CollectionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int32Converter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            315, "Int32Converter",
            typeof(Int32Converter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int32Converter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int32KeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            316, "Int32KeyFrame",
            typeof(Int32KeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int32KeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            317, "Int32KeyFrameCollection",
            typeof(Int32KeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int32KeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int32Rect(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            318, "Int32Rect",
            typeof(Int32Rect),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int32Rect(); },
            TypeConverterType = typeof(Int32RectConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int32RectConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            319, "Int32RectConverter",
            typeof(Int32RectConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int32RectConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int64(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            320, "Int64",
            typeof(long),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new long(); },
            TypeConverterType = typeof(Int64Converter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int64Animation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            321, "Int64Animation",
            typeof(Int64Animation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int64Animation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int64AnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            322, "Int64AnimationBase",
            typeof(Int64AnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int64AnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            323, "Int64AnimationUsingKeyFrames",
            typeof(Int64AnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int64AnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int64Converter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            324, "Int64Converter",
            typeof(Int64Converter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int64Converter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int64KeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            325, "Int64KeyFrame",
            typeof(Int64KeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Int64KeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            326, "Int64KeyFrameCollection",
            typeof(Int64KeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Int64KeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Italic(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            327, "Italic",
            typeof(Italic),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Italic(); },
            ContentPropertyName = "Inlines",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ItemCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            328, "ItemCollection",
            typeof(ItemCollection),
            isBamlType, useV3Rules)
        {
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ItemsControl(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            329, "ItemsControl",
            typeof(ItemsControl),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ItemsControl(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ItemsPanelTemplate(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            330, "ItemsPanelTemplate",
            typeof(ItemsPanelTemplate),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ItemsPanelTemplate(); },
            ContentPropertyName = "Template"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ItemsPresenter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            331, "ItemsPresenter",
            typeof(ItemsPresenter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ItemsPresenter(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_JournalEntry(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            332, "JournalEntry",
            typeof(JournalEntry),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_JournalEntryListConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            333, "JournalEntryListConverter",
            typeof(JournalEntryListConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new JournalEntryListConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_JournalEntryUnifiedViewConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            334, "JournalEntryUnifiedViewConverter",
            typeof(JournalEntryUnifiedViewConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new JournalEntryUnifiedViewConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_JpegBitmapDecoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            335, "JpegBitmapDecoder",
            typeof(JpegBitmapDecoder),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_JpegBitmapEncoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            336, "JpegBitmapEncoder",
            typeof(JpegBitmapEncoder),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new JpegBitmapEncoder(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_KeyBinding(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            337, "KeyBinding",
            typeof(KeyBinding),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new KeyBinding(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_KeyConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            338, "KeyConverter",
            typeof(KeyConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new KeyConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_KeyGesture(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            339, "KeyGesture",
            typeof(KeyGesture),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(KeyGestureConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_KeyGestureConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            340, "KeyGestureConverter",
            typeof(KeyGestureConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new KeyGestureConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_KeySpline(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            341, "KeySpline",
            typeof(KeySpline),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new KeySpline(); },
            TypeConverterType = typeof(KeySplineConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_KeySplineConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            342, "KeySplineConverter",
            typeof(KeySplineConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new KeySplineConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_KeyTime(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            343, "KeyTime",
            typeof(KeyTime),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new KeyTime(); },
            TypeConverterType = typeof(KeyTimeConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_KeyTimeConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            344, "KeyTimeConverter",
            typeof(KeyTimeConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new KeyTimeConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_KeyboardDevice(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            345, "KeyboardDevice",
            typeof(KeyboardDevice),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Label(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            346, "Label",
            typeof(Label),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Label(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LateBoundBitmapDecoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            347, "LateBoundBitmapDecoder",
            typeof(LateBoundBitmapDecoder),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LengthConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            348, "LengthConverter",
            typeof(LengthConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LengthConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Light(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            349, "Light",
            typeof(Light),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Line(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            350, "Line",
            typeof(Line),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Line(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LineBreak(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            351, "LineBreak",
            typeof(LineBreak),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LineBreak(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LineGeometry(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            352, "LineGeometry",
            typeof(LineGeometry),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LineGeometry(); },
            TypeConverterType = typeof(GeometryConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LineSegment(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            353, "LineSegment",
            typeof(LineSegment),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LineSegment(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearByteKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            354, "LinearByteKeyFrame",
            typeof(LinearByteKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearByteKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearColorKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            355, "LinearColorKeyFrame",
            typeof(LinearColorKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearColorKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearDecimalKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            356, "LinearDecimalKeyFrame",
            typeof(LinearDecimalKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearDecimalKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearDoubleKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            357, "LinearDoubleKeyFrame",
            typeof(LinearDoubleKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearDoubleKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearGradientBrush(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            358, "LinearGradientBrush",
            typeof(LinearGradientBrush),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearGradientBrush(); },
            ContentPropertyName = "GradientStops",
            TypeConverterType = typeof(BrushConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearInt16KeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            359, "LinearInt16KeyFrame",
            typeof(LinearInt16KeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearInt16KeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearInt32KeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            360, "LinearInt32KeyFrame",
            typeof(LinearInt32KeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearInt32KeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearInt64KeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            361, "LinearInt64KeyFrame",
            typeof(LinearInt64KeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearInt64KeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearPoint3DKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            362, "LinearPoint3DKeyFrame",
            typeof(LinearPoint3DKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearPoint3DKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearPointKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            363, "LinearPointKeyFrame",
            typeof(LinearPointKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearPointKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearQuaternionKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            364, "LinearQuaternionKeyFrame",
            typeof(LinearQuaternionKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearQuaternionKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearRectKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            365, "LinearRectKeyFrame",
            typeof(LinearRectKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearRectKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearRotation3DKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            366, "LinearRotation3DKeyFrame",
            typeof(LinearRotation3DKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearRotation3DKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearSingleKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            367, "LinearSingleKeyFrame",
            typeof(LinearSingleKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearSingleKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearSizeKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            368, "LinearSizeKeyFrame",
            typeof(LinearSizeKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearSizeKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearThicknessKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            369, "LinearThicknessKeyFrame",
            typeof(LinearThicknessKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearThicknessKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearVector3DKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            370, "LinearVector3DKeyFrame",
            typeof(LinearVector3DKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearVector3DKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LinearVectorKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            371, "LinearVectorKeyFrame",
            typeof(LinearVectorKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new LinearVectorKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_List(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            372, "List",
            typeof(List),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new List(); },
            ContentPropertyName = "ListItems",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ListBox(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            373, "ListBox",
            typeof(ListBox),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ListBox(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ListBoxItem(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            374, "ListBoxItem",
            typeof(ListBoxItem),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ListBoxItem(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ListCollectionView(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            375, "ListCollectionView",
            typeof(ListCollectionView),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ListItem(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            376, "ListItem",
            typeof(ListItem),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ListItem(); },
            ContentPropertyName = "Blocks",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ListView(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            377, "ListView",
            typeof(ListView),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ListView(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ListViewItem(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            378, "ListViewItem",
            typeof(ListViewItem),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ListViewItem(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Localization(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            379, "Localization",
            typeof(Localization),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_LostFocusEventManager(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            380, "LostFocusEventManager",
            typeof(LostFocusEventManager),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MarkupExtension(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            381, "MarkupExtension",
            typeof(MarkupExtension),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Material(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            382, "Material",
            typeof(Material),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MaterialCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            383, "MaterialCollection",
            typeof(MaterialCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MaterialCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MaterialGroup(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            384, "MaterialGroup",
            typeof(MaterialGroup),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MaterialGroup(); },
            ContentPropertyName = "Children"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Matrix(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            385, "Matrix",
            typeof(Matrix),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Matrix(); },
            TypeConverterType = typeof(MatrixConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Matrix3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            386, "Matrix3D",
            typeof(Matrix3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Matrix3D(); },
            TypeConverterType = typeof(Matrix3DConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Matrix3DConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            387, "Matrix3DConverter",
            typeof(Matrix3DConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Matrix3DConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MatrixAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            388, "MatrixAnimationBase",
            typeof(MatrixAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MatrixAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            389, "MatrixAnimationUsingKeyFrames",
            typeof(MatrixAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MatrixAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MatrixAnimationUsingPath(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            390, "MatrixAnimationUsingPath",
            typeof(MatrixAnimationUsingPath),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MatrixAnimationUsingPath(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MatrixCamera(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            391, "MatrixCamera",
            typeof(MatrixCamera),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MatrixCamera(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MatrixConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            392, "MatrixConverter",
            typeof(MatrixConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MatrixConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MatrixKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            393, "MatrixKeyFrame",
            typeof(MatrixKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MatrixKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            394, "MatrixKeyFrameCollection",
            typeof(MatrixKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MatrixKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MatrixTransform(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            395, "MatrixTransform",
            typeof(MatrixTransform),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MatrixTransform(); },
            TypeConverterType = typeof(TransformConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MatrixTransform3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            396, "MatrixTransform3D",
            typeof(MatrixTransform3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MatrixTransform3D(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MediaClock(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            397, "MediaClock",
            typeof(MediaClock),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MediaElement(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            398, "MediaElement",
            typeof(MediaElement),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MediaElement(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MediaPlayer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            399, "MediaPlayer",
            typeof(MediaPlayer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MediaPlayer(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MediaTimeline(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            400, "MediaTimeline",
            typeof(MediaTimeline),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MediaTimeline(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Menu(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            401, "Menu",
            typeof(Menu),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Menu(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MenuBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            402, "MenuBase",
            typeof(MenuBase),
            isBamlType, useV3Rules)
        {
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MenuItem(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            403, "MenuItem",
            typeof(MenuItem),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MenuItem(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MenuScrollingVisibilityConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            404, "MenuScrollingVisibilityConverter",
            typeof(MenuScrollingVisibilityConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MenuScrollingVisibilityConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MeshGeometry3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            405, "MeshGeometry3D",
            typeof(MeshGeometry3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MeshGeometry3D(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Model3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            406, "Model3D",
            typeof(Model3D),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Model3DCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            407, "Model3DCollection",
            typeof(Model3DCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Model3DCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Model3DGroup(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            408, "Model3DGroup",
            typeof(Model3DGroup),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Model3DGroup(); },
            ContentPropertyName = "Children"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ModelVisual3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            409, "ModelVisual3D",
            typeof(ModelVisual3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ModelVisual3D(); },
            ContentPropertyName = "Children"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ModifierKeysConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            410, "ModifierKeysConverter",
            typeof(ModifierKeysConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ModifierKeysConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MouseActionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            411, "MouseActionConverter",
            typeof(MouseActionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MouseActionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MouseBinding(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            412, "MouseBinding",
            typeof(MouseBinding),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MouseBinding(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MouseDevice(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            413, "MouseDevice",
            typeof(MouseDevice),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MouseGesture(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            414, "MouseGesture",
            typeof(MouseGesture),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MouseGesture(); },
            TypeConverterType = typeof(MouseGestureConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MouseGestureConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            415, "MouseGestureConverter",
            typeof(MouseGestureConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MouseGestureConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MultiBinding(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            416, "MultiBinding",
            typeof(MultiBinding),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MultiBinding(); },
            ContentPropertyName = "Bindings"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MultiBindingExpression(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            417, "MultiBindingExpression",
            typeof(MultiBindingExpression),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(ExpressionConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MultiDataTrigger(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            418, "MultiDataTrigger",
            typeof(MultiDataTrigger),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MultiDataTrigger(); },
            ContentPropertyName = "Setters"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_MultiTrigger(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            419, "MultiTrigger",
            typeof(MultiTrigger),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MultiTrigger(); },
            ContentPropertyName = "Setters"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_NameScope(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            420, "NameScope",
            typeof(NameScope),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new NameScope(); },
            CollectionKind = XamlCollectionKind.Dictionary
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_NavigationWindow(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            421, "NavigationWindow",
            typeof(NavigationWindow),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new NavigationWindow(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_NullExtension(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            422, "NullExtension",
            typeof(NullExtension),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new NullExtension(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_NullableBoolConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            423, "NullableBoolConverter",
            typeof(NullableBoolConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new NullableBoolConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_NullableConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            424, "NullableConverter",
            typeof(NullableConverter),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_NumberSubstitution(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            425, "NumberSubstitution",
            typeof(NumberSubstitution),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new NumberSubstitution(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Object(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            426, "Object",
            typeof(object),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new object(); },
            HasSpecialValueConverter = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ObjectAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            427, "ObjectAnimationBase",
            typeof(ObjectAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ObjectAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            428, "ObjectAnimationUsingKeyFrames",
            typeof(ObjectAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ObjectAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ObjectDataProvider(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            429, "ObjectDataProvider",
            typeof(ObjectDataProvider),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ObjectDataProvider(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ObjectKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            430, "ObjectKeyFrame",
            typeof(ObjectKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ObjectKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            431, "ObjectKeyFrameCollection",
            typeof(ObjectKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ObjectKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_OrthographicCamera(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            432, "OrthographicCamera",
            typeof(OrthographicCamera),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new OrthographicCamera(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_OuterGlowBitmapEffect(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            433, "OuterGlowBitmapEffect",
            typeof(OuterGlowBitmapEffect),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new OuterGlowBitmapEffect(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Page(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            434, "Page",
            typeof(Page),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Page(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PageContent(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            435, "PageContent",
            typeof(PageContent),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PageContent(); },
            ContentPropertyName = "Child",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PageFunctionBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            436, "PageFunctionBase",
            typeof(PageFunctionBase),
            isBamlType, useV3Rules)
        {
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Panel(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            437, "Panel",
            typeof(Panel),
            isBamlType, useV3Rules)
        {
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Paragraph(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            438, "Paragraph",
            typeof(Paragraph),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Paragraph(); },
            ContentPropertyName = "Inlines",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ParallelTimeline(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            439, "ParallelTimeline",
            typeof(ParallelTimeline),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ParallelTimeline(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ParserContext(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            440, "ParserContext",
            typeof(ParserContext),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ParserContext(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PasswordBox(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            441, "PasswordBox",
            typeof(PasswordBox),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PasswordBox(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Path(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            442, "Path",
            typeof(Path),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Path(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PathFigure(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            443, "PathFigure",
            typeof(PathFigure),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PathFigure(); },
            ContentPropertyName = "Segments"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PathFigureCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            444, "PathFigureCollection",
            typeof(PathFigureCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PathFigureCollection(); },
            TypeConverterType = typeof(PathFigureCollectionConverter),
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PathFigureCollectionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            445, "PathFigureCollectionConverter",
            typeof(PathFigureCollectionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PathFigureCollectionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PathGeometry(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            446, "PathGeometry",
            typeof(PathGeometry),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PathGeometry(); },
            ContentPropertyName = "Figures",
            TypeConverterType = typeof(GeometryConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PathSegment(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            447, "PathSegment",
            typeof(PathSegment),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PathSegmentCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            448, "PathSegmentCollection",
            typeof(PathSegmentCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PathSegmentCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PauseStoryboard(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            449, "PauseStoryboard",
            typeof(PauseStoryboard),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PauseStoryboard(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Pen(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            450, "Pen",
            typeof(Pen),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Pen(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PerspectiveCamera(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            451, "PerspectiveCamera",
            typeof(PerspectiveCamera),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PerspectiveCamera(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PixelFormat(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            452, "PixelFormat",
            typeof(PixelFormat),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PixelFormat(); },
            TypeConverterType = typeof(PixelFormatConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PixelFormatConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            453, "PixelFormatConverter",
            typeof(PixelFormatConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PixelFormatConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PngBitmapDecoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            454, "PngBitmapDecoder",
            typeof(PngBitmapDecoder),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PngBitmapEncoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            455, "PngBitmapEncoder",
            typeof(PngBitmapEncoder),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PngBitmapEncoder(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Point(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            456, "Point",
            typeof(Point),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Point(); },
            TypeConverterType = typeof(PointConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Point3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            457, "Point3D",
            typeof(Point3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Point3D(); },
            TypeConverterType = typeof(Point3DConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Point3DAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            458, "Point3DAnimation",
            typeof(Point3DAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Point3DAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Point3DAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            459, "Point3DAnimationBase",
            typeof(Point3DAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Point3DAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            460, "Point3DAnimationUsingKeyFrames",
            typeof(Point3DAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Point3DAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Point3DCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            461, "Point3DCollection",
            typeof(Point3DCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Point3DCollection(); },
            TypeConverterType = typeof(Point3DCollectionConverter),
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Point3DCollectionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            462, "Point3DCollectionConverter",
            typeof(Point3DCollectionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Point3DCollectionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Point3DConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            463, "Point3DConverter",
            typeof(Point3DConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Point3DConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Point3DKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            464, "Point3DKeyFrame",
            typeof(Point3DKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Point3DKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            465, "Point3DKeyFrameCollection",
            typeof(Point3DKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Point3DKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Point4D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            466, "Point4D",
            typeof(Point4D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Point4D(); },
            TypeConverterType = typeof(Point4DConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Point4DConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            467, "Point4DConverter",
            typeof(Point4DConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Point4DConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PointAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            468, "PointAnimation",
            typeof(PointAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PointAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PointAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            469, "PointAnimationBase",
            typeof(PointAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PointAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            470, "PointAnimationUsingKeyFrames",
            typeof(PointAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PointAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PointAnimationUsingPath(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            471, "PointAnimationUsingPath",
            typeof(PointAnimationUsingPath),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PointAnimationUsingPath(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PointCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            472, "PointCollection",
            typeof(PointCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PointCollection(); },
            TypeConverterType = typeof(PointCollectionConverter),
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PointCollectionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            473, "PointCollectionConverter",
            typeof(PointCollectionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PointCollectionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PointConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            474, "PointConverter",
            typeof(PointConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PointConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PointIListConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            475, "PointIListConverter",
            typeof(PointIListConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PointIListConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PointKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            476, "PointKeyFrame",
            typeof(PointKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PointKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            477, "PointKeyFrameCollection",
            typeof(PointKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PointKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PointLight(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            478, "PointLight",
            typeof(PointLight),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PointLight(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PointLightBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            479, "PointLightBase",
            typeof(PointLightBase),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PolyBezierSegment(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            480, "PolyBezierSegment",
            typeof(PolyBezierSegment),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PolyBezierSegment(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PolyLineSegment(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            481, "PolyLineSegment",
            typeof(PolyLineSegment),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PolyLineSegment(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PolyQuadraticBezierSegment(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            482, "PolyQuadraticBezierSegment",
            typeof(PolyQuadraticBezierSegment),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PolyQuadraticBezierSegment(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Polygon(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            483, "Polygon",
            typeof(Polygon),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Polygon(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Polyline(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            484, "Polyline",
            typeof(Polyline),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Polyline(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Popup(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            485, "Popup",
            typeof(Popup),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Popup(); },
            ContentPropertyName = "Child",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PresentationSource(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            486, "PresentationSource",
            typeof(PresentationSource),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PriorityBinding(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            487, "PriorityBinding",
            typeof(PriorityBinding),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PriorityBinding(); },
            ContentPropertyName = "Bindings"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PriorityBindingExpression(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            488, "PriorityBindingExpression",
            typeof(PriorityBindingExpression),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(ExpressionConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ProgressBar(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            489, "ProgressBar",
            typeof(ProgressBar),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ProgressBar(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ProjectionCamera(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            490, "ProjectionCamera",
            typeof(ProjectionCamera),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PropertyPath(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            491, "PropertyPath",
            typeof(PropertyPath),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(PropertyPathConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PropertyPathConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            492, "PropertyPathConverter",
            typeof(PropertyPathConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PropertyPathConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_QuadraticBezierSegment(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            493, "QuadraticBezierSegment",
            typeof(QuadraticBezierSegment),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new QuadraticBezierSegment(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Quaternion(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            494, "Quaternion",
            typeof(Quaternion),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Quaternion(); },
            TypeConverterType = typeof(QuaternionConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_QuaternionAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            495, "QuaternionAnimation",
            typeof(QuaternionAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new QuaternionAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_QuaternionAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            496, "QuaternionAnimationBase",
            typeof(QuaternionAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_QuaternionAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            497, "QuaternionAnimationUsingKeyFrames",
            typeof(QuaternionAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new QuaternionAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_QuaternionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            498, "QuaternionConverter",
            typeof(QuaternionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new QuaternionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_QuaternionKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            499, "QuaternionKeyFrame",
            typeof(QuaternionKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_QuaternionKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            500, "QuaternionKeyFrameCollection",
            typeof(QuaternionKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new QuaternionKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_QuaternionRotation3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            501, "QuaternionRotation3D",
            typeof(QuaternionRotation3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new QuaternionRotation3D(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RadialGradientBrush(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            502, "RadialGradientBrush",
            typeof(RadialGradientBrush),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RadialGradientBrush(); },
            ContentPropertyName = "GradientStops",
            TypeConverterType = typeof(BrushConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RadioButton(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            503, "RadioButton",
            typeof(RadioButton),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RadioButton(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RangeBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            504, "RangeBase",
            typeof(RangeBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Rect(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            505, "Rect",
            typeof(Rect),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Rect(); },
            TypeConverterType = typeof(RectConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Rect3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            506, "Rect3D",
            typeof(Rect3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Rect3D(); },
            TypeConverterType = typeof(Rect3DConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Rect3DConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            507, "Rect3DConverter",
            typeof(Rect3DConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Rect3DConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RectAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            508, "RectAnimation",
            typeof(RectAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RectAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RectAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            509, "RectAnimationBase",
            typeof(RectAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RectAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            510, "RectAnimationUsingKeyFrames",
            typeof(RectAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RectAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RectConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            511, "RectConverter",
            typeof(RectConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RectConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RectKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            512, "RectKeyFrame",
            typeof(RectKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RectKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            513, "RectKeyFrameCollection",
            typeof(RectKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RectKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Rectangle(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            514, "Rectangle",
            typeof(Rectangle),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Rectangle(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RectangleGeometry(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            515, "RectangleGeometry",
            typeof(RectangleGeometry),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RectangleGeometry(); },
            TypeConverterType = typeof(GeometryConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RelativeSource(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            516, "RelativeSource",
            typeof(RelativeSource),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RelativeSource(); }
        };
        bamlType.Constructors.Add(1, new Baml6ConstructorInfo(
            new List<Type> { typeof(RelativeSourceMode) },
            delegate(object[] arguments)
            {
                return new RelativeSource(
                    (RelativeSourceMode)arguments[0]);
            }));
        bamlType.Constructors.Add(3, new Baml6ConstructorInfo(
            new List<Type> { typeof(RelativeSourceMode), typeof(Type), typeof(int) },
            delegate(object[] arguments)
            {
                return new RelativeSource(
                    (RelativeSourceMode)arguments[0],
                    (Type)arguments[1],
                    (int)arguments[2]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RemoveStoryboard(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            517, "RemoveStoryboard",
            typeof(RemoveStoryboard),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RemoveStoryboard(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RenderOptions(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            518, "RenderOptions",
            typeof(RenderOptions),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RenderTargetBitmap(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            519, "RenderTargetBitmap",
            typeof(RenderTargetBitmap),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RepeatBehavior(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            520, "RepeatBehavior",
            typeof(RepeatBehavior),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RepeatBehavior(); },
            TypeConverterType = typeof(RepeatBehaviorConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RepeatBehaviorConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            521, "RepeatBehaviorConverter",
            typeof(RepeatBehaviorConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RepeatBehaviorConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RepeatButton(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            522, "RepeatButton",
            typeof(RepeatButton),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RepeatButton(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ResizeGrip(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            523, "ResizeGrip",
            typeof(ResizeGrip),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ResizeGrip(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ResourceDictionary(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            524, "ResourceDictionary",
            typeof(ResourceDictionary),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ResourceDictionary(); },
            IsUsableDuringInit = true,
            CollectionKind = XamlCollectionKind.Dictionary
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ResourceKey(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            525, "ResourceKey",
            typeof(ResourceKey),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ResumeStoryboard(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            526, "ResumeStoryboard",
            typeof(ResumeStoryboard),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ResumeStoryboard(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RichTextBox(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            527, "RichTextBox",
            typeof(RichTextBox),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RichTextBox(); },
            ContentPropertyName = "Document",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RotateTransform(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            528, "RotateTransform",
            typeof(RotateTransform),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RotateTransform(); },
            TypeConverterType = typeof(TransformConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RotateTransform3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            529, "RotateTransform3D",
            typeof(RotateTransform3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RotateTransform3D(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Rotation3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            530, "Rotation3D",
            typeof(Rotation3D),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Rotation3DAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            531, "Rotation3DAnimation",
            typeof(Rotation3DAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Rotation3DAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Rotation3DAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            532, "Rotation3DAnimationBase",
            typeof(Rotation3DAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Rotation3DAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            533, "Rotation3DAnimationUsingKeyFrames",
            typeof(Rotation3DAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Rotation3DAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Rotation3DKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            534, "Rotation3DKeyFrame",
            typeof(Rotation3DKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Rotation3DKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            535, "Rotation3DKeyFrameCollection",
            typeof(Rotation3DKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Rotation3DKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RoutedCommand(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            536, "RoutedCommand",
            typeof(RoutedCommand),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RoutedCommand(); },
            TypeConverterType = typeof(CommandConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RoutedEvent(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            537, "RoutedEvent",
            typeof(RoutedEvent),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(RoutedEventConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RoutedEventConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            538, "RoutedEventConverter",
            typeof(RoutedEventConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RoutedEventConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RoutedUICommand(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            539, "RoutedUICommand",
            typeof(RoutedUICommand),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RoutedUICommand(); },
            TypeConverterType = typeof(CommandConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RoutingStrategy(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            540, "RoutingStrategy",
            typeof(RoutingStrategy),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RoutingStrategy(); },
            TypeConverterType = typeof(RoutingStrategy)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RowDefinition(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            541, "RowDefinition",
            typeof(RowDefinition),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RowDefinition(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Run(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            542, "Run",
            typeof(Run),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Run(); },
            ContentPropertyName = "Text",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RuntimeNamePropertyAttribute(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            543, "RuntimeNamePropertyAttribute",
            typeof(Markup.RuntimeNamePropertyAttribute),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SByte(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            544, "SByte",
            typeof(sbyte),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new sbyte(); },
            TypeConverterType = typeof(SByteConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SByteConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            545, "SByteConverter",
            typeof(SByteConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SByteConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ScaleTransform(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            546, "ScaleTransform",
            typeof(ScaleTransform),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ScaleTransform(); },
            TypeConverterType = typeof(TransformConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ScaleTransform3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            547, "ScaleTransform3D",
            typeof(ScaleTransform3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ScaleTransform3D(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ScrollBar(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            548, "ScrollBar",
            typeof(ScrollBar),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ScrollBar(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ScrollContentPresenter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            549, "ScrollContentPresenter",
            typeof(ScrollContentPresenter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ScrollContentPresenter(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ScrollViewer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            550, "ScrollViewer",
            typeof(ScrollViewer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ScrollViewer(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Section(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            551, "Section",
            typeof(Section),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Section(); },
            ContentPropertyName = "Blocks",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SeekStoryboard(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            552, "SeekStoryboard",
            typeof(SeekStoryboard),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SeekStoryboard(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Selector(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            553, "Selector",
            typeof(Selector),
            isBamlType, useV3Rules)
        {
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Separator(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            554, "Separator",
            typeof(Separator),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Separator(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SetStoryboardSpeedRatio(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            555, "SetStoryboardSpeedRatio",
            typeof(SetStoryboardSpeedRatio),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SetStoryboardSpeedRatio(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Setter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            556, "Setter",
            typeof(Setter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Setter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SetterBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            557, "SetterBase",
            typeof(SetterBase),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Shape(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            558, "Shape",
            typeof(Shape),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Single(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            559, "Single",
            typeof(float),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new float(); },
            TypeConverterType = typeof(SingleConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SingleAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            560, "SingleAnimation",
            typeof(SingleAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SingleAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SingleAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            561, "SingleAnimationBase",
            typeof(SingleAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SingleAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            562, "SingleAnimationUsingKeyFrames",
            typeof(SingleAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SingleAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SingleConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            563, "SingleConverter",
            typeof(SingleConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SingleConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SingleKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            564, "SingleKeyFrame",
            typeof(SingleKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SingleKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            565, "SingleKeyFrameCollection",
            typeof(SingleKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SingleKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Size(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            566, "Size",
            typeof(Size),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Size(); },
            TypeConverterType = typeof(SizeConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Size3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            567, "Size3D",
            typeof(Size3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Size3D(); },
            TypeConverterType = typeof(Size3DConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Size3DConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            568, "Size3DConverter",
            typeof(Size3DConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Size3DConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SizeAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            569, "SizeAnimation",
            typeof(SizeAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SizeAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SizeAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            570, "SizeAnimationBase",
            typeof(SizeAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SizeAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            571, "SizeAnimationUsingKeyFrames",
            typeof(SizeAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SizeAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SizeConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            572, "SizeConverter",
            typeof(SizeConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SizeConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SizeKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            573, "SizeKeyFrame",
            typeof(SizeKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SizeKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            574, "SizeKeyFrameCollection",
            typeof(SizeKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SizeKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SkewTransform(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            575, "SkewTransform",
            typeof(SkewTransform),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SkewTransform(); },
            TypeConverterType = typeof(TransformConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SkipStoryboardToFill(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            576, "SkipStoryboardToFill",
            typeof(SkipStoryboardToFill),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SkipStoryboardToFill(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Slider(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            577, "Slider",
            typeof(Slider),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Slider(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SolidColorBrush(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            578, "SolidColorBrush",
            typeof(SolidColorBrush),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SolidColorBrush(); },
            TypeConverterType = typeof(BrushConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SoundPlayerAction(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            579, "SoundPlayerAction",
            typeof(SoundPlayerAction),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SoundPlayerAction(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Span(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            580, "Span",
            typeof(Span),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Span(); },
            ContentPropertyName = "Inlines",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SpecularMaterial(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            581, "SpecularMaterial",
            typeof(SpecularMaterial),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SpecularMaterial(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SpellCheck(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            582, "SpellCheck",
            typeof(SpellCheck),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineByteKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            583, "SplineByteKeyFrame",
            typeof(SplineByteKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineByteKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineColorKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            584, "SplineColorKeyFrame",
            typeof(SplineColorKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineColorKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineDecimalKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            585, "SplineDecimalKeyFrame",
            typeof(SplineDecimalKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineDecimalKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineDoubleKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            586, "SplineDoubleKeyFrame",
            typeof(SplineDoubleKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineDoubleKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineInt16KeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            587, "SplineInt16KeyFrame",
            typeof(SplineInt16KeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineInt16KeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineInt32KeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            588, "SplineInt32KeyFrame",
            typeof(SplineInt32KeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineInt32KeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineInt64KeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            589, "SplineInt64KeyFrame",
            typeof(SplineInt64KeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineInt64KeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplinePoint3DKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            590, "SplinePoint3DKeyFrame",
            typeof(SplinePoint3DKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplinePoint3DKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplinePointKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            591, "SplinePointKeyFrame",
            typeof(SplinePointKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplinePointKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineQuaternionKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            592, "SplineQuaternionKeyFrame",
            typeof(SplineQuaternionKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineQuaternionKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineRectKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            593, "SplineRectKeyFrame",
            typeof(SplineRectKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineRectKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineRotation3DKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            594, "SplineRotation3DKeyFrame",
            typeof(SplineRotation3DKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineRotation3DKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineSingleKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            595, "SplineSingleKeyFrame",
            typeof(SplineSingleKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineSingleKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineSizeKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            596, "SplineSizeKeyFrame",
            typeof(SplineSizeKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineSizeKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineThicknessKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            597, "SplineThicknessKeyFrame",
            typeof(SplineThicknessKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineThicknessKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineVector3DKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            598, "SplineVector3DKeyFrame",
            typeof(SplineVector3DKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineVector3DKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SplineVectorKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            599, "SplineVectorKeyFrame",
            typeof(SplineVectorKeyFrame),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SplineVectorKeyFrame(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SpotLight(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            600, "SpotLight",
            typeof(SpotLight),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SpotLight(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StackPanel(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            601, "StackPanel",
            typeof(StackPanel),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new StackPanel(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StaticExtension(bool isBamlType, bool useV3Rules)
    {
        // We're using an internal StaticExtension for the actual instance so we can optimize the provide value
        // call for WPF.  At the same time, we want XamlType to always pretend to be a regular StaticExtension
        var bamlType = new WpfKnownType(this, // SchemaContext
            602, "StaticExtension",
            typeof(StaticExtension),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new MS.Internal.Markup.StaticExtension(); },
            HasSpecialValueConverter = true
        };
        bamlType.Constructors.Add(1, new Baml6ConstructorInfo(
            new List<Type> { typeof(string) },
            delegate(object[] arguments)
            {
                return new MS.Internal.Markup.StaticExtension(
                    (string)arguments[0]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StaticResourceExtension(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            603, "StaticResourceExtension",
            typeof(StaticResourceExtension),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new StaticResourceExtension(); }
        };
        bamlType.Constructors.Add(1, new Baml6ConstructorInfo(
            new List<Type> { typeof(object) },
            delegate(object[] arguments)
            {
                return new StaticResourceExtension(
                    arguments[0]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StatusBar(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            604, "StatusBar",
            typeof(StatusBar),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new StatusBar(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StatusBarItem(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            605, "StatusBarItem",
            typeof(StatusBarItem),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new StatusBarItem(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StickyNoteControl(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            606, "StickyNoteControl",
            typeof(StickyNoteControl),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StopStoryboard(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            607, "StopStoryboard",
            typeof(StopStoryboard),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new StopStoryboard(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Storyboard(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            608, "Storyboard",
            typeof(Storyboard),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Storyboard(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StreamGeometry(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            609, "StreamGeometry",
            typeof(StreamGeometry),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new StreamGeometry(); },
            TypeConverterType = typeof(GeometryConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StreamGeometryContext(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            610, "StreamGeometryContext",
            typeof(StreamGeometryContext),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StreamResourceInfo(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            611, "StreamResourceInfo",
            typeof(StreamResourceInfo),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new StreamResourceInfo(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_String(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            612, "String",
            typeof(string),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(StringConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StringAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            613, "StringAnimationBase",
            typeof(StringAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StringAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            614, "StringAnimationUsingKeyFrames",
            typeof(StringAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new StringAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StringConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            615, "StringConverter",
            typeof(StringConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new StringConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StringKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            616, "StringKeyFrame",
            typeof(StringKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StringKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            617, "StringKeyFrameCollection",
            typeof(StringKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new StringKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StrokeCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            618, "StrokeCollection",
            typeof(StrokeCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new StrokeCollection(); },
            TypeConverterType = typeof(StrokeCollectionConverter),
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StrokeCollectionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            619, "StrokeCollectionConverter",
            typeof(StrokeCollectionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new StrokeCollectionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Style(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            620, "Style",
            typeof(Style),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Style(); },
            ContentPropertyName = "Setters",
            DictionaryKeyPropertyName = "TargetType"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Stylus(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            621, "Stylus",
            typeof(Stylus),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_StylusDevice(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            622, "StylusDevice",
            typeof(StylusDevice),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TabControl(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            623, "TabControl",
            typeof(TabControl),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TabControl(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TabItem(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            624, "TabItem",
            typeof(TabItem),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TabItem(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TabPanel(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            625, "TabPanel",
            typeof(TabPanel),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TabPanel(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Table(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            626, "Table",
            typeof(Table),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Table(); },
            ContentPropertyName = "RowGroups",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TableCell(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            627, "TableCell",
            typeof(TableCell),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TableCell(); },
            ContentPropertyName = "Blocks",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TableColumn(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            628, "TableColumn",
            typeof(TableColumn),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TableColumn(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TableRow(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            629, "TableRow",
            typeof(TableRow),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TableRow(); },
            ContentPropertyName = "Cells",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TableRowGroup(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            630, "TableRowGroup",
            typeof(TableRowGroup),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TableRowGroup(); },
            ContentPropertyName = "Rows",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TabletDevice(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            631, "TabletDevice",
            typeof(TabletDevice),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TemplateBindingExpression(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            632, "TemplateBindingExpression",
            typeof(TemplateBindingExpression),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(TemplateBindingExpressionConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TemplateBindingExpressionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            633, "TemplateBindingExpressionConverter",
            typeof(TemplateBindingExpressionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TemplateBindingExpressionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TemplateBindingExtension(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            634, "TemplateBindingExtension",
            typeof(TemplateBindingExtension),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TemplateBindingExtension(); },
            TypeConverterType = typeof(TemplateBindingExtensionConverter)
        };
        bamlType.Constructors.Add(1, new Baml6ConstructorInfo(
            new List<Type> { typeof(DependencyProperty) },
            delegate(object[] arguments)
            {
                return new TemplateBindingExtension(
                    (DependencyProperty)arguments[0]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TemplateBindingExtensionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            635, "TemplateBindingExtensionConverter",
            typeof(TemplateBindingExtensionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TemplateBindingExtensionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TemplateKey(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            636, "TemplateKey",
            typeof(TemplateKey),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(TemplateKeyConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TemplateKeyConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            637, "TemplateKeyConverter",
            typeof(TemplateKeyConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TemplateKeyConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextBlock(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            638, "TextBlock",
            typeof(TextBlock),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TextBlock(); },
            ContentPropertyName = "Inlines",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextBox(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            639, "TextBox",
            typeof(TextBox),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TextBox(); },
            ContentPropertyName = "Text",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextBoxBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            640, "TextBoxBase",
            typeof(TextBoxBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextComposition(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            641, "TextComposition",
            typeof(TextComposition),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextCompositionManager(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            642, "TextCompositionManager",
            typeof(TextCompositionManager),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextDecoration(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            643, "TextDecoration",
            typeof(TextDecoration),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TextDecoration(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextDecorationCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            644, "TextDecorationCollection",
            typeof(TextDecorationCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TextDecorationCollection(); },
            TypeConverterType = typeof(TextDecorationCollectionConverter),
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextDecorationCollectionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            645, "TextDecorationCollectionConverter",
            typeof(TextDecorationCollectionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TextDecorationCollectionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextEffect(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            646, "TextEffect",
            typeof(TextEffect),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TextEffect(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextEffectCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            647, "TextEffectCollection",
            typeof(TextEffectCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TextEffectCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextElement(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            648, "TextElement",
            typeof(TextElement),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextSearch(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            649, "TextSearch",
            typeof(TextSearch),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ThemeDictionaryExtension(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            650, "ThemeDictionaryExtension",
            typeof(ThemeDictionaryExtension),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ThemeDictionaryExtension(); }
        };
        bamlType.Constructors.Add(1, new Baml6ConstructorInfo(
            new List<Type> { typeof(string) },
            delegate(object[] arguments)
            {
                return new ThemeDictionaryExtension(
                    (string)arguments[0]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Thickness(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            651, "Thickness",
            typeof(Thickness),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Thickness(); },
            TypeConverterType = typeof(ThicknessConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ThicknessAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            652, "ThicknessAnimation",
            typeof(ThicknessAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ThicknessAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ThicknessAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            653, "ThicknessAnimationBase",
            typeof(ThicknessAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ThicknessAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            654, "ThicknessAnimationUsingKeyFrames",
            typeof(ThicknessAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ThicknessAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ThicknessConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            655, "ThicknessConverter",
            typeof(ThicknessConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ThicknessConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ThicknessKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            656, "ThicknessKeyFrame",
            typeof(ThicknessKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ThicknessKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            657, "ThicknessKeyFrameCollection",
            typeof(ThicknessKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ThicknessKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Thumb(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            658, "Thumb",
            typeof(Thumb),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Thumb(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TickBar(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            659, "TickBar",
            typeof(TickBar),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TickBar(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TiffBitmapDecoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            660, "TiffBitmapDecoder",
            typeof(TiffBitmapDecoder),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TiffBitmapEncoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            661, "TiffBitmapEncoder",
            typeof(TiffBitmapEncoder),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TiffBitmapEncoder(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TileBrush(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            662, "TileBrush",
            typeof(TileBrush),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TimeSpan(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            663, "TimeSpan",
            typeof(TimeSpan),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TimeSpan(); },
            TypeConverterType = typeof(TimeSpanConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TimeSpanConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            664, "TimeSpanConverter",
            typeof(TimeSpanConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TimeSpanConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Timeline(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            665, "Timeline",
            typeof(Timeline),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TimelineCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            666, "TimelineCollection",
            typeof(TimelineCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TimelineCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TimelineGroup(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            667, "TimelineGroup",
            typeof(TimelineGroup),
            isBamlType, useV3Rules)
        {
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ToggleButton(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            668, "ToggleButton",
            typeof(ToggleButton),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ToggleButton(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ToolBar(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            669, "ToolBar",
            typeof(ToolBar),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ToolBar(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ToolBarOverflowPanel(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            670, "ToolBarOverflowPanel",
            typeof(ToolBarOverflowPanel),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ToolBarOverflowPanel(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ToolBarPanel(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            671, "ToolBarPanel",
            typeof(ToolBarPanel),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ToolBarPanel(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ToolBarTray(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            672, "ToolBarTray",
            typeof(ToolBarTray),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ToolBarTray(); },
            ContentPropertyName = "ToolBars",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ToolTip(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            673, "ToolTip",
            typeof(ToolTip),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ToolTip(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ToolTipService(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            674, "ToolTipService",
            typeof(ToolTipService),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Track(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            675, "Track",
            typeof(Track),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Track(); },
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Transform(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            676, "Transform",
            typeof(Transform),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(TransformConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Transform3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            677, "Transform3D",
            typeof(Transform3D),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Transform3DCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            678, "Transform3DCollection",
            typeof(Transform3DCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Transform3DCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Transform3DGroup(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            679, "Transform3DGroup",
            typeof(Transform3DGroup),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Transform3DGroup(); },
            ContentPropertyName = "Children"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TransformCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            680, "TransformCollection",
            typeof(TransformCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TransformCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TransformConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            681, "TransformConverter",
            typeof(TransformConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TransformConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TransformGroup(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            682, "TransformGroup",
            typeof(TransformGroup),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TransformGroup(); },
            ContentPropertyName = "Children",
            TypeConverterType = typeof(TransformConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TransformedBitmap(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            683, "TransformedBitmap",
            typeof(TransformedBitmap),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TransformedBitmap(); },
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TranslateTransform(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            684, "TranslateTransform",
            typeof(TranslateTransform),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TranslateTransform(); },
            TypeConverterType = typeof(TransformConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TranslateTransform3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            685, "TranslateTransform3D",
            typeof(TranslateTransform3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TranslateTransform3D(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TreeView(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            686, "TreeView",
            typeof(TreeView),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TreeView(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TreeViewItem(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            687, "TreeViewItem",
            typeof(TreeViewItem),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TreeViewItem(); },
            ContentPropertyName = "Items",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Trigger(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            688, "Trigger",
            typeof(Trigger),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Trigger(); },
            ContentPropertyName = "Setters"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TriggerAction(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            689, "TriggerAction",
            typeof(TriggerAction),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TriggerBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            690, "TriggerBase",
            typeof(TriggerBase),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TypeExtension(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            691, "TypeExtension",
            typeof(TypeExtension),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TypeExtension(); },
            HasSpecialValueConverter = true
        };
        bamlType.Constructors.Add(1, new Baml6ConstructorInfo(
            new List<Type> { typeof(Type) },
            delegate(object[] arguments)
            {
                return new TypeExtension(
                    (Type)arguments[0]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TypeTypeConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            692, "TypeTypeConverter",
            typeof(TypeTypeConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TypeTypeConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Typography(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            693, "Typography",
            typeof(Typography),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_UIElement(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            694, "UIElement",
            typeof(UIElement),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new UIElement(); },
            UidPropertyName = "Uid"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_UInt16(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            695, "UInt16",
            typeof(ushort),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ushort(); },
            TypeConverterType = typeof(UInt16Converter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_UInt16Converter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            696, "UInt16Converter",
            typeof(UInt16Converter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new UInt16Converter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_UInt32(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            697, "UInt32",
            typeof(uint),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new uint(); },
            TypeConverterType = typeof(UInt32Converter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_UInt32Converter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            698, "UInt32Converter",
            typeof(UInt32Converter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new UInt32Converter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_UInt64(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            699, "UInt64",
            typeof(ulong),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ulong(); },
            TypeConverterType = typeof(UInt64Converter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_UInt64Converter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            700, "UInt64Converter",
            typeof(UInt64Converter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new UInt64Converter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_UShortIListConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            701, "UShortIListConverter",
            typeof(UShortIListConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new UShortIListConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Underline(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            702, "Underline",
            typeof(Underline),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Underline(); },
            ContentPropertyName = "Inlines",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_UniformGrid(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            703, "UniformGrid",
            typeof(UniformGrid),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new UniformGrid(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Uri(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            704, "Uri",
            typeof(Uri),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(UriTypeConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_UriTypeConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            705, "UriTypeConverter",
            typeof(UriTypeConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new UriTypeConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_UserControl(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            706, "UserControl",
            typeof(UserControl),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new UserControl(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Validation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            707, "Validation",
            typeof(Validation),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Vector(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            708, "Vector",
            typeof(Vector),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Vector(); },
            TypeConverterType = typeof(VectorConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Vector3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            709, "Vector3D",
            typeof(Vector3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Vector3D(); },
            TypeConverterType = typeof(Vector3DConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Vector3DAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            710, "Vector3DAnimation",
            typeof(Vector3DAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Vector3DAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Vector3DAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            711, "Vector3DAnimationBase",
            typeof(Vector3DAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Vector3DAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            712, "Vector3DAnimationUsingKeyFrames",
            typeof(Vector3DAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Vector3DAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Vector3DCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            713, "Vector3DCollection",
            typeof(Vector3DCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Vector3DCollection(); },
            TypeConverterType = typeof(Vector3DCollectionConverter),
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Vector3DCollectionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            714, "Vector3DCollectionConverter",
            typeof(Vector3DCollectionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Vector3DCollectionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Vector3DConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            715, "Vector3DConverter",
            typeof(Vector3DConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Vector3DConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Vector3DKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            716, "Vector3DKeyFrame",
            typeof(Vector3DKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Vector3DKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            717, "Vector3DKeyFrameCollection",
            typeof(Vector3DKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Vector3DKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VectorAnimation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            718, "VectorAnimation",
            typeof(VectorAnimation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new VectorAnimation(); },
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VectorAnimationBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            719, "VectorAnimationBase",
            typeof(VectorAnimationBase),
            isBamlType, useV3Rules)
        {
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VectorAnimationUsingKeyFrames(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            720, "VectorAnimationUsingKeyFrames",
            typeof(VectorAnimationUsingKeyFrames),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new VectorAnimationUsingKeyFrames(); },
            ContentPropertyName = "KeyFrames",
            RuntimeNamePropertyName = "Name"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VectorCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            721, "VectorCollection",
            typeof(VectorCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new VectorCollection(); },
            TypeConverterType = typeof(VectorCollectionConverter),
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VectorCollectionConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            722, "VectorCollectionConverter",
            typeof(VectorCollectionConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new VectorCollectionConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VectorConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            723, "VectorConverter",
            typeof(VectorConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new VectorConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VectorKeyFrame(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            724, "VectorKeyFrame",
            typeof(VectorKeyFrame),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VectorKeyFrameCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            725, "VectorKeyFrameCollection",
            typeof(VectorKeyFrameCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new VectorKeyFrameCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VideoDrawing(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            726, "VideoDrawing",
            typeof(VideoDrawing),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new VideoDrawing(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ViewBase(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            727, "ViewBase",
            typeof(ViewBase),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Viewbox(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            728, "Viewbox",
            typeof(Viewbox),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Viewbox(); },
            ContentPropertyName = "Child",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Viewport3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            729, "Viewport3D",
            typeof(Viewport3D),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Viewport3D(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Viewport3DVisual(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            730, "Viewport3DVisual",
            typeof(Viewport3DVisual),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Viewport3DVisual(); },
            ContentPropertyName = "Children"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VirtualizingPanel(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            731, "VirtualizingPanel",
            typeof(VirtualizingPanel),
            isBamlType, useV3Rules)
        {
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VirtualizingStackPanel(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            732, "VirtualizingStackPanel",
            typeof(VirtualizingStackPanel),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new VirtualizingStackPanel(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Visual(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            733, "Visual",
            typeof(Visual),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Visual3D(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            734, "Visual3D",
            typeof(Visual3D),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VisualBrush(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            735, "VisualBrush",
            typeof(VisualBrush),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new VisualBrush(); },
            TypeConverterType = typeof(BrushConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_VisualTarget(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            736, "VisualTarget",
            typeof(VisualTarget),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_WeakEventManager(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            737, "WeakEventManager",
            typeof(WeakEventManager),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_WhitespaceSignificantCollectionAttribute(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            738, "WhitespaceSignificantCollectionAttribute",
            typeof(WhitespaceSignificantCollectionAttribute),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new WhitespaceSignificantCollectionAttribute(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Window(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            739, "Window",
            typeof(Window),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Window(); },
            ContentPropertyName = "Content",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_WmpBitmapDecoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            740, "WmpBitmapDecoder",
            typeof(WmpBitmapDecoder),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_WmpBitmapEncoder(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            741, "WmpBitmapEncoder",
            typeof(WmpBitmapEncoder),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new WmpBitmapEncoder(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_WrapPanel(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            742, "WrapPanel",
            typeof(WrapPanel),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new WrapPanel(); },
            ContentPropertyName = "Children",
            RuntimeNamePropertyName = "Name",
            XmlLangPropertyName = "Language",
            UidPropertyName = "Uid",
            IsUsableDuringInit = true
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_WriteableBitmap(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            743, "WriteableBitmap",
            typeof(WriteableBitmap),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XamlBrushSerializer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            744, "XamlBrushSerializer",
            typeof(XamlBrushSerializer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XamlBrushSerializer(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XamlInt32CollectionSerializer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            745, "XamlInt32CollectionSerializer",
            typeof(XamlInt32CollectionSerializer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XamlInt32CollectionSerializer(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XamlPathDataSerializer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            746, "XamlPathDataSerializer",
            typeof(XamlPathDataSerializer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XamlPathDataSerializer(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XamlPoint3DCollectionSerializer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            747, "XamlPoint3DCollectionSerializer",
            typeof(XamlPoint3DCollectionSerializer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XamlPoint3DCollectionSerializer(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XamlPointCollectionSerializer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            748, "XamlPointCollectionSerializer",
            typeof(XamlPointCollectionSerializer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XamlPointCollectionSerializer(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XamlReader(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            749, "XamlReader",
            typeof(XamlReader),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XamlReader(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XamlStyleSerializer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            750, "XamlStyleSerializer",
            typeof(XamlStyleSerializer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XamlStyleSerializer(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XamlTemplateSerializer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            751, "XamlTemplateSerializer",
            typeof(XamlTemplateSerializer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XamlTemplateSerializer(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XamlVector3DCollectionSerializer(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            752, "XamlVector3DCollectionSerializer",
            typeof(XamlVector3DCollectionSerializer),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XamlVector3DCollectionSerializer(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XamlWriter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            753, "XamlWriter",
            typeof(XamlWriter),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XmlDataProvider(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            754, "XmlDataProvider",
            typeof(XmlDataProvider),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XmlDataProvider(); },
            ContentPropertyName = "XmlSerializer"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XmlLangPropertyAttribute(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            755, "XmlLangPropertyAttribute",
            typeof(XmlLangPropertyAttribute),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XmlLanguage(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            756, "XmlLanguage",
            typeof(XmlLanguage),
            isBamlType, useV3Rules)
        {
            TypeConverterType = typeof(XmlLanguageConverter)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XmlLanguageConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            757, "XmlLanguageConverter",
            typeof(XmlLanguageConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XmlLanguageConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XmlNamespaceMapping(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            758, "XmlNamespaceMapping",
            typeof(XmlNamespaceMapping),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XmlNamespaceMapping(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ZoomPercentageConverter(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            759, "ZoomPercentageConverter",
            typeof(ZoomPercentageConverter),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ZoomPercentageConverter(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CommandBinding(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "CommandBinding",
            typeof(CommandBinding),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CommandBinding(); }
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_XmlNamespaceMappingCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "XmlNamespaceMappingCollection",
            typeof(XmlNamespaceMappingCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new XmlNamespaceMappingCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PageContentCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "PageContentCollection",
            typeof(PageContentCollection),
            isBamlType, useV3Rules)
        {
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_DocumentReferenceCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "DocumentReferenceCollection",
            typeof(DocumentReferenceCollection),
            isBamlType, useV3Rules)
        {
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_KeyboardNavigationMode(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "KeyboardNavigationMode",
            typeof(KeyboardNavigationMode),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new KeyboardNavigationMode(); },
            TypeConverterType = typeof(KeyboardNavigationMode)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Enum(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "Enum",
            typeof(Enum),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RelativeSourceMode(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "RelativeSourceMode",
            typeof(RelativeSourceMode),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new RelativeSourceMode(); },
            TypeConverterType = typeof(RelativeSourceMode)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PenLineJoin(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "PenLineJoin",
            typeof(PenLineJoin),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PenLineJoin(); },
            TypeConverterType = typeof(PenLineJoin)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_PenLineCap(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "PenLineCap",
            typeof(PenLineCap),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new PenLineCap(); },
            TypeConverterType = typeof(PenLineCap)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_InputBindingCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "InputBindingCollection",
            typeof(InputBindingCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new InputBindingCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_CommandBindingCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "CommandBindingCollection",
            typeof(CommandBindingCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new CommandBindingCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Stretch(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "Stretch",
            typeof(Stretch),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Stretch(); },
            TypeConverterType = typeof(Stretch)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_Orientation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "Orientation",
            typeof(Orientation),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new Orientation(); },
            TypeConverterType = typeof(Orientation)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TextAlignment(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "TextAlignment",
            typeof(TextAlignment),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new TextAlignment(); },
            TypeConverterType = typeof(TextAlignment)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_NavigationUIVisibility(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "NavigationUIVisibility",
            typeof(NavigationUIVisibility),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new NavigationUIVisibility(); },
            TypeConverterType = typeof(NavigationUIVisibility)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_JournalOwnership(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "JournalOwnership",
            typeof(JournalOwnership),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new JournalOwnership(); },
            TypeConverterType = typeof(JournalOwnership)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ScrollBarVisibility(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "ScrollBarVisibility",
            typeof(ScrollBarVisibility),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ScrollBarVisibility(); },
            TypeConverterType = typeof(ScrollBarVisibility)
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_TriggerCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "TriggerCollection",
            typeof(TriggerCollection),
            isBamlType, useV3Rules)
        {
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_UIElementCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "UIElementCollection",
            typeof(UIElementCollection),
            isBamlType, useV3Rules)
        {
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_SetterBaseCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "SetterBaseCollection",
            typeof(SetterBaseCollection),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new SetterBaseCollection(); },
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ColumnDefinitionCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "ColumnDefinitionCollection",
            typeof(ColumnDefinitionCollection),
            isBamlType, useV3Rules)
        {
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_RowDefinitionCollection(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "RowDefinitionCollection",
            typeof(RowDefinitionCollection),
            isBamlType, useV3Rules)
        {
            CollectionKind = XamlCollectionKind.Collection
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ItemContainerTemplate(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "ItemContainerTemplate",
            typeof(ItemContainerTemplate),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ItemContainerTemplate(); },
            ContentPropertyName = "Template",
            DictionaryKeyPropertyName = "ItemContainerTemplateKey"
        };
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_ItemContainerTemplateKey(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "ItemContainerTemplateKey",
            typeof(ItemContainerTemplateKey),
            isBamlType, useV3Rules)
        {
            DefaultConstructor = delegate { return new ItemContainerTemplateKey(); },
            TypeConverterType = typeof(TemplateKeyConverter)
        };
        bamlType.Constructors.Add(1, new Baml6ConstructorInfo(
            new List<Type> { typeof(object) },
            delegate(object[] arguments)
            {
                return new ItemContainerTemplateKey(
                    arguments[0]);
            }));
        bamlType.Freeze();
        return bamlType;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownType Create_BamlType_KeyboardNavigation(bool isBamlType, bool useV3Rules)
    {
        var bamlType = new WpfKnownType(this, // SchemaContext
            0, "KeyboardNavigation",
            typeof(KeyboardNavigation),
            isBamlType, useV3Rules);
        bamlType.Freeze();
        return bamlType;
    }
}