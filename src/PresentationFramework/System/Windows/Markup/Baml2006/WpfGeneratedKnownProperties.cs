// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Xaml;
using System.Xml.Serialization;

namespace System.Windows.Baml2006;

internal partial class WpfSharedBamlSchemaContext : XamlSchemaContext
{
    private const int KnownPropertyCount = 270;


    private WpfKnownMember CreateKnownMember(short bamlNumber)
    {
        return bamlNumber switch
        {
            1 => Create_BamlProperty_AccessText_Text(),
            2 => Create_BamlProperty_BeginStoryboard_Storyboard(),
            3 => Create_BamlProperty_BitmapEffectGroup_Children(),
            4 => Create_BamlProperty_Border_Background(),
            5 => Create_BamlProperty_Border_BorderBrush(),
            6 => Create_BamlProperty_Border_BorderThickness(),
            7 => Create_BamlProperty_ButtonBase_Command(),
            8 => Create_BamlProperty_ButtonBase_CommandParameter(),
            9 => Create_BamlProperty_ButtonBase_CommandTarget(),
            10 => Create_BamlProperty_ButtonBase_IsPressed(),
            11 => Create_BamlProperty_ColumnDefinition_MaxWidth(),
            12 => Create_BamlProperty_ColumnDefinition_MinWidth(),
            13 => Create_BamlProperty_ColumnDefinition_Width(),
            14 => Create_BamlProperty_ContentControl_Content(),
            15 => Create_BamlProperty_ContentControl_ContentTemplate(),
            16 => Create_BamlProperty_ContentControl_ContentTemplateSelector(),
            17 => Create_BamlProperty_ContentControl_HasContent(),
            18 => Create_BamlProperty_ContentElement_Focusable(),
            19 => Create_BamlProperty_ContentPresenter_Content(),
            20 => Create_BamlProperty_ContentPresenter_ContentSource(),
            21 => Create_BamlProperty_ContentPresenter_ContentTemplate(),
            22 => Create_BamlProperty_ContentPresenter_ContentTemplateSelector(),
            23 => Create_BamlProperty_ContentPresenter_RecognizesAccessKey(),
            24 => Create_BamlProperty_Control_Background(),
            25 => Create_BamlProperty_Control_BorderBrush(),
            26 => Create_BamlProperty_Control_BorderThickness(),
            27 => Create_BamlProperty_Control_FontFamily(),
            28 => Create_BamlProperty_Control_FontSize(),
            29 => Create_BamlProperty_Control_FontStretch(),
            30 => Create_BamlProperty_Control_FontStyle(),
            31 => Create_BamlProperty_Control_FontWeight(),
            32 => Create_BamlProperty_Control_Foreground(),
            33 => Create_BamlProperty_Control_HorizontalContentAlignment(),
            34 => Create_BamlProperty_Control_IsTabStop(),
            35 => Create_BamlProperty_Control_Padding(),
            36 => Create_BamlProperty_Control_TabIndex(),
            37 => Create_BamlProperty_Control_Template(),
            38 => Create_BamlProperty_Control_VerticalContentAlignment(),
            39 => Create_BamlProperty_DockPanel_Dock(),
            40 => Create_BamlProperty_DockPanel_LastChildFill(),
            41 => Create_BamlProperty_DocumentViewerBase_Document(),
            42 => Create_BamlProperty_DrawingGroup_Children(),
            43 => Create_BamlProperty_FlowDocumentReader_Document(),
            44 => Create_BamlProperty_FlowDocumentScrollViewer_Document(),
            45 => Create_BamlProperty_FrameworkContentElement_Style(),
            46 => Create_BamlProperty_FrameworkElement_FlowDirection(),
            47 => Create_BamlProperty_FrameworkElement_Height(),
            48 => Create_BamlProperty_FrameworkElement_HorizontalAlignment(),
            49 => Create_BamlProperty_FrameworkElement_Margin(),
            50 => Create_BamlProperty_FrameworkElement_MaxHeight(),
            51 => Create_BamlProperty_FrameworkElement_MaxWidth(),
            52 => Create_BamlProperty_FrameworkElement_MinHeight(),
            53 => Create_BamlProperty_FrameworkElement_MinWidth(),
            54 => Create_BamlProperty_FrameworkElement_Name(),
            55 => Create_BamlProperty_FrameworkElement_Style(),
            56 => Create_BamlProperty_FrameworkElement_VerticalAlignment(),
            57 => Create_BamlProperty_FrameworkElement_Width(),
            58 => Create_BamlProperty_GeneralTransformGroup_Children(),
            59 => Create_BamlProperty_GeometryGroup_Children(),
            60 => Create_BamlProperty_GradientBrush_GradientStops(),
            61 => Create_BamlProperty_Grid_Column(),
            62 => Create_BamlProperty_Grid_ColumnSpan(),
            63 => Create_BamlProperty_Grid_Row(),
            64 => Create_BamlProperty_Grid_RowSpan(),
            65 => Create_BamlProperty_GridViewColumn_Header(),
            66 => Create_BamlProperty_HeaderedContentControl_HasHeader(),
            67 => Create_BamlProperty_HeaderedContentControl_Header(),
            68 => Create_BamlProperty_HeaderedContentControl_HeaderTemplate(),
            69 => Create_BamlProperty_HeaderedContentControl_HeaderTemplateSelector(),
            70 => Create_BamlProperty_HeaderedItemsControl_HasHeader(),
            71 => Create_BamlProperty_HeaderedItemsControl_Header(),
            72 => Create_BamlProperty_HeaderedItemsControl_HeaderTemplate(),
            73 => Create_BamlProperty_HeaderedItemsControl_HeaderTemplateSelector(),
            74 => Create_BamlProperty_Hyperlink_NavigateUri(),
            75 => Create_BamlProperty_Image_Source(),
            76 => Create_BamlProperty_Image_Stretch(),
            77 => Create_BamlProperty_ItemsControl_ItemContainerStyle(),
            78 => Create_BamlProperty_ItemsControl_ItemContainerStyleSelector(),
            79 => Create_BamlProperty_ItemsControl_ItemTemplate(),
            80 => Create_BamlProperty_ItemsControl_ItemTemplateSelector(),
            81 => Create_BamlProperty_ItemsControl_ItemsPanel(),
            82 => Create_BamlProperty_ItemsControl_ItemsSource(),
            83 => Create_BamlProperty_MaterialGroup_Children(),
            84 => Create_BamlProperty_Model3DGroup_Children(),
            85 => Create_BamlProperty_Page_Content(),
            86 => Create_BamlProperty_Panel_Background(),
            87 => Create_BamlProperty_Path_Data(),
            88 => Create_BamlProperty_PathFigure_Segments(),
            89 => Create_BamlProperty_PathGeometry_Figures(),
            90 => Create_BamlProperty_Popup_Child(),
            91 => Create_BamlProperty_Popup_IsOpen(),
            92 => Create_BamlProperty_Popup_Placement(),
            93 => Create_BamlProperty_Popup_PopupAnimation(),
            94 => Create_BamlProperty_RowDefinition_Height(),
            95 => Create_BamlProperty_RowDefinition_MaxHeight(),
            96 => Create_BamlProperty_RowDefinition_MinHeight(),
            97 => Create_BamlProperty_ScrollViewer_CanContentScroll(),
            98 => Create_BamlProperty_ScrollViewer_HorizontalScrollBarVisibility(),
            99 => Create_BamlProperty_ScrollViewer_VerticalScrollBarVisibility(),
            100 => Create_BamlProperty_Shape_Fill(),
            101 => Create_BamlProperty_Shape_Stroke(),
            102 => Create_BamlProperty_Shape_StrokeThickness(),
            103 => Create_BamlProperty_TextBlock_Background(),
            104 => Create_BamlProperty_TextBlock_FontFamily(),
            105 => Create_BamlProperty_TextBlock_FontSize(),
            106 => Create_BamlProperty_TextBlock_FontStretch(),
            107 => Create_BamlProperty_TextBlock_FontStyle(),
            108 => Create_BamlProperty_TextBlock_FontWeight(),
            109 => Create_BamlProperty_TextBlock_Foreground(),
            110 => Create_BamlProperty_TextBlock_Text(),
            111 => Create_BamlProperty_TextBlock_TextDecorations(),
            112 => Create_BamlProperty_TextBlock_TextTrimming(),
            113 => Create_BamlProperty_TextBlock_TextWrapping(),
            114 => Create_BamlProperty_TextBox_Text(),
            115 => Create_BamlProperty_TextElement_Background(),
            116 => Create_BamlProperty_TextElement_FontFamily(),
            117 => Create_BamlProperty_TextElement_FontSize(),
            118 => Create_BamlProperty_TextElement_FontStretch(),
            119 => Create_BamlProperty_TextElement_FontStyle(),
            120 => Create_BamlProperty_TextElement_FontWeight(),
            121 => Create_BamlProperty_TextElement_Foreground(),
            122 => Create_BamlProperty_TimelineGroup_Children(),
            123 => Create_BamlProperty_Track_IsDirectionReversed(),
            124 => Create_BamlProperty_Track_Maximum(),
            125 => Create_BamlProperty_Track_Minimum(),
            126 => Create_BamlProperty_Track_Orientation(),
            127 => Create_BamlProperty_Track_Value(),
            128 => Create_BamlProperty_Track_ViewportSize(),
            129 => Create_BamlProperty_Transform3DGroup_Children(),
            130 => Create_BamlProperty_TransformGroup_Children(),
            131 => Create_BamlProperty_UIElement_ClipToBounds(),
            132 => Create_BamlProperty_UIElement_Focusable(),
            133 => Create_BamlProperty_UIElement_IsEnabled(),
            134 => Create_BamlProperty_UIElement_RenderTransform(),
            135 => Create_BamlProperty_UIElement_Visibility(),
            136 => Create_BamlProperty_Viewport3D_Children(),
            138 => Create_BamlProperty_AdornedElementPlaceholder_Child(),
            139 => Create_BamlProperty_AdornerDecorator_Child(),
            140 => Create_BamlProperty_AnchoredBlock_Blocks(),
            141 => Create_BamlProperty_ArrayExtension_Items(),
            142 => Create_BamlProperty_BlockUIContainer_Child(),
            143 => Create_BamlProperty_Bold_Inlines(),
            144 => Create_BamlProperty_BooleanAnimationUsingKeyFrames_KeyFrames(),
            145 => Create_BamlProperty_Border_Child(),
            146 => Create_BamlProperty_BulletDecorator_Child(),
            147 => Create_BamlProperty_Button_Content(),
            148 => Create_BamlProperty_ButtonBase_Content(),
            149 => Create_BamlProperty_ByteAnimationUsingKeyFrames_KeyFrames(),
            150 => Create_BamlProperty_Canvas_Children(),
            151 => Create_BamlProperty_CharAnimationUsingKeyFrames_KeyFrames(),
            152 => Create_BamlProperty_CheckBox_Content(),
            153 => Create_BamlProperty_ColorAnimationUsingKeyFrames_KeyFrames(),
            154 => Create_BamlProperty_ComboBox_Items(),
            155 => Create_BamlProperty_ComboBoxItem_Content(),
            156 => Create_BamlProperty_ContextMenu_Items(),
            157 => Create_BamlProperty_ControlTemplate_VisualTree(),
            158 => Create_BamlProperty_DataTemplate_VisualTree(),
            159 => Create_BamlProperty_DataTrigger_Setters(),
            160 => Create_BamlProperty_DecimalAnimationUsingKeyFrames_KeyFrames(),
            161 => Create_BamlProperty_Decorator_Child(),
            162 => Create_BamlProperty_DockPanel_Children(),
            163 => Create_BamlProperty_DocumentViewer_Document(),
            164 => Create_BamlProperty_DoubleAnimationUsingKeyFrames_KeyFrames(),
            165 => Create_BamlProperty_EventTrigger_Actions(),
            166 => Create_BamlProperty_Expander_Content(),
            167 => Create_BamlProperty_Figure_Blocks(),
            168 => Create_BamlProperty_FixedDocument_Pages(),
            169 => Create_BamlProperty_FixedDocumentSequence_References(),
            170 => Create_BamlProperty_FixedPage_Children(),
            171 => Create_BamlProperty_Floater_Blocks(),
            172 => Create_BamlProperty_FlowDocument_Blocks(),
            173 => Create_BamlProperty_FlowDocumentPageViewer_Document(),
            174 => Create_BamlProperty_FrameworkTemplate_VisualTree(),
            175 => Create_BamlProperty_Grid_Children(),
            176 => Create_BamlProperty_GridView_Columns(),
            177 => Create_BamlProperty_GridViewColumnHeader_Content(),
            178 => Create_BamlProperty_GroupBox_Content(),
            179 => Create_BamlProperty_GroupItem_Content(),
            180 => Create_BamlProperty_HeaderedContentControl_Content(),
            181 => Create_BamlProperty_HeaderedItemsControl_Items(),
            182 => Create_BamlProperty_HierarchicalDataTemplate_VisualTree(),
            183 => Create_BamlProperty_Hyperlink_Inlines(),
            184 => Create_BamlProperty_InkCanvas_Children(),
            185 => Create_BamlProperty_InkPresenter_Child(),
            186 => Create_BamlProperty_InlineUIContainer_Child(),
            187 => Create_BamlProperty_InputScopeName_NameValue(),
            188 => Create_BamlProperty_Int16AnimationUsingKeyFrames_KeyFrames(),
            189 => Create_BamlProperty_Int32AnimationUsingKeyFrames_KeyFrames(),
            190 => Create_BamlProperty_Int64AnimationUsingKeyFrames_KeyFrames(),
            191 => Create_BamlProperty_Italic_Inlines(),
            192 => Create_BamlProperty_ItemsControl_Items(),
            193 => Create_BamlProperty_ItemsPanelTemplate_VisualTree(),
            194 => Create_BamlProperty_Label_Content(),
            195 => Create_BamlProperty_LinearGradientBrush_GradientStops(),
            196 => Create_BamlProperty_List_ListItems(),
            197 => Create_BamlProperty_ListBox_Items(),
            198 => Create_BamlProperty_ListBoxItem_Content(),
            199 => Create_BamlProperty_ListItem_Blocks(),
            200 => Create_BamlProperty_ListView_Items(),
            201 => Create_BamlProperty_ListViewItem_Content(),
            202 => Create_BamlProperty_MatrixAnimationUsingKeyFrames_KeyFrames(),
            203 => Create_BamlProperty_Menu_Items(),
            204 => Create_BamlProperty_MenuBase_Items(),
            205 => Create_BamlProperty_MenuItem_Items(),
            206 => Create_BamlProperty_ModelVisual3D_Children(),
            207 => Create_BamlProperty_MultiBinding_Bindings(),
            208 => Create_BamlProperty_MultiDataTrigger_Setters(),
            209 => Create_BamlProperty_MultiTrigger_Setters(),
            210 => Create_BamlProperty_ObjectAnimationUsingKeyFrames_KeyFrames(),
            211 => Create_BamlProperty_PageContent_Child(),
            212 => Create_BamlProperty_PageFunctionBase_Content(),
            213 => Create_BamlProperty_Panel_Children(),
            214 => Create_BamlProperty_Paragraph_Inlines(),
            215 => Create_BamlProperty_ParallelTimeline_Children(),
            216 => Create_BamlProperty_Point3DAnimationUsingKeyFrames_KeyFrames(),
            217 => Create_BamlProperty_PointAnimationUsingKeyFrames_KeyFrames(),
            218 => Create_BamlProperty_PriorityBinding_Bindings(),
            219 => Create_BamlProperty_QuaternionAnimationUsingKeyFrames_KeyFrames(),
            220 => Create_BamlProperty_RadialGradientBrush_GradientStops(),
            221 => Create_BamlProperty_RadioButton_Content(),
            222 => Create_BamlProperty_RectAnimationUsingKeyFrames_KeyFrames(),
            223 => Create_BamlProperty_RepeatButton_Content(),
            224 => Create_BamlProperty_RichTextBox_Document(),
            225 => Create_BamlProperty_Rotation3DAnimationUsingKeyFrames_KeyFrames(),
            226 => Create_BamlProperty_Run_Text(),
            227 => Create_BamlProperty_ScrollViewer_Content(),
            228 => Create_BamlProperty_Section_Blocks(),
            229 => Create_BamlProperty_Selector_Items(),
            230 => Create_BamlProperty_SingleAnimationUsingKeyFrames_KeyFrames(),
            231 => Create_BamlProperty_SizeAnimationUsingKeyFrames_KeyFrames(),
            232 => Create_BamlProperty_Span_Inlines(),
            233 => Create_BamlProperty_StackPanel_Children(),
            234 => Create_BamlProperty_StatusBar_Items(),
            235 => Create_BamlProperty_StatusBarItem_Content(),
            236 => Create_BamlProperty_Storyboard_Children(),
            237 => Create_BamlProperty_StringAnimationUsingKeyFrames_KeyFrames(),
            238 => Create_BamlProperty_Style_Setters(),
            239 => Create_BamlProperty_TabControl_Items(),
            240 => Create_BamlProperty_TabItem_Content(),
            241 => Create_BamlProperty_TabPanel_Children(),
            242 => Create_BamlProperty_Table_RowGroups(),
            243 => Create_BamlProperty_TableCell_Blocks(),
            244 => Create_BamlProperty_TableRow_Cells(),
            245 => Create_BamlProperty_TableRowGroup_Rows(),
            246 => Create_BamlProperty_TextBlock_Inlines(),
            247 => Create_BamlProperty_ThicknessAnimationUsingKeyFrames_KeyFrames(),
            248 => Create_BamlProperty_ToggleButton_Content(),
            249 => Create_BamlProperty_ToolBar_Items(),
            250 => Create_BamlProperty_ToolBarOverflowPanel_Children(),
            251 => Create_BamlProperty_ToolBarPanel_Children(),
            252 => Create_BamlProperty_ToolBarTray_ToolBars(),
            253 => Create_BamlProperty_ToolTip_Content(),
            254 => Create_BamlProperty_TreeView_Items(),
            255 => Create_BamlProperty_TreeViewItem_Items(),
            256 => Create_BamlProperty_Trigger_Setters(),
            257 => Create_BamlProperty_Underline_Inlines(),
            258 => Create_BamlProperty_UniformGrid_Children(),
            259 => Create_BamlProperty_UserControl_Content(),
            260 => Create_BamlProperty_Vector3DAnimationUsingKeyFrames_KeyFrames(),
            261 => Create_BamlProperty_VectorAnimationUsingKeyFrames_KeyFrames(),
            262 => Create_BamlProperty_Viewbox_Child(),
            263 => Create_BamlProperty_Viewport3DVisual_Children(),
            264 => Create_BamlProperty_VirtualizingPanel_Children(),
            265 => Create_BamlProperty_VirtualizingStackPanel_Children(),
            266 => Create_BamlProperty_Window_Content(),
            267 => Create_BamlProperty_WrapPanel_Children(),
            268 => Create_BamlProperty_XmlDataProvider_XmlSerializer(),
            269 => Create_BamlProperty_TextBox_IsReadOnly(),
            270 => Create_BamlProperty_RichTextBox_IsReadOnly(),
            _ => throw new InvalidOperationException("Invalid BAML number")
        };
    }

    private uint GetTypeNameHashForPropeties(string typeName)
    {
        uint result = 0;
        for (var i = 1; i < 15 && i < typeName.Length; i++) result = 101 * result + typeName[i];
        return result;
    }

    internal WpfKnownMember CreateKnownMember(string type, string property)
    {
        var hash = GetTypeNameHashForPropeties(type);
        return hash switch
        {
            1632072630 => property switch
            {
                "Text" => GetKnownBamlMember(-1),
                _ => null
            },
            491630740 => property switch
            {
                "Storyboard" => GetKnownBamlMember(-2),
                "Name" => Create_BamlProperty_BeginStoryboard_Name(),
                _ => null
            },
            381891668 => property switch
            {
                "Children" => GetKnownBamlMember(-3),
                _ => null
            },
            3079254648 => property switch
            {
                "Background" => GetKnownBamlMember(-4),
                "BorderBrush" => GetKnownBamlMember(-5),
                "BorderThickness" => GetKnownBamlMember(-6),
                "Child" => GetKnownBamlMember(-145),
                _ => null
            },
            848944877 => property switch
            {
                "Command" => GetKnownBamlMember(-7),
                "CommandParameter" => GetKnownBamlMember(-8),
                "CommandTarget" => GetKnownBamlMember(-9),
                "IsPressed" => GetKnownBamlMember(-10),
                "Content" => GetKnownBamlMember(-148),
                "ClickMode" => Create_BamlProperty_ButtonBase_ClickMode(),
                _ => null
            },
            175175278 => property switch
            {
                "MaxWidth" => GetKnownBamlMember(-11),
                "MinWidth" => GetKnownBamlMember(-12),
                "Width" => GetKnownBamlMember(-13),
                _ => null
            },
            4237892661 => property switch
            {
                "Content" => GetKnownBamlMember(-14),
                "ContentTemplate" => GetKnownBamlMember(-15),
                "ContentTemplateSelector" => GetKnownBamlMember(-16),
                "HasContent" => GetKnownBamlMember(-17),
                _ => null
            },
            3154930786 => property switch
            {
                "Focusable" => GetKnownBamlMember(-18),
                _ => null
            },
            3536639290 => property switch
            {
                "Content" => GetKnownBamlMember(-19),
                "ContentSource" => GetKnownBamlMember(-20),
                "ContentTemplate" => GetKnownBamlMember(-21),
                "ContentTemplateSelector" => GetKnownBamlMember(-22),
                "RecognizesAccessKey" => GetKnownBamlMember(-23),
                _ => null
            },
            1367449766 => property switch
            {
                "Background" => GetKnownBamlMember(-24),
                "BorderBrush" => GetKnownBamlMember(-25),
                "BorderThickness" => GetKnownBamlMember(-26),
                "FontFamily" => GetKnownBamlMember(-27),
                "FontSize" => GetKnownBamlMember(-28),
                "FontStretch" => GetKnownBamlMember(-29),
                "FontStyle" => GetKnownBamlMember(-30),
                "FontWeight" => GetKnownBamlMember(-31),
                "Foreground" => GetKnownBamlMember(-32),
                "HorizontalContentAlignment" => GetKnownBamlMember(-33),
                "IsTabStop" => GetKnownBamlMember(-34),
                "Padding" => GetKnownBamlMember(-35),
                "TabIndex" => GetKnownBamlMember(-36),
                "Template" => GetKnownBamlMember(-37),
                "VerticalContentAlignment" => GetKnownBamlMember(-38),
                _ => null
            },
            1236602933 => property switch
            {
                "LastChildFill" => GetKnownBamlMember(-40),
                "Children" => GetKnownBamlMember(-162),
                _ => null
            },
            1681553739 => property switch
            {
                "Document" => GetKnownBamlMember(-41),
                _ => null
            },
            1534050549 => property switch
            {
                "Children" => GetKnownBamlMember(-42),
                _ => null
            },
            2545195941 => property switch
            {
                "Document" => GetKnownBamlMember(-43),
                _ => null
            },
            2545205957 => property switch
            {
                "Document" => GetKnownBamlMember(-44),
                _ => null
            },
            1543401471 => property switch
            {
                "Style" => GetKnownBamlMember(-45),
                "Name" => Create_BamlProperty_FrameworkContentElement_Name(),
                "Resources" => Create_BamlProperty_FrameworkContentElement_Resources(),
                _ => null
            },
            767240674 => property switch
            {
                "FlowDirection" => GetKnownBamlMember(-46),
                "Height" => GetKnownBamlMember(-47),
                "HorizontalAlignment" => GetKnownBamlMember(-48),
                "Margin" => GetKnownBamlMember(-49),
                "MaxHeight" => GetKnownBamlMember(-50),
                "MaxWidth" => GetKnownBamlMember(-51),
                "MinHeight" => GetKnownBamlMember(-52),
                "MinWidth" => GetKnownBamlMember(-53),
                "Name" => GetKnownBamlMember(-54),
                "Style" => GetKnownBamlMember(-55),
                "VerticalAlignment" => GetKnownBamlMember(-56),
                "Width" => GetKnownBamlMember(-57),
                "Resources" => Create_BamlProperty_FrameworkElement_Resources(),
                "Triggers" => Create_BamlProperty_FrameworkElement_Triggers(),
                _ => null
            },
            2497569086 => property switch
            {
                "Children" => GetKnownBamlMember(-58),
                _ => null
            },
            2762527090 => property switch
            {
                "Children" => GetKnownBamlMember(-59),
                _ => null
            },
            3696127683 => property switch
            {
                "GradientStops" => GetKnownBamlMember(-60),
                "MappingMode" => Create_BamlProperty_GradientBrush_MappingMode(),
                _ => null
            },
            1173619 => property switch
            {
                "Children" => GetKnownBamlMember(-175),
                "ColumnDefinitions" => Create_BamlProperty_Grid_ColumnDefinitions(),
                "RowDefinitions" => Create_BamlProperty_Grid_RowDefinitions(),
                _ => null
            },
            812041272 => property switch
            {
                "Header" => GetKnownBamlMember(-65),
                _ => null
            },
            4042892829 => property switch
            {
                "HasHeader" => GetKnownBamlMember(-66),
                "Header" => GetKnownBamlMember(-67),
                "HeaderTemplate" => GetKnownBamlMember(-68),
                "HeaderTemplateSelector" => GetKnownBamlMember(-69),
                "Content" => GetKnownBamlMember(-180),
                _ => null
            },
            3794574170 => property switch
            {
                "HasHeader" => GetKnownBamlMember(-70),
                "Header" => GetKnownBamlMember(-71),
                "HeaderTemplate" => GetKnownBamlMember(-72),
                "HeaderTemplateSelector" => GetKnownBamlMember(-73),
                "Items" => GetKnownBamlMember(-181),
                _ => null
            },
            1732790398 => property switch
            {
                "NavigateUri" => GetKnownBamlMember(-74),
                "Inlines" => GetKnownBamlMember(-183),
                _ => null
            },
            113302810 => property switch
            {
                "Source" => GetKnownBamlMember(-75),
                "Stretch" => GetKnownBamlMember(-76),
                _ => null
            },
            2414917938 => property switch
            {
                "ItemContainerStyle" => GetKnownBamlMember(-77),
                "ItemContainerStyleSelector" => GetKnownBamlMember(-78),
                "ItemTemplate" => GetKnownBamlMember(-79),
                "ItemTemplateSelector" => GetKnownBamlMember(-80),
                "ItemsPanel" => GetKnownBamlMember(-81),
                "ItemsSource" => GetKnownBamlMember(-82),
                "Items" => GetKnownBamlMember(-192),
                _ => null
            },
            1343785127 => property switch
            {
                "Children" => GetKnownBamlMember(-83),
                _ => null
            },
            4100099324 => property switch
            {
                "Children" => GetKnownBamlMember(-84),
                _ => null
            },
            1000001 => property switch
            {
                "Content" => GetKnownBamlMember(-85),
                _ => null
            },
            101071616 => property switch
            {
                "Background" => GetKnownBamlMember(-86),
                "Children" => GetKnownBamlMember(-213),
                "IsItemsHost" => Create_BamlProperty_Panel_IsItemsHost(),
                _ => null
            },
            1001317 => property switch
            {
                "Data" => GetKnownBamlMember(-87),
                _ => null
            },
            649104411 => property switch
            {
                "Segments" => GetKnownBamlMember(-88),
                "IsClosed" => Create_BamlProperty_PathFigure_IsClosed(),
                "IsFilled" => Create_BamlProperty_PathFigure_IsFilled(),
                _ => null
            },
            213893085 => property switch
            {
                "Figures" => GetKnownBamlMember(-89),
                _ => null
            },
            115517852 => property switch
            {
                "Child" => GetKnownBamlMember(-90),
                "IsOpen" => GetKnownBamlMember(-91),
                "Placement" => GetKnownBamlMember(-92),
                "PopupAnimation" => GetKnownBamlMember(-93),
                _ => null
            },
            2231796391 => property switch
            {
                "Height" => GetKnownBamlMember(-94),
                "MaxHeight" => GetKnownBamlMember(-95),
                "MinHeight" => GetKnownBamlMember(-96),
                _ => null
            },
            1540591646 => property switch
            {
                "CanContentScroll" => GetKnownBamlMember(-97),
                "HorizontalScrollBarVisibility" => GetKnownBamlMember(-98),
                "VerticalScrollBarVisibility" => GetKnownBamlMember(-99),
                "Content" => GetKnownBamlMember(-227),
                _ => null
            },
            108152214 => property switch
            {
                "Fill" => GetKnownBamlMember(-100),
                "Stroke" => GetKnownBamlMember(-101),
                "StrokeThickness" => GetKnownBamlMember(-102),
                "StrokeLineJoin" => Create_BamlProperty_Shape_StrokeLineJoin(),
                "StrokeStartLineCap" => Create_BamlProperty_Shape_StrokeStartLineCap(),
                "StrokeEndLineCap" => Create_BamlProperty_Shape_StrokeEndLineCap(),
                "Stretch" => Create_BamlProperty_Shape_Stretch(),
                "StrokeMiterLimit" => Create_BamlProperty_Shape_StrokeMiterLimit(),
                _ => null
            },
            1089745292 => property switch
            {
                "Background" => GetKnownBamlMember(-103),
                "FontFamily" => GetKnownBamlMember(-104),
                "FontSize" => GetKnownBamlMember(-105),
                "FontStretch" => GetKnownBamlMember(-106),
                "FontStyle" => GetKnownBamlMember(-107),
                "FontWeight" => GetKnownBamlMember(-108),
                "Foreground" => GetKnownBamlMember(-109),
                "Text" => GetKnownBamlMember(-110),
                "TextDecorations" => GetKnownBamlMember(-111),
                "TextTrimming" => GetKnownBamlMember(-112),
                "TextWrapping" => GetKnownBamlMember(-113),
                "Inlines" => GetKnownBamlMember(-246),
                "TextAlignment" => Create_BamlProperty_TextBlock_TextAlignment(),
                _ => null
            },
            385774234 => property switch
            {
                "Text" => GetKnownBamlMember(-114),
                "IsReadOnly" => GetKnownBamlMember(-269),
                "TextWrapping" => Create_BamlProperty_TextBox_TextWrapping(),
                "TextAlignment" => Create_BamlProperty_TextBox_TextAlignment(),
                _ => null
            },
            2075696131 => property switch
            {
                "Background" => GetKnownBamlMember(-115),
                "FontFamily" => GetKnownBamlMember(-116),
                "FontSize" => GetKnownBamlMember(-117),
                "FontStretch" => GetKnownBamlMember(-118),
                "FontStyle" => GetKnownBamlMember(-119),
                "FontWeight" => GetKnownBamlMember(-120),
                "Foreground" => GetKnownBamlMember(-121),
                _ => null
            },
            3627706972 => property switch
            {
                "Children" => GetKnownBamlMember(-122),
                _ => null
            },
            118453917 => property switch
            {
                "IsDirectionReversed" => GetKnownBamlMember(-123),
                "Maximum" => GetKnownBamlMember(-124),
                "Minimum" => GetKnownBamlMember(-125),
                "Orientation" => GetKnownBamlMember(-126),
                "Value" => GetKnownBamlMember(-127),
                "ViewportSize" => GetKnownBamlMember(-128),
                "Thumb" => Create_BamlProperty_Track_Thumb(),
                "IncreaseRepeatButton" => Create_BamlProperty_Track_IncreaseRepeatButton(),
                "DecreaseRepeatButton" => Create_BamlProperty_Track_DecreaseRepeatButton(),
                _ => null
            },
            966650152 => property switch
            {
                "Children" => GetKnownBamlMember(-129),
                _ => null
            },
            1543239001 => property switch
            {
                "Children" => GetKnownBamlMember(-130),
                _ => null
            },
            4081990243 => property switch
            {
                "ClipToBounds" => GetKnownBamlMember(-131),
                "Focusable" => GetKnownBamlMember(-132),
                "IsEnabled" => GetKnownBamlMember(-133),
                "RenderTransform" => GetKnownBamlMember(-134),
                "Visibility" => GetKnownBamlMember(-135),
                "Uid" => Create_BamlProperty_UIElement_Uid(),
                "RenderTransformOrigin" => Create_BamlProperty_UIElement_RenderTransformOrigin(),
                "SnapsToDevicePixels" => Create_BamlProperty_UIElement_SnapsToDevicePixels(),
                "CommandBindings" => Create_BamlProperty_UIElement_CommandBindings(),
                "InputBindings" => Create_BamlProperty_UIElement_InputBindings(),
                "AllowDrop" => Create_BamlProperty_UIElement_AllowDrop(),
                _ => null
            },
            1489718377 => property switch
            {
                "Children" => GetKnownBamlMember(-136),
                _ => null
            },
            2369223502 => property switch
            {
                "Child" => GetKnownBamlMember(-138),
                _ => null
            },
            1535690395 => property switch
            {
                "Child" => GetKnownBamlMember(-139),
                _ => null
            },
            3699188754 => property switch
            {
                "Blocks" => GetKnownBamlMember(-140),
                _ => null
            },
            1752642139 => property switch
            {
                "Items" => GetKnownBamlMember(-141),
                _ => null
            },
            826277256 => property switch
            {
                "Child" => GetKnownBamlMember(-142),
                _ => null
            },
            1143319 => property switch
            {
                "Inlines" => GetKnownBamlMember(-143),
                _ => null
            },
            1583456952 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-144),
                _ => null
            },
            109056765 => property switch
            {
                "Child" => GetKnownBamlMember(-146),
                "Bullet" => Create_BamlProperty_BulletDecorator_Bullet(),
                _ => null
            },
            3705841878 => property switch
            {
                "Content" => GetKnownBamlMember(-147),
                _ => null
            },
            2361592662 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-149),
                _ => null
            },
            1618471045 => property switch
            {
                "Children" => GetKnownBamlMember(-150),
                _ => null
            },
            2420033511 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-151),
                _ => null
            },
            2742486520 => property switch
            {
                "Content" => GetKnownBamlMember(-152),
                _ => null
            },
            755422265 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-153),
                _ => null
            },
            1171637538 => property switch
            {
                "Items" => GetKnownBamlMember(-154),
                _ => null
            },
            2979510881 => property switch
            {
                "Content" => GetKnownBamlMember(-155),
                _ => null
            },
            3042134663 => property switch
            {
                "Items" => GetKnownBamlMember(-156),
                _ => null
            },
            3159584246 => property switch
            {
                "VisualTree" => GetKnownBamlMember(-157),
                "Triggers" => Create_BamlProperty_ControlTemplate_Triggers(),
                "TargetType" => Create_BamlProperty_ControlTemplate_TargetType(),
                _ => null
            },
            1376032174 => property switch
            {
                "VisualTree" => GetKnownBamlMember(-158),
                "Triggers" => Create_BamlProperty_DataTemplate_Triggers(),
                "DataTemplateKey" => Create_BamlProperty_DataTemplate_DataTemplateKey(),
                "DataType" => Create_BamlProperty_DataTemplate_DataType(),
                _ => null
            },
            1374402354 => property switch
            {
                "Setters" => GetKnownBamlMember(-159),
                "Value" => Create_BamlProperty_DataTrigger_Value(),
                "Binding" => Create_BamlProperty_DataTrigger_Binding(),
                _ => null
            },
            2615247465 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-160),
                _ => null
            },
            4019572119 => property switch
            {
                "Child" => GetKnownBamlMember(-161),
                _ => null
            },
            441893333 => property switch
            {
                "Document" => GetKnownBamlMember(-163),
                _ => null
            },
            3239315111 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-164),
                _ => null
            },
            4284496765 => property switch
            {
                "Actions" => GetKnownBamlMember(-165),
                "RoutedEvent" => Create_BamlProperty_EventTrigger_RoutedEvent(),
                "SourceName" => Create_BamlProperty_EventTrigger_SourceName(),
                _ => null
            },
            4206512190 => property switch
            {
                "Content" => GetKnownBamlMember(-166),
                _ => null
            },
            2443733648 => property switch
            {
                "Blocks" => GetKnownBamlMember(-167),
                _ => null
            },
            1831113161 => property switch
            {
                "Pages" => GetKnownBamlMember(-168),
                _ => null
            },
            372593541 => property switch
            {
                "References" => GetKnownBamlMember(-169),
                _ => null
            },
            3222460427 => property switch
            {
                "Children" => GetKnownBamlMember(-170),
                _ => null
            },
            4281390711 => property switch
            {
                "Blocks" => GetKnownBamlMember(-171),
                _ => null
            },
            1742124221 => property switch
            {
                "Blocks" => GetKnownBamlMember(-172),
                _ => null
            },
            2545175141 => property switch
            {
                "Document" => GetKnownBamlMember(-173),
                _ => null
            },
            3079776431 => property switch
            {
                "VisualTree" => GetKnownBamlMember(-174),
                "Template" => Create_BamlProperty_FrameworkTemplate_Template(),
                "Resources" => Create_BamlProperty_FrameworkTemplate_Resources(),
                _ => null
            },
            4253354066 => property switch
            {
                "Columns" => GetKnownBamlMember(-176),
                _ => null
            },
            411789920 => property switch
            {
                "Content" => GetKnownBamlMember(-177),
                _ => null
            },
            389898151 => property switch
            {
                "Content" => GetKnownBamlMember(-178),
                _ => null
            },
            732268889 => property switch
            {
                "Content" => GetKnownBamlMember(-179),
                _ => null
            },
            1663174964 => property switch
            {
                "VisualTree" => GetKnownBamlMember(-182),
                _ => null
            },
            1971172509 => property switch
            {
                "Children" => GetKnownBamlMember(-184),
                _ => null
            },
            2495415765 => property switch
            {
                "Child" => GetKnownBamlMember(-185),
                _ => null
            },
            2232234900 => property switch
            {
                "Child" => GetKnownBamlMember(-186),
                _ => null
            },
            3737794794 => property switch
            {
                "NameValue" => GetKnownBamlMember(-187),
                _ => null
            },
            486209962 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-188),
                _ => null
            },
            1197649600 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-189),
                _ => null
            },
            276220969 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-190),
                _ => null
            },
            3582123533 => property switch
            {
                "Inlines" => GetKnownBamlMember(-191),
                _ => null
            },
            374054883 => property switch
            {
                "VisualTree" => GetKnownBamlMember(-193),
                _ => null
            },
            100949204 => property switch
            {
                "Content" => GetKnownBamlMember(-194),
                _ => null
            },
            2575003659 => property switch
            {
                "GradientStops" => GetKnownBamlMember(-195),
                "StartPoint" => Create_BamlProperty_LinearGradientBrush_StartPoint(),
                "EndPoint" => Create_BamlProperty_LinearGradientBrush_EndPoint(),
                _ => null
            },
            1082836 => property switch
            {
                "ListItems" => GetKnownBamlMember(-196),
                _ => null
            },
            3251168569 => property switch
            {
                "Items" => GetKnownBamlMember(-197),
                _ => null
            },
            2579567368 => property switch
            {
                "Content" => GetKnownBamlMember(-198),
                _ => null
            },
            1957772275 => property switch
            {
                "Blocks" => GetKnownBamlMember(-199),
                _ => null
            },
            1971053987 => property switch
            {
                "Items" => GetKnownBamlMember(-200),
                _ => null
            },
            1169860818 => property switch
            {
                "Content" => GetKnownBamlMember(-201),
                _ => null
            },
            3589500084 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-202),
                _ => null
            },
            1041528 => property switch
            {
                "Items" => GetKnownBamlMember(-203),
                _ => null
            },
            2685586543 => property switch
            {
                "Items" => GetKnownBamlMember(-204),
                _ => null
            },
            2692991063 => property switch
            {
                "Items" => GetKnownBamlMember(-205),
                "Role" => Create_BamlProperty_MenuItem_Role(),
                "IsChecked" => Create_BamlProperty_MenuItem_IsChecked(),
                _ => null
            },
            3203967083 => property switch
            {
                "Children" => GetKnownBamlMember(-206),
                _ => null
            },
            3251291345 => property switch
            {
                "Bindings" => GetKnownBamlMember(-207),
                "Converter" => Create_BamlProperty_MultiBinding_Converter(),
                "ConverterParameter" => Create_BamlProperty_MultiBinding_ConverterParameter(),
                _ => null
            },
            141114174 => property switch
            {
                "Setters" => GetKnownBamlMember(-208),
                "Conditions" => Create_BamlProperty_MultiDataTrigger_Conditions(),
                _ => null
            },
            1888893854 => property switch
            {
                "Setters" => GetKnownBamlMember(-209),
                "Conditions" => Create_BamlProperty_MultiTrigger_Conditions(),
                _ => null
            },
            489623484 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-210),
                _ => null
            },
            3329578860 => property switch
            {
                "Child" => GetKnownBamlMember(-211),
                _ => null
            },
            1539399457 => property switch
            {
                "Content" => GetKnownBamlMember(-212),
                _ => null
            },
            1481865686 => property switch
            {
                "Inlines" => GetKnownBamlMember(-214),
                _ => null
            },
            3221949491 => property switch
            {
                "Children" => GetKnownBamlMember(-215),
                _ => null
            },
            3250492243 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-216),
                _ => null
            },
            4060568379 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-217),
                _ => null
            },
            1940998317 => property switch
            {
                "Bindings" => GetKnownBamlMember(-218),
                _ => null
            },
            1366062463 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-219),
                _ => null
            },
            3215452047 => property switch
            {
                "GradientStops" => GetKnownBamlMember(-220),
                _ => null
            },
            1262679173 => property switch
            {
                "Content" => GetKnownBamlMember(-221),
                _ => null
            },
            4013926948 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-222),
                _ => null
            },
            3359941107 => property switch
            {
                "Content" => GetKnownBamlMember(-223),
                _ => null
            },
            4130373030 => property switch
            {
                "Document" => GetKnownBamlMember(-224),
                "IsReadOnly" => GetKnownBamlMember(-270),
                _ => null
            },
            1536792507 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-225),
                _ => null
            },
            11927 => property switch
            {
                "Text" => GetKnownBamlMember(-226),
                _ => null
            },
            2495870938 => property switch
            {
                "Blocks" => GetKnownBamlMember(-228),
                _ => null
            },
            1509448966 => property switch
            {
                "Items" => GetKnownBamlMember(-229),
                _ => null
            },
            3423765539 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-230),
                _ => null
            },
            1362944236 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-231),
                _ => null
            },
            1152419 => property switch
            {
                "Inlines" => GetKnownBamlMember(-232),
                _ => null
            },
            2127983347 => property switch
            {
                "Children" => GetKnownBamlMember(-233),
                "Orientation" => Create_BamlProperty_StackPanel_Orientation(),
                _ => null
            },
            3803038822 => property switch
            {
                "Items" => GetKnownBamlMember(-234),
                _ => null
            },
            2195627365 => property switch
            {
                "Content" => GetKnownBamlMember(-235),
                _ => null
            },
            3693620786 => property switch
            {
                "Children" => GetKnownBamlMember(-236),
                _ => null
            },
            2579011428 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-237),
                _ => null
            },
            120760246 => property switch
            {
                "Setters" => GetKnownBamlMember(-238),
                "TargetType" => Create_BamlProperty_Style_TargetType(),
                "Triggers" => Create_BamlProperty_Style_Triggers(),
                "BasedOn" => Create_BamlProperty_Style_BasedOn(),
                "Resources" => Create_BamlProperty_Style_Resources(),
                _ => null
            },
            671959932 => property switch
            {
                "Items" => GetKnownBamlMember(-239),
                _ => null
            },
            3256889750 => property switch
            {
                "Content" => GetKnownBamlMember(-240),
                _ => null
            },
            3237288451 => property switch
            {
                "Children" => GetKnownBamlMember(-241),
                _ => null
            },
            100949904 => property switch
            {
                "RowGroups" => GetKnownBamlMember(-242),
                _ => null
            },
            3145595724 => property switch
            {
                "Blocks" => GetKnownBamlMember(-243),
                _ => null
            },
            1859848980 => property switch
            {
                "Cells" => GetKnownBamlMember(-244),
                _ => null
            },
            3051751957 => property switch
            {
                "Rows" => GetKnownBamlMember(-245),
                _ => null
            },
            2134797854 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-247),
                _ => null
            },
            1516882570 => property switch
            {
                "Content" => GetKnownBamlMember(-248),
                _ => null
            },
            1462776703 => property switch
            {
                "Items" => GetKnownBamlMember(-249),
                "Orientation" => Create_BamlProperty_ToolBar_Orientation(),
                _ => null
            },
            4085468031 => property switch
            {
                "Children" => GetKnownBamlMember(-250),
                _ => null
            },
            1646651323 => property switch
            {
                "Children" => GetKnownBamlMember(-251),
                _ => null
            },
            1891671667 => property switch
            {
                "ToolBars" => GetKnownBamlMember(-252),
                _ => null
            },
            1462961127 => property switch
            {
                "Content" => GetKnownBamlMember(-253),
                _ => null
            },
            971718127 => property switch
            {
                "Items" => GetKnownBamlMember(-254),
                _ => null
            },
            908592222 => property switch
            {
                "Items" => GetKnownBamlMember(-255),
                _ => null
            },
            2299171064 => property switch
            {
                "Setters" => GetKnownBamlMember(-256),
                "Value" => Create_BamlProperty_Trigger_Value(),
                "SourceName" => Create_BamlProperty_Trigger_SourceName(),
                "Property" => Create_BamlProperty_Trigger_Property(),
                _ => null
            },
            4251506749 => property switch
            {
                "Inlines" => GetKnownBamlMember(-257),
                _ => null
            },
            3726396217 => property switch
            {
                "Children" => GetKnownBamlMember(-258),
                _ => null
            },
            4049813583 => property switch
            {
                "Content" => GetKnownBamlMember(-259),
                _ => null
            },
            2006016895 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-260),
                _ => null
            },
            1631317593 => property switch
            {
                "KeyFrames" => GetKnownBamlMember(-261),
                _ => null
            },
            1797740290 => property switch
            {
                "Child" => GetKnownBamlMember(-262),
                _ => null
            },
            282171645 => property switch
            {
                "Children" => GetKnownBamlMember(-263),
                _ => null
            },
            1133493129 => property switch
            {
                "Children" => GetKnownBamlMember(-264),
                _ => null
            },
            1133525638 => property switch
            {
                "Children" => GetKnownBamlMember(-265),
                _ => null
            },
            2450772053 => property switch
            {
                "Content" => GetKnownBamlMember(-266),
                "ResizeMode" => Create_BamlProperty_Window_ResizeMode(),
                "WindowState" => Create_BamlProperty_Window_WindowState(),
                "Title" => Create_BamlProperty_Window_Title(),
                "AllowsTransparency" => Create_BamlProperty_Window_AllowsTransparency(),
                _ => null
            },
            15810163 => property switch
            {
                "Children" => GetKnownBamlMember(-267),
                _ => null
            },
            3607421190 => property switch
            {
                "XmlSerializer" => GetKnownBamlMember(-268),
                "XPath" => Create_BamlProperty_XmlDataProvider_XPath(),
                _ => null
            },
            2040874456 => property switch
            {
                "Value" => Create_BamlProperty_Setter_Value(),
                "TargetName" => Create_BamlProperty_Setter_TargetName(),
                "Property" => Create_BamlProperty_Setter_Property(),
                _ => null
            },
            2714779469 => property switch
            {
                "Path" => Create_BamlProperty_Binding_Path(),
                "Converter" => Create_BamlProperty_Binding_Converter(),
                "Source" => Create_BamlProperty_Binding_Source(),
                "RelativeSource" => Create_BamlProperty_Binding_RelativeSource(),
                "Mode" => Create_BamlProperty_Binding_Mode(),
                "ElementName" => Create_BamlProperty_Binding_ElementName(),
                "UpdateSourceTrigger" => Create_BamlProperty_Binding_UpdateSourceTrigger(),
                "XPath" => Create_BamlProperty_Binding_XPath(),
                "ConverterParameter" => Create_BamlProperty_Binding_ConverterParameter(),
                _ => null
            },
            2189110588 => property switch
            {
                "ResourceId" => Create_BamlProperty_ComponentResourceKey_ResourceId(),
                "TypeInTargetAssembly" => Create_BamlProperty_ComponentResourceKey_TypeInTargetAssembly(),
                _ => null
            },
            1796721919 => property switch
            {
                "BeginTime" => Create_BamlProperty_Timeline_BeginTime(),
                _ => null
            },
            4254925692 => property switch
            {
                "DeferrableContent" => Create_BamlProperty_ResourceDictionary_DeferrableContent(),
                "Source" => Create_BamlProperty_ResourceDictionary_Source(),
                "MergedDictionaries" => Create_BamlProperty_ResourceDictionary_MergedDictionaries(),
                _ => null
            },
            1147347271 => property switch
            {
                "AncestorType" => Create_BamlProperty_RelativeSource_AncestorType(),
                _ => null
            },
            790939867 => property switch
            {
                "Resources" => Create_BamlProperty_Application_Resources(),
                _ => null
            },
            2699530403 => property switch
            {
                "Command" => Create_BamlProperty_CommandBinding_Command(),
                _ => null
            },
            2006957996 => property switch
            {
                "Property" => Create_BamlProperty_Condition_Property(),
                "Value" => Create_BamlProperty_Condition_Value(),
                "Binding" => Create_BamlProperty_Condition_Binding(),
                _ => null
            },
            137005044 => property switch
            {
                "FallbackValue" => Create_BamlProperty_BindingBase_FallbackValue(),
                _ => null
            },
            350834986 => property switch
            {
                "TileMode" => Create_BamlProperty_TileBrush_TileMode(),
                "ViewboxUnits" => Create_BamlProperty_TileBrush_ViewboxUnits(),
                "ViewportUnits" => Create_BamlProperty_TileBrush_ViewportUnits(),
                _ => null
            },
            2108852657 => property switch
            {
                "Pen" => Create_BamlProperty_GeometryDrawing_Pen(),
                _ => null
            },
            3750147462 => property switch
            {
                "Command" => Create_BamlProperty_InputBinding_Command(),
                _ => null
            },
            4223882185 => property switch
            {
                "Gesture" => Create_BamlProperty_KeyBinding_Gesture(),
                "Key" => Create_BamlProperty_KeyBinding_Key(),
                _ => null
            },
            3936355701 => property switch
            {
                "Orientation" => Create_BamlProperty_ScrollBar_Orientation(),
                _ => null
            },
            837389320 => property switch
            {
                "SharedSizeGroup" => Create_BamlProperty_DefinitionBase_SharedSizeGroup(),
                _ => null
            },
            112414925 => property switch
            {
                "TextAlignment" => Create_BamlProperty_Block_TextAlignment(),
                _ => null
            },
            10311 => property switch
            {
                "LineJoin" => Create_BamlProperty_Pen_LineJoin(),
                _ => null
            },
            2246554763 => property switch
            {
                "Color" => Create_BamlProperty_SolidColorBrush_Color(),
                _ => null
            },
            118659550 => property switch
            {
                "Opacity" => Create_BamlProperty_Brush_Opacity(),
                _ => null
            },
            3484345457 => property switch
            {
                "AcceptsTab" => Create_BamlProperty_TextBoxBase_AcceptsTab(),
                "VerticalScrollBarVisibility" => Create_BamlProperty_TextBoxBase_VerticalScrollBarVisibility(),
                "HorizontalScrollBarVisibility" => Create_BamlProperty_TextBoxBase_HorizontalScrollBarVisibility(),
                _ => null
            },
            2067968796 => property switch
            {
                "IsStroked" => Create_BamlProperty_PathSegment_IsStroked(),
                _ => null
            },
            118454921 => property switch
            {
                "JournalOwnership" => Create_BamlProperty_Frame_JournalOwnership(),
                "NavigationUIVisibility" => Create_BamlProperty_Frame_NavigationUIVisibility(),
                _ => null
            },
            4272319926 => property switch
            {
                "ObjectType" => Create_BamlProperty_ObjectDataProvider_ObjectType(),
                _ => null
            },
            _ => null
        };
    }

    internal WpfKnownMember CreateKnownAttachableMember(string type, string property)
    {
        var hash = GetTypeNameHashForPropeties(type);
        return hash switch
        {
            1236602933 => property switch
            {
                "Dock" => GetKnownBamlMember(-39),
                _ => null
            },
            1173619 => property switch
            {
                "Column" => GetKnownBamlMember(-61),
                "ColumnSpan" => GetKnownBamlMember(-62),
                "Row" => GetKnownBamlMember(-63),
                "RowSpan" => GetKnownBamlMember(-64),
                _ => null
            },
            1618471045 => property switch
            {
                "Top" => Create_BamlProperty_Canvas_Top(),
                "Left" => Create_BamlProperty_Canvas_Left(),
                "Bottom" => Create_BamlProperty_Canvas_Bottom(),
                "Right" => Create_BamlProperty_Canvas_Right(),
                _ => null
            },
            1509448966 => property switch
            {
                "IsSelected" => Create_BamlProperty_Selector_IsSelected(),
                _ => null
            },
            3693620786 => property switch
            {
                "TargetName" => Create_BamlProperty_Storyboard_TargetName(),
                "TargetProperty" => Create_BamlProperty_Storyboard_TargetProperty(),
                _ => null
            },
            1133493129 => property switch
            {
                "IsVirtualizing" => Create_BamlProperty_VirtualizingPanel_IsVirtualizing(),
                _ => null
            },
            3749867153 => property switch
            {
                "NameScope" => Create_BamlProperty_NameScope_NameScope(),
                _ => null
            },
            378630271 => property switch
            {
                "JournalEntryPosition" => Create_BamlProperty_JournalEntryUnifiedViewConverter_JournalEntryPosition(),
                _ => null
            },
            249275044 => property switch
            {
                "DirectionalNavigation" => Create_BamlProperty_KeyboardNavigation_DirectionalNavigation(),
                "TabNavigation" => Create_BamlProperty_KeyboardNavigation_TabNavigation(),
                _ => null
            },
            3951806740 => property switch
            {
                "ToolTip" => Create_BamlProperty_ToolTipService_ToolTip(),
                _ => null
            },
            _ => null
        };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_AccessText_Text()
    {
        var type = typeof(AccessText);
        var dp = AccessText.TextProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(AccessText)), // DeclaringType
            "Text", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_BeginStoryboard_Storyboard()
    {
        var type = typeof(BeginStoryboard);
        var dp = BeginStoryboard.StoryboardProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(BeginStoryboard)), // DeclaringType
            "Storyboard", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_BitmapEffectGroup_Children()
    {
        var type = typeof(BitmapEffectGroup);
        var dp = BitmapEffectGroup.ChildrenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(BitmapEffectGroup)), // DeclaringType
            "Children", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Border_Background()
    {
        var type = typeof(Border);
        var dp = Border.BackgroundProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Border)), // DeclaringType
            "Background", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Border_BorderBrush()
    {
        var type = typeof(Border);
        var dp = Border.BorderBrushProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Border)), // DeclaringType
            "BorderBrush", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Border_BorderThickness()
    {
        var type = typeof(Border);
        var dp = Border.BorderThicknessProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Border)), // DeclaringType
            "BorderThickness", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(ThicknessConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ButtonBase_Command()
    {
        var type = typeof(ButtonBase);
        var dp = ButtonBase.CommandProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ButtonBase)), // DeclaringType
            "Command", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(CommandConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ButtonBase_CommandParameter()
    {
        var type = typeof(ButtonBase);
        var dp = ButtonBase.CommandParameterProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ButtonBase)), // DeclaringType
            "CommandParameter", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ButtonBase_CommandTarget()
    {
        var type = typeof(ButtonBase);
        var dp = ButtonBase.CommandTargetProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ButtonBase)), // DeclaringType
            "CommandTarget", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ButtonBase_IsPressed()
    {
        var type = typeof(ButtonBase);
        var dp = ButtonBase.IsPressedProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ButtonBase)), // DeclaringType
            "IsPressed", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter),
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ColumnDefinition_MaxWidth()
    {
        var type = typeof(ColumnDefinition);
        var dp = ColumnDefinition.MaxWidthProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ColumnDefinition)), // DeclaringType
            "MaxWidth", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ColumnDefinition_MinWidth()
    {
        var type = typeof(ColumnDefinition);
        var dp = ColumnDefinition.MinWidthProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ColumnDefinition)), // DeclaringType
            "MinWidth", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ColumnDefinition_Width()
    {
        var type = typeof(ColumnDefinition);
        var dp = ColumnDefinition.WidthProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ColumnDefinition)), // DeclaringType
            "Width", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(GridLengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ContentControl_Content()
    {
        var type = typeof(ContentControl);
        var dp = ContentControl.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ContentControl)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ContentControl_ContentTemplate()
    {
        var type = typeof(ContentControl);
        var dp = ContentControl.ContentTemplateProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ContentControl)), // DeclaringType
            "ContentTemplate", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ContentControl_ContentTemplateSelector()
    {
        var type = typeof(ContentControl);
        var dp = ContentControl.ContentTemplateSelectorProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ContentControl)), // DeclaringType
            "ContentTemplateSelector", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ContentControl_HasContent()
    {
        var type = typeof(ContentControl);
        var dp = ContentControl.HasContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ContentControl)), // DeclaringType
            "HasContent", // Name
            dp, // DependencyProperty
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter),
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ContentElement_Focusable()
    {
        var type = typeof(ContentElement);
        var dp = ContentElement.FocusableProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ContentElement)), // DeclaringType
            "Focusable", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ContentPresenter_Content()
    {
        var type = typeof(ContentPresenter);
        var dp = ContentPresenter.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ContentPresenter)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ContentPresenter_ContentSource()
    {
        var type = typeof(ContentPresenter);
        var dp = ContentPresenter.ContentSourceProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ContentPresenter)), // DeclaringType
            "ContentSource", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ContentPresenter_ContentTemplate()
    {
        var type = typeof(ContentPresenter);
        var dp = ContentPresenter.ContentTemplateProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ContentPresenter)), // DeclaringType
            "ContentTemplate", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ContentPresenter_ContentTemplateSelector()
    {
        var type = typeof(ContentPresenter);
        var dp = ContentPresenter.ContentTemplateSelectorProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ContentPresenter)), // DeclaringType
            "ContentTemplateSelector", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ContentPresenter_RecognizesAccessKey()
    {
        var type = typeof(ContentPresenter);
        var dp = ContentPresenter.RecognizesAccessKeyProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ContentPresenter)), // DeclaringType
            "RecognizesAccessKey", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_Background()
    {
        var type = typeof(Control);
        var dp = Control.BackgroundProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "Background", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_BorderBrush()
    {
        var type = typeof(Control);
        var dp = Control.BorderBrushProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "BorderBrush", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_BorderThickness()
    {
        var type = typeof(Control);
        var dp = Control.BorderThicknessProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "BorderThickness", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(ThicknessConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_FontFamily()
    {
        var type = typeof(Control);
        var dp = Control.FontFamilyProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "FontFamily", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontFamilyConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_FontSize()
    {
        var type = typeof(Control);
        var dp = Control.FontSizeProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "FontSize", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontSizeConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_FontStretch()
    {
        var type = typeof(Control);
        var dp = Control.FontStretchProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "FontStretch", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontStretchConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_FontStyle()
    {
        var type = typeof(Control);
        var dp = Control.FontStyleProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "FontStyle", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontStyleConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_FontWeight()
    {
        var type = typeof(Control);
        var dp = Control.FontWeightProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "FontWeight", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontWeightConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_Foreground()
    {
        var type = typeof(Control);
        var dp = Control.ForegroundProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "Foreground", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_HorizontalContentAlignment()
    {
        var type = typeof(Control);
        var dp = Control.HorizontalContentAlignmentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "HorizontalContentAlignment", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(HorizontalAlignment)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_IsTabStop()
    {
        var type = typeof(Control);
        var dp = Control.IsTabStopProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "IsTabStop", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_Padding()
    {
        var type = typeof(Control);
        var dp = Control.PaddingProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "Padding", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(ThicknessConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_TabIndex()
    {
        var type = typeof(Control);
        var dp = Control.TabIndexProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "TabIndex", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(Int32Converter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_Template()
    {
        var type = typeof(Control);
        var dp = Control.TemplateProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "Template", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Control_VerticalContentAlignment()
    {
        var type = typeof(Control);
        var dp = Control.VerticalContentAlignmentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Control)), // DeclaringType
            "VerticalContentAlignment", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(VerticalAlignment)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DockPanel_Dock()
    {
        var type = typeof(DockPanel);
        var dp = DockPanel.DockProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DockPanel)), // DeclaringType
            "Dock", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(Dock)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DockPanel_LastChildFill()
    {
        var type = typeof(DockPanel);
        var dp = DockPanel.LastChildFillProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DockPanel)), // DeclaringType
            "LastChildFill", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DocumentViewerBase_Document()
    {
        var type = typeof(DocumentViewerBase);
        var dp = DocumentViewerBase.DocumentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DocumentViewerBase)), // DeclaringType
            "Document", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DrawingGroup_Children()
    {
        var type = typeof(DrawingGroup);
        var dp = DrawingGroup.ChildrenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DrawingGroup)), // DeclaringType
            "Children", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FlowDocumentReader_Document()
    {
        var type = typeof(FlowDocumentReader);
        var dp = FlowDocumentReader.DocumentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FlowDocumentReader)), // DeclaringType
            "Document", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FlowDocumentScrollViewer_Document()
    {
        var type = typeof(FlowDocumentScrollViewer);
        var dp = FlowDocumentScrollViewer.DocumentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FlowDocumentScrollViewer)), // DeclaringType
            "Document", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkContentElement_Style()
    {
        var type = typeof(FrameworkContentElement);
        var dp = FrameworkContentElement.StyleProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkContentElement)), // DeclaringType
            "Style", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_FlowDirection()
    {
        var type = typeof(FrameworkElement);
        var dp = FrameworkElement.FlowDirectionProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "FlowDirection", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FlowDirection)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_Height()
    {
        var type = typeof(FrameworkElement);
        var dp = FrameworkElement.HeightProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "Height", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_HorizontalAlignment()
    {
        var type = typeof(FrameworkElement);
        var dp = FrameworkElement.HorizontalAlignmentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "HorizontalAlignment", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(HorizontalAlignment)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_Margin()
    {
        var type = typeof(FrameworkElement);
        var dp = FrameworkElement.MarginProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "Margin", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(ThicknessConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_MaxHeight()
    {
        var type = typeof(FrameworkElement);
        var dp = FrameworkElement.MaxHeightProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "MaxHeight", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_MaxWidth()
    {
        var type = typeof(FrameworkElement);
        var dp = FrameworkElement.MaxWidthProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "MaxWidth", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_MinHeight()
    {
        var type = typeof(FrameworkElement);
        var dp = FrameworkElement.MinHeightProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "MinHeight", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_MinWidth()
    {
        var type = typeof(FrameworkElement);
        var dp = FrameworkElement.MinWidthProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "MinWidth", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_Name()
    {
        var type = typeof(FrameworkElement);
        var dp = FrameworkElement.NameProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "Name", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_Style()
    {
        var type = typeof(FrameworkElement);
        var dp = FrameworkElement.StyleProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "Style", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_VerticalAlignment()
    {
        var type = typeof(FrameworkElement);
        var dp = FrameworkElement.VerticalAlignmentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "VerticalAlignment", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(VerticalAlignment)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_Width()
    {
        var type = typeof(FrameworkElement);
        var dp = FrameworkElement.WidthProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "Width", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_GeneralTransformGroup_Children()
    {
        var type = typeof(GeneralTransformGroup);
        var dp = GeneralTransformGroup.ChildrenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(GeneralTransformGroup)), // DeclaringType
            "Children", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_GeometryGroup_Children()
    {
        var type = typeof(GeometryGroup);
        var dp = GeometryGroup.ChildrenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(GeometryGroup)), // DeclaringType
            "Children", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_GradientBrush_GradientStops()
    {
        var type = typeof(GradientBrush);
        var dp = GradientBrush.GradientStopsProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(GradientBrush)), // DeclaringType
            "GradientStops", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Grid_Column()
    {
        var type = typeof(Grid);
        var dp = Grid.ColumnProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Grid)), // DeclaringType
            "Column", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(Int32Converter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Grid_ColumnSpan()
    {
        var type = typeof(Grid);
        var dp = Grid.ColumnSpanProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Grid)), // DeclaringType
            "ColumnSpan", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(Int32Converter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Grid_Row()
    {
        var type = typeof(Grid);
        var dp = Grid.RowProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Grid)), // DeclaringType
            "Row", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(Int32Converter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Grid_RowSpan()
    {
        var type = typeof(Grid);
        var dp = Grid.RowSpanProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Grid)), // DeclaringType
            "RowSpan", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(Int32Converter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_GridViewColumn_Header()
    {
        var type = typeof(GridViewColumn);
        var dp = GridViewColumn.HeaderProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(GridViewColumn)), // DeclaringType
            "Header", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_HeaderedContentControl_HasHeader()
    {
        var type = typeof(HeaderedContentControl);
        var dp = HeaderedContentControl.HasHeaderProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(HeaderedContentControl)), // DeclaringType
            "HasHeader", // Name
            dp, // DependencyProperty
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter),
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_HeaderedContentControl_Header()
    {
        var type = typeof(HeaderedContentControl);
        var dp = HeaderedContentControl.HeaderProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(HeaderedContentControl)), // DeclaringType
            "Header", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_HeaderedContentControl_HeaderTemplate()
    {
        var type = typeof(HeaderedContentControl);
        var dp = HeaderedContentControl.HeaderTemplateProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(HeaderedContentControl)), // DeclaringType
            "HeaderTemplate", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_HeaderedContentControl_HeaderTemplateSelector()
    {
        var type = typeof(HeaderedContentControl);
        var dp = HeaderedContentControl.HeaderTemplateSelectorProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(HeaderedContentControl)), // DeclaringType
            "HeaderTemplateSelector", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_HeaderedItemsControl_HasHeader()
    {
        var type = typeof(HeaderedItemsControl);
        var dp = HeaderedItemsControl.HasHeaderProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(HeaderedItemsControl)), // DeclaringType
            "HasHeader", // Name
            dp, // DependencyProperty
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter),
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_HeaderedItemsControl_Header()
    {
        var type = typeof(HeaderedItemsControl);
        var dp = HeaderedItemsControl.HeaderProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(HeaderedItemsControl)), // DeclaringType
            "Header", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_HeaderedItemsControl_HeaderTemplate()
    {
        var type = typeof(HeaderedItemsControl);
        var dp = HeaderedItemsControl.HeaderTemplateProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(HeaderedItemsControl)), // DeclaringType
            "HeaderTemplate", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_HeaderedItemsControl_HeaderTemplateSelector()
    {
        var type = typeof(HeaderedItemsControl);
        var dp = HeaderedItemsControl.HeaderTemplateSelectorProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(HeaderedItemsControl)), // DeclaringType
            "HeaderTemplateSelector", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Hyperlink_NavigateUri()
    {
        var type = typeof(Hyperlink);
        var dp = Hyperlink.NavigateUriProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Hyperlink)), // DeclaringType
            "NavigateUri", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(UriTypeConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Image_Source()
    {
        var type = typeof(Image);
        var dp = Image.SourceProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Image)), // DeclaringType
            "Source", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(ImageSourceConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Image_Stretch()
    {
        var type = typeof(Image);
        var dp = Image.StretchProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Image)), // DeclaringType
            "Stretch", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(Stretch)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ItemsControl_ItemContainerStyle()
    {
        var type = typeof(ItemsControl);
        var dp = ItemsControl.ItemContainerStyleProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ItemsControl)), // DeclaringType
            "ItemContainerStyle", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ItemsControl_ItemContainerStyleSelector()
    {
        var type = typeof(ItemsControl);
        var dp = ItemsControl.ItemContainerStyleSelectorProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ItemsControl)), // DeclaringType
            "ItemContainerStyleSelector", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ItemsControl_ItemTemplate()
    {
        var type = typeof(ItemsControl);
        var dp = ItemsControl.ItemTemplateProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ItemsControl)), // DeclaringType
            "ItemTemplate", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ItemsControl_ItemTemplateSelector()
    {
        var type = typeof(ItemsControl);
        var dp = ItemsControl.ItemTemplateSelectorProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ItemsControl)), // DeclaringType
            "ItemTemplateSelector", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ItemsControl_ItemsPanel()
    {
        var type = typeof(ItemsControl);
        var dp = ItemsControl.ItemsPanelProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ItemsControl)), // DeclaringType
            "ItemsPanel", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ItemsControl_ItemsSource()
    {
        var type = typeof(ItemsControl);
        var dp = ItemsControl.ItemsSourceProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ItemsControl)), // DeclaringType
            "ItemsSource", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MaterialGroup_Children()
    {
        var type = typeof(MaterialGroup);
        var dp = MaterialGroup.ChildrenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MaterialGroup)), // DeclaringType
            "Children", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Model3DGroup_Children()
    {
        var type = typeof(Model3DGroup);
        var dp = Model3DGroup.ChildrenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Model3DGroup)), // DeclaringType
            "Children", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Page_Content()
    {
        var type = typeof(Page);
        var dp = Page.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Page)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Panel_Background()
    {
        var type = typeof(Panel);
        var dp = Panel.BackgroundProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Panel)), // DeclaringType
            "Background", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Path_Data()
    {
        var type = typeof(Path);
        var dp = Path.DataProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Path)), // DeclaringType
            "Data", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(GeometryConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_PathFigure_Segments()
    {
        var type = typeof(PathFigure);
        var dp = PathFigure.SegmentsProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(PathFigure)), // DeclaringType
            "Segments", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_PathGeometry_Figures()
    {
        var type = typeof(PathGeometry);
        var dp = PathGeometry.FiguresProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(PathGeometry)), // DeclaringType
            "Figures", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(PathFigureCollectionConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Popup_Child()
    {
        var type = typeof(Popup);
        var dp = Popup.ChildProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Popup)), // DeclaringType
            "Child", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Popup_IsOpen()
    {
        var type = typeof(Popup);
        var dp = Popup.IsOpenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Popup)), // DeclaringType
            "IsOpen", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Popup_Placement()
    {
        var type = typeof(Popup);
        var dp = Popup.PlacementProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Popup)), // DeclaringType
            "Placement", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(PlacementMode)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Popup_PopupAnimation()
    {
        var type = typeof(Popup);
        var dp = Popup.PopupAnimationProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Popup)), // DeclaringType
            "PopupAnimation", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(PopupAnimation)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_RowDefinition_Height()
    {
        var type = typeof(RowDefinition);
        var dp = RowDefinition.HeightProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(RowDefinition)), // DeclaringType
            "Height", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(GridLengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_RowDefinition_MaxHeight()
    {
        var type = typeof(RowDefinition);
        var dp = RowDefinition.MaxHeightProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(RowDefinition)), // DeclaringType
            "MaxHeight", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_RowDefinition_MinHeight()
    {
        var type = typeof(RowDefinition);
        var dp = RowDefinition.MinHeightProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(RowDefinition)), // DeclaringType
            "MinHeight", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ScrollViewer_CanContentScroll()
    {
        var type = typeof(ScrollViewer);
        var dp = ScrollViewer.CanContentScrollProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ScrollViewer)), // DeclaringType
            "CanContentScroll", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ScrollViewer_HorizontalScrollBarVisibility()
    {
        var type = typeof(ScrollViewer);
        var dp = ScrollViewer.HorizontalScrollBarVisibilityProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ScrollViewer)), // DeclaringType
            "HorizontalScrollBarVisibility", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(ScrollBarVisibility)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ScrollViewer_VerticalScrollBarVisibility()
    {
        var type = typeof(ScrollViewer);
        var dp = ScrollViewer.VerticalScrollBarVisibilityProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ScrollViewer)), // DeclaringType
            "VerticalScrollBarVisibility", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(ScrollBarVisibility)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Shape_Fill()
    {
        var type = typeof(Shape);
        var dp = Shape.FillProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Shape)), // DeclaringType
            "Fill", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Shape_Stroke()
    {
        var type = typeof(Shape);
        var dp = Shape.StrokeProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Shape)), // DeclaringType
            "Stroke", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Shape_StrokeThickness()
    {
        var type = typeof(Shape);
        var dp = Shape.StrokeThicknessProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Shape)), // DeclaringType
            "StrokeThickness", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_Background()
    {
        var type = typeof(TextBlock);
        var dp = TextBlock.BackgroundProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "Background", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_FontFamily()
    {
        var type = typeof(TextBlock);
        var dp = TextBlock.FontFamilyProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "FontFamily", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontFamilyConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_FontSize()
    {
        var type = typeof(TextBlock);
        var dp = TextBlock.FontSizeProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "FontSize", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontSizeConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_FontStretch()
    {
        var type = typeof(TextBlock);
        var dp = TextBlock.FontStretchProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "FontStretch", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontStretchConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_FontStyle()
    {
        var type = typeof(TextBlock);
        var dp = TextBlock.FontStyleProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "FontStyle", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontStyleConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_FontWeight()
    {
        var type = typeof(TextBlock);
        var dp = TextBlock.FontWeightProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "FontWeight", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontWeightConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_Foreground()
    {
        var type = typeof(TextBlock);
        var dp = TextBlock.ForegroundProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "Foreground", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_Text()
    {
        var type = typeof(TextBlock);
        var dp = TextBlock.TextProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "Text", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_TextDecorations()
    {
        var type = typeof(TextBlock);
        var dp = TextBlock.TextDecorationsProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "TextDecorations", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(TextDecorationCollectionConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_TextTrimming()
    {
        var type = typeof(TextBlock);
        var dp = TextBlock.TextTrimmingProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "TextTrimming", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(TextTrimming)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_TextWrapping()
    {
        var type = typeof(TextBlock);
        var dp = TextBlock.TextWrappingProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "TextWrapping", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(TextWrapping)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBox_Text()
    {
        var type = typeof(TextBox);
        var dp = TextBox.TextProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBox)), // DeclaringType
            "Text", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBox_IsReadOnly()
    {
        var type = typeof(TextBox);
        var dp = TextBox.IsReadOnlyProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBox)), // DeclaringType
            "IsReadOnly", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextElement_Background()
    {
        var type = typeof(TextElement);
        var dp = TextElement.BackgroundProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextElement)), // DeclaringType
            "Background", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextElement_FontFamily()
    {
        var type = typeof(TextElement);
        var dp = TextElement.FontFamilyProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextElement)), // DeclaringType
            "FontFamily", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontFamilyConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextElement_FontSize()
    {
        var type = typeof(TextElement);
        var dp = TextElement.FontSizeProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextElement)), // DeclaringType
            "FontSize", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontSizeConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextElement_FontStretch()
    {
        var type = typeof(TextElement);
        var dp = TextElement.FontStretchProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextElement)), // DeclaringType
            "FontStretch", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontStretchConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextElement_FontStyle()
    {
        var type = typeof(TextElement);
        var dp = TextElement.FontStyleProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextElement)), // DeclaringType
            "FontStyle", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontStyleConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextElement_FontWeight()
    {
        var type = typeof(TextElement);
        var dp = TextElement.FontWeightProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextElement)), // DeclaringType
            "FontWeight", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(FontWeightConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextElement_Foreground()
    {
        var type = typeof(TextElement);
        var dp = TextElement.ForegroundProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextElement)), // DeclaringType
            "Foreground", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TimelineGroup_Children()
    {
        var type = typeof(TimelineGroup);
        var dp = TimelineGroup.ChildrenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TimelineGroup)), // DeclaringType
            "Children", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Track_IsDirectionReversed()
    {
        var type = typeof(Track);
        var dp = Track.IsDirectionReversedProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Track)), // DeclaringType
            "IsDirectionReversed", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Track_Maximum()
    {
        var type = typeof(Track);
        var dp = Track.MaximumProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Track)), // DeclaringType
            "Maximum", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(DoubleConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Track_Minimum()
    {
        var type = typeof(Track);
        var dp = Track.MinimumProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Track)), // DeclaringType
            "Minimum", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(DoubleConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Track_Orientation()
    {
        var type = typeof(Track);
        var dp = Track.OrientationProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Track)), // DeclaringType
            "Orientation", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(Orientation)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Track_Value()
    {
        var type = typeof(Track);
        var dp = Track.ValueProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Track)), // DeclaringType
            "Value", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(DoubleConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Track_ViewportSize()
    {
        var type = typeof(Track);
        var dp = Track.ViewportSizeProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Track)), // DeclaringType
            "ViewportSize", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(DoubleConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Transform3DGroup_Children()
    {
        var type = typeof(Transform3DGroup);
        var dp = Transform3DGroup.ChildrenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Transform3DGroup)), // DeclaringType
            "Children", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TransformGroup_Children()
    {
        var type = typeof(TransformGroup);
        var dp = TransformGroup.ChildrenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TransformGroup)), // DeclaringType
            "Children", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UIElement_ClipToBounds()
    {
        var type = typeof(UIElement);
        var dp = UIElement.ClipToBoundsProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UIElement)), // DeclaringType
            "ClipToBounds", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UIElement_Focusable()
    {
        var type = typeof(UIElement);
        var dp = UIElement.FocusableProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UIElement)), // DeclaringType
            "Focusable", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UIElement_IsEnabled()
    {
        var type = typeof(UIElement);
        var dp = UIElement.IsEnabledProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UIElement)), // DeclaringType
            "IsEnabled", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UIElement_RenderTransform()
    {
        var type = typeof(UIElement);
        var dp = UIElement.RenderTransformProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UIElement)), // DeclaringType
            "RenderTransform", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(TransformConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UIElement_Visibility()
    {
        var type = typeof(UIElement);
        var dp = UIElement.VisibilityProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UIElement)), // DeclaringType
            "Visibility", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(Visibility)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Viewport3D_Children()
    {
        var type = typeof(Viewport3D);
        var dp = Viewport3D.ChildrenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Viewport3D)), // DeclaringType
            "Children", // Name
            dp, // DependencyProperty
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_AdornedElementPlaceholder_Child()
    {
        var type = typeof(AdornedElementPlaceholder);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(AdornedElementPlaceholder)), // DeclaringType
            "Child", // Name
            typeof(UIElement), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((AdornedElementPlaceholder)target).Child = (UIElement)value;
            },
            GetDelegate = delegate(object target) { return ((AdornedElementPlaceholder)target).Child; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_AdornerDecorator_Child()
    {
        var type = typeof(AdornerDecorator);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(AdornerDecorator)), // DeclaringType
            "Child", // Name
            typeof(UIElement), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate =
                delegate(object target, object value) { ((AdornerDecorator)target).Child = (UIElement)value; },
            GetDelegate = delegate(object target) { return ((AdornerDecorator)target).Child; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_AnchoredBlock_Blocks()
    {
        var type = typeof(AnchoredBlock);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(AnchoredBlock)), // DeclaringType
            "Blocks", // Name
            typeof(BlockCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((AnchoredBlock)target).Blocks; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ArrayExtension_Items()
    {
        var type = typeof(ArrayExtension);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ArrayExtension)), // DeclaringType
            "Items", // Name
            typeof(IList), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ArrayExtension)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_BlockUIContainer_Child()
    {
        var type = typeof(BlockUIContainer);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(BlockUIContainer)), // DeclaringType
            "Child", // Name
            typeof(UIElement), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate =
                delegate(object target, object value) { ((BlockUIContainer)target).Child = (UIElement)value; },
            GetDelegate = delegate(object target) { return ((BlockUIContainer)target).Child; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Bold_Inlines()
    {
        var type = typeof(Bold);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Bold)), // DeclaringType
            "Inlines", // Name
            typeof(InlineCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Bold)target).Inlines; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_BooleanAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(BooleanAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(BooleanAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(BooleanKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((BooleanAnimationUsingKeyFrames)target).KeyFrames = (BooleanKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((BooleanAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Border_Child()
    {
        var type = typeof(Border);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Border)), // DeclaringType
            "Child", // Name
            typeof(UIElement), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value) { ((Border)target).Child = (UIElement)value; },
            GetDelegate = delegate(object target) { return ((Border)target).Child; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_BulletDecorator_Child()
    {
        var type = typeof(BulletDecorator);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(BulletDecorator)), // DeclaringType
            "Child", // Name
            typeof(UIElement), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value) { ((BulletDecorator)target).Child = (UIElement)value; },
            GetDelegate = delegate(object target) { return ((BulletDecorator)target).Child; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Button_Content()
    {
        var type = typeof(Button);
        var dp = Button.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Button)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ButtonBase_Content()
    {
        var type = typeof(ButtonBase);
        var dp = ButtonBase.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ButtonBase)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ByteAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(ByteAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ByteAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(ByteKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((ByteAnimationUsingKeyFrames)target).KeyFrames = (ByteKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((ByteAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Canvas_Children()
    {
        var type = typeof(Canvas);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Canvas)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Canvas)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_CharAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(CharAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(CharAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(CharKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((CharAnimationUsingKeyFrames)target).KeyFrames = (CharKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((CharAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_CheckBox_Content()
    {
        var type = typeof(CheckBox);
        var dp = CheckBox.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(CheckBox)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ColorAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(ColorAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ColorAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(ColorKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((ColorAnimationUsingKeyFrames)target).KeyFrames = (ColorKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((ColorAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ComboBox_Items()
    {
        var type = typeof(ComboBox);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ComboBox)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ComboBox)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ComboBoxItem_Content()
    {
        var type = typeof(ComboBoxItem);
        var dp = ComboBoxItem.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ComboBoxItem)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ContextMenu_Items()
    {
        var type = typeof(ContextMenu);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ContextMenu)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ContextMenu)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ControlTemplate_VisualTree()
    {
        var type = typeof(ControlTemplate);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ControlTemplate)), // DeclaringType
            "VisualTree", // Name
            typeof(FrameworkElementFactory), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((ControlTemplate)target).VisualTree = (FrameworkElementFactory)value;
            },
            GetDelegate = delegate(object target) { return ((ControlTemplate)target).VisualTree; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DataTemplate_VisualTree()
    {
        var type = typeof(DataTemplate);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DataTemplate)), // DeclaringType
            "VisualTree", // Name
            typeof(FrameworkElementFactory), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((DataTemplate)target).VisualTree = (FrameworkElementFactory)value;
            },
            GetDelegate = delegate(object target) { return ((DataTemplate)target).VisualTree; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DataTrigger_Setters()
    {
        var type = typeof(DataTrigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DataTrigger)), // DeclaringType
            "Setters", // Name
            typeof(SetterBaseCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((DataTrigger)target).Setters; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DecimalAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(DecimalAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DecimalAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(DecimalKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((DecimalAnimationUsingKeyFrames)target).KeyFrames = (DecimalKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((DecimalAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Decorator_Child()
    {
        var type = typeof(Decorator);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Decorator)), // DeclaringType
            "Child", // Name
            typeof(UIElement), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value) { ((Decorator)target).Child = (UIElement)value; },
            GetDelegate = delegate(object target) { return ((Decorator)target).Child; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DockPanel_Children()
    {
        var type = typeof(DockPanel);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DockPanel)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((DockPanel)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DocumentViewer_Document()
    {
        var type = typeof(DocumentViewer);
        var dp = DocumentViewer.DocumentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DocumentViewer)), // DeclaringType
            "Document", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DoubleAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(DoubleAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DoubleAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(DoubleKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((DoubleAnimationUsingKeyFrames)target).KeyFrames = (DoubleKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((DoubleAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_EventTrigger_Actions()
    {
        var type = typeof(EventTrigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(EventTrigger)), // DeclaringType
            "Actions", // Name
            typeof(TriggerActionCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((EventTrigger)target).Actions; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Expander_Content()
    {
        var type = typeof(Expander);
        var dp = Expander.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Expander)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Figure_Blocks()
    {
        var type = typeof(Figure);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Figure)), // DeclaringType
            "Blocks", // Name
            typeof(BlockCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Figure)target).Blocks; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FixedDocument_Pages()
    {
        var type = typeof(FixedDocument);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FixedDocument)), // DeclaringType
            "Pages", // Name
            typeof(PageContentCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((FixedDocument)target).Pages; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FixedDocumentSequence_References()
    {
        var type = typeof(FixedDocumentSequence);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FixedDocumentSequence)), // DeclaringType
            "References", // Name
            typeof(DocumentReferenceCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((FixedDocumentSequence)target).References; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FixedPage_Children()
    {
        var type = typeof(FixedPage);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FixedPage)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((FixedPage)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Floater_Blocks()
    {
        var type = typeof(Floater);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Floater)), // DeclaringType
            "Blocks", // Name
            typeof(BlockCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Floater)target).Blocks; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FlowDocument_Blocks()
    {
        var type = typeof(FlowDocument);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FlowDocument)), // DeclaringType
            "Blocks", // Name
            typeof(BlockCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((FlowDocument)target).Blocks; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FlowDocumentPageViewer_Document()
    {
        var type = typeof(FlowDocumentPageViewer);
        var dp = FlowDocumentPageViewer.DocumentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FlowDocumentPageViewer)), // DeclaringType
            "Document", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkTemplate_VisualTree()
    {
        var type = typeof(FrameworkTemplate);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkTemplate)), // DeclaringType
            "VisualTree", // Name
            typeof(FrameworkElementFactory), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((FrameworkTemplate)target).VisualTree = (FrameworkElementFactory)value;
            },
            GetDelegate = delegate(object target) { return ((FrameworkTemplate)target).VisualTree; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Grid_Children()
    {
        var type = typeof(Grid);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Grid)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Grid)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_GridView_Columns()
    {
        var type = typeof(GridView);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(GridView)), // DeclaringType
            "Columns", // Name
            typeof(GridViewColumnCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((GridView)target).Columns; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_GridViewColumnHeader_Content()
    {
        var type = typeof(GridViewColumnHeader);
        var dp = GridViewColumnHeader.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(GridViewColumnHeader)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_GroupBox_Content()
    {
        var type = typeof(GroupBox);
        var dp = GroupBox.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(GroupBox)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_GroupItem_Content()
    {
        var type = typeof(GroupItem);
        var dp = GroupItem.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(GroupItem)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_HeaderedContentControl_Content()
    {
        var type = typeof(HeaderedContentControl);
        var dp = HeaderedContentControl.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(HeaderedContentControl)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_HeaderedItemsControl_Items()
    {
        var type = typeof(HeaderedItemsControl);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(HeaderedItemsControl)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((HeaderedItemsControl)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_HierarchicalDataTemplate_VisualTree()
    {
        var type = typeof(HierarchicalDataTemplate);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(HierarchicalDataTemplate)), // DeclaringType
            "VisualTree", // Name
            typeof(FrameworkElementFactory), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((HierarchicalDataTemplate)target).VisualTree = (FrameworkElementFactory)value;
            },
            GetDelegate = delegate(object target) { return ((HierarchicalDataTemplate)target).VisualTree; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Hyperlink_Inlines()
    {
        var type = typeof(Hyperlink);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Hyperlink)), // DeclaringType
            "Inlines", // Name
            typeof(InlineCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Hyperlink)target).Inlines; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_InkCanvas_Children()
    {
        var type = typeof(InkCanvas);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(InkCanvas)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((InkCanvas)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_InkPresenter_Child()
    {
        var type = typeof(InkPresenter);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(InkPresenter)), // DeclaringType
            "Child", // Name
            typeof(UIElement), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value) { ((InkPresenter)target).Child = (UIElement)value; },
            GetDelegate = delegate(object target) { return ((InkPresenter)target).Child; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_InlineUIContainer_Child()
    {
        var type = typeof(InlineUIContainer);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(InlineUIContainer)), // DeclaringType
            "Child", // Name
            typeof(UIElement), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((InlineUIContainer)target).Child = (UIElement)value;
            },
            GetDelegate = delegate(object target) { return ((InlineUIContainer)target).Child; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_InputScopeName_NameValue()
    {
        var type = typeof(InputScopeName);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(InputScopeName)), // DeclaringType
            "NameValue", // Name
            typeof(InputScopeNameValue), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(InputScopeNameValue),
            SetDelegate = delegate(object target, object value)
            {
                ((InputScopeName)target).NameValue = (InputScopeNameValue)value;
            },
            GetDelegate = delegate(object target) { return ((InputScopeName)target).NameValue; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Int16AnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(Int16AnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Int16AnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(Int16KeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((Int16AnimationUsingKeyFrames)target).KeyFrames = (Int16KeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((Int16AnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Int32AnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(Int32AnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Int32AnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(Int32KeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((Int32AnimationUsingKeyFrames)target).KeyFrames = (Int32KeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((Int32AnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Int64AnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(Int64AnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Int64AnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(Int64KeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((Int64AnimationUsingKeyFrames)target).KeyFrames = (Int64KeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((Int64AnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Italic_Inlines()
    {
        var type = typeof(Italic);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Italic)), // DeclaringType
            "Inlines", // Name
            typeof(InlineCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Italic)target).Inlines; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ItemsControl_Items()
    {
        var type = typeof(ItemsControl);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ItemsControl)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ItemsControl)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ItemsPanelTemplate_VisualTree()
    {
        var type = typeof(ItemsPanelTemplate);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ItemsPanelTemplate)), // DeclaringType
            "VisualTree", // Name
            typeof(FrameworkElementFactory), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((ItemsPanelTemplate)target).VisualTree = (FrameworkElementFactory)value;
            },
            GetDelegate = delegate(object target) { return ((ItemsPanelTemplate)target).VisualTree; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Label_Content()
    {
        var type = typeof(Label);
        var dp = Label.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Label)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_LinearGradientBrush_GradientStops()
    {
        var type = typeof(LinearGradientBrush);
        var dp = LinearGradientBrush.GradientStopsProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(LinearGradientBrush)), // DeclaringType
            "GradientStops", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_List_ListItems()
    {
        var type = typeof(List);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(List)), // DeclaringType
            "ListItems", // Name
            typeof(ListItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((List)target).ListItems; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ListBox_Items()
    {
        var type = typeof(ListBox);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ListBox)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ListBox)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ListBoxItem_Content()
    {
        var type = typeof(ListBoxItem);
        var dp = ListBoxItem.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ListBoxItem)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ListItem_Blocks()
    {
        var type = typeof(ListItem);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ListItem)), // DeclaringType
            "Blocks", // Name
            typeof(BlockCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ListItem)target).Blocks; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ListView_Items()
    {
        var type = typeof(ListView);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ListView)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ListView)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ListViewItem_Content()
    {
        var type = typeof(ListViewItem);
        var dp = ListViewItem.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ListViewItem)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MatrixAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(MatrixAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MatrixAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(MatrixKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((MatrixAnimationUsingKeyFrames)target).KeyFrames = (MatrixKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((MatrixAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Menu_Items()
    {
        var type = typeof(Menu);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Menu)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Menu)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MenuBase_Items()
    {
        var type = typeof(MenuBase);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MenuBase)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((MenuBase)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MenuItem_Items()
    {
        var type = typeof(MenuItem);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MenuItem)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((MenuItem)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ModelVisual3D_Children()
    {
        var type = typeof(ModelVisual3D);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ModelVisual3D)), // DeclaringType
            "Children", // Name
            typeof(Visual3DCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ModelVisual3D)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MultiBinding_Bindings()
    {
        var type = typeof(MultiBinding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MultiBinding)), // DeclaringType
            "Bindings", // Name
            typeof(Collection<BindingBase>), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((MultiBinding)target).Bindings; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MultiDataTrigger_Setters()
    {
        var type = typeof(MultiDataTrigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MultiDataTrigger)), // DeclaringType
            "Setters", // Name
            typeof(SetterBaseCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((MultiDataTrigger)target).Setters; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MultiTrigger_Setters()
    {
        var type = typeof(MultiTrigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MultiTrigger)), // DeclaringType
            "Setters", // Name
            typeof(SetterBaseCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((MultiTrigger)target).Setters; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ObjectAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(ObjectAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ObjectAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(ObjectKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((ObjectAnimationUsingKeyFrames)target).KeyFrames = (ObjectKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((ObjectAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_PageContent_Child()
    {
        var type = typeof(PageContent);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(PageContent)), // DeclaringType
            "Child", // Name
            typeof(FixedPage), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value) { ((PageContent)target).Child = (FixedPage)value; },
            GetDelegate = delegate(object target) { return ((PageContent)target).Child; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_PageFunctionBase_Content()
    {
        var type = typeof(PageFunctionBase);
        var dp = PageFunctionBase.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(PageFunctionBase)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Panel_Children()
    {
        var type = typeof(Panel);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Panel)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Panel)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Paragraph_Inlines()
    {
        var type = typeof(Paragraph);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Paragraph)), // DeclaringType
            "Inlines", // Name
            typeof(InlineCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Paragraph)target).Inlines; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ParallelTimeline_Children()
    {
        var type = typeof(ParallelTimeline);
        var dp = ParallelTimeline.ChildrenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ParallelTimeline)), // DeclaringType
            "Children", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Point3DAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(Point3DAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Point3DAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(Point3DKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((Point3DAnimationUsingKeyFrames)target).KeyFrames = (Point3DKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((Point3DAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_PointAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(PointAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(PointAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(PointKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((PointAnimationUsingKeyFrames)target).KeyFrames = (PointKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((PointAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_PriorityBinding_Bindings()
    {
        var type = typeof(PriorityBinding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(PriorityBinding)), // DeclaringType
            "Bindings", // Name
            typeof(Collection<BindingBase>), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((PriorityBinding)target).Bindings; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_QuaternionAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(QuaternionAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(QuaternionAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(QuaternionKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((QuaternionAnimationUsingKeyFrames)target).KeyFrames = (QuaternionKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((QuaternionAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_RadialGradientBrush_GradientStops()
    {
        var type = typeof(RadialGradientBrush);
        var dp = RadialGradientBrush.GradientStopsProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(RadialGradientBrush)), // DeclaringType
            "GradientStops", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_RadioButton_Content()
    {
        var type = typeof(RadioButton);
        var dp = RadioButton.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(RadioButton)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_RectAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(RectAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(RectAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(RectKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((RectAnimationUsingKeyFrames)target).KeyFrames = (RectKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((RectAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_RepeatButton_Content()
    {
        var type = typeof(RepeatButton);
        var dp = RepeatButton.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(RepeatButton)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_RichTextBox_Document()
    {
        var type = typeof(RichTextBox);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(RichTextBox)), // DeclaringType
            "Document", // Name
            typeof(FlowDocument), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((RichTextBox)target).Document = (FlowDocument)value;
            },
            GetDelegate = delegate(object target) { return ((RichTextBox)target).Document; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_RichTextBox_IsReadOnly()
    {
        var type = typeof(RichTextBox);
        var dp = RichTextBox.IsReadOnlyProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(RichTextBox)), // DeclaringType
            "IsReadOnly", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Rotation3DAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(Rotation3DAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Rotation3DAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(Rotation3DKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((Rotation3DAnimationUsingKeyFrames)target).KeyFrames = (Rotation3DKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((Rotation3DAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Run_Text()
    {
        var type = typeof(Run);
        var dp = Run.TextProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Run)), // DeclaringType
            "Text", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ScrollViewer_Content()
    {
        var type = typeof(ScrollViewer);
        var dp = ScrollViewer.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ScrollViewer)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Section_Blocks()
    {
        var type = typeof(Section);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Section)), // DeclaringType
            "Blocks", // Name
            typeof(BlockCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Section)target).Blocks; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Selector_Items()
    {
        var type = typeof(Selector);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Selector)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Selector)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_SingleAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(SingleAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(SingleAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(SingleKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((SingleAnimationUsingKeyFrames)target).KeyFrames = (SingleKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((SingleAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_SizeAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(SizeAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(SizeAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(SizeKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((SizeAnimationUsingKeyFrames)target).KeyFrames = (SizeKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((SizeAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Span_Inlines()
    {
        var type = typeof(Span);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Span)), // DeclaringType
            "Inlines", // Name
            typeof(InlineCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Span)target).Inlines; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_StackPanel_Children()
    {
        var type = typeof(StackPanel);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(StackPanel)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((StackPanel)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_StatusBar_Items()
    {
        var type = typeof(StatusBar);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(StatusBar)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((StatusBar)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_StatusBarItem_Content()
    {
        var type = typeof(StatusBarItem);
        var dp = StatusBarItem.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(StatusBarItem)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Storyboard_Children()
    {
        var type = typeof(Storyboard);
        var dp = Storyboard.ChildrenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Storyboard)), // DeclaringType
            "Children", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_StringAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(StringAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(StringAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(StringKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((StringAnimationUsingKeyFrames)target).KeyFrames = (StringKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((StringAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Style_Setters()
    {
        var type = typeof(Style);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Style)), // DeclaringType
            "Setters", // Name
            typeof(SetterBaseCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Style)target).Setters; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TabControl_Items()
    {
        var type = typeof(TabControl);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TabControl)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((TabControl)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TabItem_Content()
    {
        var type = typeof(TabItem);
        var dp = TabItem.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TabItem)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TabPanel_Children()
    {
        var type = typeof(TabPanel);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TabPanel)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((TabPanel)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Table_RowGroups()
    {
        var type = typeof(Table);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Table)), // DeclaringType
            "RowGroups", // Name
            typeof(TableRowGroupCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Table)target).RowGroups; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TableCell_Blocks()
    {
        var type = typeof(TableCell);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TableCell)), // DeclaringType
            "Blocks", // Name
            typeof(BlockCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((TableCell)target).Blocks; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TableRow_Cells()
    {
        var type = typeof(TableRow);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TableRow)), // DeclaringType
            "Cells", // Name
            typeof(TableCellCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((TableRow)target).Cells; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TableRowGroup_Rows()
    {
        var type = typeof(TableRowGroup);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TableRowGroup)), // DeclaringType
            "Rows", // Name
            typeof(TableRowCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((TableRowGroup)target).Rows; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_Inlines()
    {
        var type = typeof(TextBlock);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "Inlines", // Name
            typeof(InlineCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((TextBlock)target).Inlines; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ThicknessAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(ThicknessAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ThicknessAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(ThicknessKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((ThicknessAnimationUsingKeyFrames)target).KeyFrames = (ThicknessKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((ThicknessAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ToggleButton_Content()
    {
        var type = typeof(ToggleButton);
        var dp = ToggleButton.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ToggleButton)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ToolBar_Items()
    {
        var type = typeof(ToolBar);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ToolBar)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ToolBar)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ToolBarOverflowPanel_Children()
    {
        var type = typeof(ToolBarOverflowPanel);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ToolBarOverflowPanel)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ToolBarOverflowPanel)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ToolBarPanel_Children()
    {
        var type = typeof(ToolBarPanel);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ToolBarPanel)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ToolBarPanel)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ToolBarTray_ToolBars()
    {
        var type = typeof(ToolBarTray);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ToolBarTray)), // DeclaringType
            "ToolBars", // Name
            typeof(Collection<ToolBar>), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ToolBarTray)target).ToolBars; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ToolTip_Content()
    {
        var type = typeof(ToolTip);
        var dp = ToolTip.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ToolTip)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TreeView_Items()
    {
        var type = typeof(TreeView);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TreeView)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((TreeView)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TreeViewItem_Items()
    {
        var type = typeof(TreeViewItem);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TreeViewItem)), // DeclaringType
            "Items", // Name
            typeof(ItemCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((TreeViewItem)target).Items; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Trigger_Setters()
    {
        var type = typeof(Trigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Trigger)), // DeclaringType
            "Setters", // Name
            typeof(SetterBaseCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Trigger)target).Setters; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Underline_Inlines()
    {
        var type = typeof(Underline);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Underline)), // DeclaringType
            "Inlines", // Name
            typeof(InlineCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Underline)target).Inlines; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UniformGrid_Children()
    {
        var type = typeof(UniformGrid);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UniformGrid)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((UniformGrid)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UserControl_Content()
    {
        var type = typeof(UserControl);
        var dp = UserControl.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UserControl)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Vector3DAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(Vector3DAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Vector3DAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(Vector3DKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((Vector3DAnimationUsingKeyFrames)target).KeyFrames = (Vector3DKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((Vector3DAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_VectorAnimationUsingKeyFrames_KeyFrames()
    {
        var type = typeof(VectorAnimationUsingKeyFrames);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(VectorAnimationUsingKeyFrames)), // DeclaringType
            "KeyFrames", // Name
            typeof(VectorKeyFrameCollection), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((VectorAnimationUsingKeyFrames)target).KeyFrames = (VectorKeyFrameCollection)value;
            },
            GetDelegate = delegate(object target) { return ((VectorAnimationUsingKeyFrames)target).KeyFrames; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Viewbox_Child()
    {
        var type = typeof(Viewbox);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Viewbox)), // DeclaringType
            "Child", // Name
            typeof(UIElement), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value) { ((Viewbox)target).Child = (UIElement)value; },
            GetDelegate = delegate(object target) { return ((Viewbox)target).Child; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Viewport3DVisual_Children()
    {
        var type = typeof(Viewport3DVisual);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Viewport3DVisual)), // DeclaringType
            "Children", // Name
            typeof(Visual3DCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Viewport3DVisual)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_VirtualizingPanel_Children()
    {
        var type = typeof(VirtualizingPanel);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(VirtualizingPanel)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((VirtualizingPanel)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_VirtualizingStackPanel_Children()
    {
        var type = typeof(VirtualizingStackPanel);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(VirtualizingStackPanel)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((VirtualizingStackPanel)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Window_Content()
    {
        var type = typeof(Window);
        var dp = Window.ContentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Window)), // DeclaringType
            "Content", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_WrapPanel_Children()
    {
        var type = typeof(WrapPanel);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(WrapPanel)), // DeclaringType
            "Children", // Name
            typeof(UIElementCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((WrapPanel)target).Children; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_XmlDataProvider_XmlSerializer()
    {
        var type = typeof(XmlDataProvider);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(XmlDataProvider)), // DeclaringType
            "XmlSerializer", // Name
            typeof(IXmlSerializable), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((XmlDataProvider)target).XmlSerializer; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ControlTemplate_Triggers()
    {
        var type = typeof(ControlTemplate);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ControlTemplate)), // DeclaringType
            "Triggers", // Name
            typeof(TriggerCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ControlTemplate)target).Triggers; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DataTemplate_Triggers()
    {
        var type = typeof(DataTemplate);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DataTemplate)), // DeclaringType
            "Triggers", // Name
            typeof(TriggerCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((DataTemplate)target).Triggers; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DataTemplate_DataTemplateKey()
    {
        var type = typeof(DataTemplate);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DataTemplate)), // DeclaringType
            "DataTemplateKey", // Name
            typeof(object), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object),
            GetDelegate = delegate(object target) { return ((DataTemplate)target).DataTemplateKey; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ControlTemplate_TargetType()
    {
        var type = typeof(ControlTemplate);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ControlTemplate)), // DeclaringType
            "TargetType", // Name
            typeof(Type), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(Type),
            Ambient = true,
            SetDelegate = delegate(object target, object value) { ((ControlTemplate)target).TargetType = (Type)value; },
            GetDelegate = delegate(object target) { return ((ControlTemplate)target).TargetType; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_Resources()
    {
        var type = typeof(FrameworkElement);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "Resources", // Name
            typeof(ResourceDictionary), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            Ambient = true,
            SetDelegate = delegate(object target, object value)
            {
                ((FrameworkElement)target).Resources = (ResourceDictionary)value;
            },
            GetDelegate = delegate(object target) { return ((FrameworkElement)target).Resources; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkTemplate_Template()
    {
        var type = typeof(FrameworkTemplate);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkTemplate)), // DeclaringType
            "Template", // Name
            typeof(TemplateContent), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            DeferringLoaderType = typeof(TemplateContentLoader),
            Ambient = true,
            SetDelegate = delegate(object target, object value)
            {
                ((FrameworkTemplate)target).Template = (TemplateContent)value;
            },
            GetDelegate = delegate(object target) { return ((FrameworkTemplate)target).Template; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Grid_ColumnDefinitions()
    {
        var type = typeof(Grid);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Grid)), // DeclaringType
            "ColumnDefinitions", // Name
            typeof(ColumnDefinitionCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Grid)target).ColumnDefinitions; },
            SetDelegate = delegate(object target, object value)
            {
                ((Grid)target).ColumnDefinitions = (ColumnDefinitionCollection)value;
            },
            IsWritePrivate = true,
            TypeConverterType = typeof(ColumnDefinitionCollectionConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Grid_RowDefinitions()
    {
        var type = typeof(Grid);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Grid)), // DeclaringType
            "RowDefinitions", // Name
            typeof(RowDefinitionCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Grid)target).RowDefinitions; },
            SetDelegate = delegate(object target, object value)
            {
                ((Grid)target).RowDefinitions = (RowDefinitionCollection)value;
            },
            IsWritePrivate = true,
            TypeConverterType = typeof(RowDefinitionCollectionConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MultiTrigger_Conditions()
    {
        var type = typeof(MultiTrigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MultiTrigger)), // DeclaringType
            "Conditions", // Name
            typeof(ConditionCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((MultiTrigger)target).Conditions; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_NameScope_NameScope()
    {
        var type = typeof(NameScope);
        var dp = NameScope.NameScopeProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(NameScope)), // DeclaringType
            "NameScope", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Style_TargetType()
    {
        var type = typeof(Style);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Style)), // DeclaringType
            "TargetType", // Name
            typeof(Type), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(Type),
            Ambient = true,
            SetDelegate = delegate(object target, object value) { ((Style)target).TargetType = (Type)value; },
            GetDelegate = delegate(object target) { return ((Style)target).TargetType; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Style_Triggers()
    {
        var type = typeof(Style);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Style)), // DeclaringType
            "Triggers", // Name
            typeof(TriggerCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((Style)target).Triggers; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Setter_Value()
    {
        var type = typeof(Setter);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Setter)), // DeclaringType
            "Value", // Name
            typeof(object), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(SetterTriggerConditionValueConverter),
            SetDelegate = delegate(object target, object value) { ((Setter)target).Value = value; },
            GetDelegate = delegate(object target) { return ((Setter)target).Value; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Setter_TargetName()
    {
        var type = typeof(Setter);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Setter)), // DeclaringType
            "TargetName", // Name
            typeof(string), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter),
            Ambient = true,
            SetDelegate = delegate(object target, object value) { ((Setter)target).TargetName = (string)value; },
            GetDelegate = delegate(object target) { return ((Setter)target).TargetName; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Binding_Path()
    {
        var type = typeof(Binding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Binding)), // DeclaringType
            "Path", // Name
            typeof(PropertyPath), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(PropertyPathConverter),
            SetDelegate = delegate(object target, object value) { ((Binding)target).Path = (PropertyPath)value; },
            GetDelegate = delegate(object target) { return ((Binding)target).Path; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ComponentResourceKey_ResourceId()
    {
        var type = typeof(ComponentResourceKey);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ComponentResourceKey)), // DeclaringType
            "ResourceId", // Name
            typeof(object), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object),
            SetDelegate = delegate(object target, object value) { ((ComponentResourceKey)target).ResourceId = value; },
            GetDelegate = delegate(object target) { return ((ComponentResourceKey)target).ResourceId; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ComponentResourceKey_TypeInTargetAssembly()
    {
        var type = typeof(ComponentResourceKey);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ComponentResourceKey)), // DeclaringType
            "TypeInTargetAssembly", // Name
            typeof(Type), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(Type),
            SetDelegate = delegate(object target, object value)
            {
                ((ComponentResourceKey)target).TypeInTargetAssembly = (Type)value;
            },
            GetDelegate = delegate(object target) { return ((ComponentResourceKey)target).TypeInTargetAssembly; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Binding_Converter()
    {
        var type = typeof(Binding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Binding)), // DeclaringType
            "Converter", // Name
            typeof(IValueConverter), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((Binding)target).Converter = (IValueConverter)value;
            },
            GetDelegate = delegate(object target) { return ((Binding)target).Converter; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Binding_Source()
    {
        var type = typeof(Binding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Binding)), // DeclaringType
            "Source", // Name
            typeof(object), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object),
            SetDelegate = delegate(object target, object value) { ((Binding)target).Source = value; },
            GetDelegate = delegate(object target) { return ((Binding)target).Source; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Binding_RelativeSource()
    {
        var type = typeof(Binding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Binding)), // DeclaringType
            "RelativeSource", // Name
            typeof(RelativeSource), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((Binding)target).RelativeSource = (RelativeSource)value;
            },
            GetDelegate = delegate(object target) { return ((Binding)target).RelativeSource; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Binding_Mode()
    {
        var type = typeof(Binding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Binding)), // DeclaringType
            "Mode", // Name
            typeof(BindingMode), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BindingMode),
            SetDelegate = delegate(object target, object value) { ((Binding)target).Mode = (BindingMode)value; },
            GetDelegate = delegate(object target) { return ((Binding)target).Mode; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Timeline_BeginTime()
    {
        var type = typeof(Timeline);
        var dp = Timeline.BeginTimeProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Timeline)), // DeclaringType
            "BeginTime", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(TimeSpanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Style_BasedOn()
    {
        var type = typeof(Style);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Style)), // DeclaringType
            "BasedOn", // Name
            typeof(Style), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            Ambient = true,
            SetDelegate = delegate(object target, object value) { ((Style)target).BasedOn = (Style)value; },
            GetDelegate = delegate(object target) { return ((Style)target).BasedOn; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Binding_ElementName()
    {
        var type = typeof(Binding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Binding)), // DeclaringType
            "ElementName", // Name
            typeof(string), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter),
            SetDelegate = delegate(object target, object value) { ((Binding)target).ElementName = (string)value; },
            GetDelegate = delegate(object target) { return ((Binding)target).ElementName; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Binding_UpdateSourceTrigger()
    {
        var type = typeof(Binding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Binding)), // DeclaringType
            "UpdateSourceTrigger", // Name
            typeof(UpdateSourceTrigger), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(UpdateSourceTrigger),
            SetDelegate = delegate(object target, object value)
            {
                ((Binding)target).UpdateSourceTrigger = (UpdateSourceTrigger)value;
            },
            GetDelegate = delegate(object target) { return ((Binding)target).UpdateSourceTrigger; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ResourceDictionary_DeferrableContent()
    {
        var type = typeof(ResourceDictionary);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ResourceDictionary)), // DeclaringType
            "DeferrableContent", // Name
            typeof(DeferrableContent), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(DeferrableContentConverter),
            SetDelegate = delegate(object target, object value)
            {
                ((ResourceDictionary)target).DeferrableContent = (DeferrableContent)value;
            },
            GetDelegate = delegate(object target) { return ((ResourceDictionary)target).DeferrableContent; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Trigger_Value()
    {
        var type = typeof(Trigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Trigger)), // DeclaringType
            "Value", // Name
            typeof(object), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(SetterTriggerConditionValueConverter),
            SetDelegate = delegate(object target, object value) { ((Trigger)target).Value = value; },
            GetDelegate = delegate(object target) { return ((Trigger)target).Value; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Trigger_SourceName()
    {
        var type = typeof(Trigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Trigger)), // DeclaringType
            "SourceName", // Name
            typeof(string), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter),
            Ambient = true,
            SetDelegate = delegate(object target, object value) { ((Trigger)target).SourceName = (string)value; },
            GetDelegate = delegate(object target) { return ((Trigger)target).SourceName; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_RelativeSource_AncestorType()
    {
        var type = typeof(RelativeSource);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(RelativeSource)), // DeclaringType
            "AncestorType", // Name
            typeof(Type), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(Type),
            SetDelegate =
                delegate(object target, object value) { ((RelativeSource)target).AncestorType = (Type)value; },
            GetDelegate = delegate(object target) { return ((RelativeSource)target).AncestorType; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UIElement_Uid()
    {
        var type = typeof(UIElement);
        var dp = UIElement.UidProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UIElement)), // DeclaringType
            "Uid", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkContentElement_Name()
    {
        var type = typeof(FrameworkContentElement);
        var dp = FrameworkContentElement.NameProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkContentElement)), // DeclaringType
            "Name", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkContentElement_Resources()
    {
        var type = typeof(FrameworkContentElement);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkContentElement)), // DeclaringType
            "Resources", // Name
            typeof(ResourceDictionary), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            Ambient = true,
            SetDelegate = delegate(object target, object value)
            {
                ((FrameworkContentElement)target).Resources = (ResourceDictionary)value;
            },
            GetDelegate = delegate(object target) { return ((FrameworkContentElement)target).Resources; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Style_Resources()
    {
        var type = typeof(Style);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Style)), // DeclaringType
            "Resources", // Name
            typeof(ResourceDictionary), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            Ambient = true,
            SetDelegate = delegate(object target, object value)
            {
                ((Style)target).Resources = (ResourceDictionary)value;
            },
            GetDelegate = delegate(object target) { return ((Style)target).Resources; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkTemplate_Resources()
    {
        var type = typeof(FrameworkTemplate);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkTemplate)), // DeclaringType
            "Resources", // Name
            typeof(ResourceDictionary), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            Ambient = true,
            SetDelegate = delegate(object target, object value)
            {
                ((FrameworkTemplate)target).Resources = (ResourceDictionary)value;
            },
            GetDelegate = delegate(object target) { return ((FrameworkTemplate)target).Resources; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Application_Resources()
    {
        var type = typeof(Application);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Application)), // DeclaringType
            "Resources", // Name
            typeof(ResourceDictionary), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            Ambient = true,
            SetDelegate = delegate(object target, object value)
            {
                ((Application)target).Resources = (ResourceDictionary)value;
            },
            GetDelegate = delegate(object target) { return ((Application)target).Resources; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MultiBinding_Converter()
    {
        var type = typeof(MultiBinding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MultiBinding)), // DeclaringType
            "Converter", // Name
            typeof(IMultiValueConverter), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((MultiBinding)target).Converter = (IMultiValueConverter)value;
            },
            GetDelegate = delegate(object target) { return ((MultiBinding)target).Converter; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MultiBinding_ConverterParameter()
    {
        var type = typeof(MultiBinding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MultiBinding)), // DeclaringType
            "ConverterParameter", // Name
            typeof(object), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object),
            SetDelegate = delegate(object target, object value) { ((MultiBinding)target).ConverterParameter = value; },
            GetDelegate = delegate(object target) { return ((MultiBinding)target).ConverterParameter; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_LinearGradientBrush_StartPoint()
    {
        var type = typeof(LinearGradientBrush);
        var dp = LinearGradientBrush.StartPointProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(LinearGradientBrush)), // DeclaringType
            "StartPoint", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(PointConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_LinearGradientBrush_EndPoint()
    {
        var type = typeof(LinearGradientBrush);
        var dp = LinearGradientBrush.EndPointProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(LinearGradientBrush)), // DeclaringType
            "EndPoint", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(PointConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_CommandBinding_Command()
    {
        var type = typeof(CommandBinding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(CommandBinding)), // DeclaringType
            "Command", // Name
            typeof(ICommand), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(CommandConverter),
            SetDelegate = delegate(object target, object value) { ((CommandBinding)target).Command = (ICommand)value; },
            GetDelegate = delegate(object target) { return ((CommandBinding)target).Command; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Condition_Property()
    {
        var type = typeof(Condition);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Condition)), // DeclaringType
            "Property", // Name
            typeof(DependencyProperty), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(DependencyPropertyConverter),
            Ambient = true,
            SetDelegate = delegate(object target, object value)
            {
                ((Condition)target).Property = (DependencyProperty)value;
            },
            GetDelegate = delegate(object target) { return ((Condition)target).Property; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Condition_Value()
    {
        var type = typeof(Condition);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Condition)), // DeclaringType
            "Value", // Name
            typeof(object), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(SetterTriggerConditionValueConverter),
            SetDelegate = delegate(object target, object value) { ((Condition)target).Value = value; },
            GetDelegate = delegate(object target) { return ((Condition)target).Value; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Condition_Binding()
    {
        var type = typeof(Condition);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Condition)), // DeclaringType
            "Binding", // Name
            typeof(BindingBase), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value) { ((Condition)target).Binding = (BindingBase)value; },
            GetDelegate = delegate(object target) { return ((Condition)target).Binding; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_BindingBase_FallbackValue()
    {
        var type = typeof(BindingBase);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(BindingBase)), // DeclaringType
            "FallbackValue", // Name
            typeof(object), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object),
            SetDelegate = delegate(object target, object value) { ((BindingBase)target).FallbackValue = value; },
            GetDelegate = delegate(object target) { return ((BindingBase)target).FallbackValue; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Window_ResizeMode()
    {
        var type = typeof(Window);
        var dp = Window.ResizeModeProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Window)), // DeclaringType
            "ResizeMode", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(ResizeMode)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Window_WindowState()
    {
        var type = typeof(Window);
        var dp = Window.WindowStateProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Window)), // DeclaringType
            "WindowState", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(WindowState)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Window_Title()
    {
        var type = typeof(Window);
        var dp = Window.TitleProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Window)), // DeclaringType
            "Title", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Shape_StrokeLineJoin()
    {
        var type = typeof(Shape);
        var dp = Shape.StrokeLineJoinProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Shape)), // DeclaringType
            "StrokeLineJoin", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(PenLineJoin)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Shape_StrokeStartLineCap()
    {
        var type = typeof(Shape);
        var dp = Shape.StrokeStartLineCapProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Shape)), // DeclaringType
            "StrokeStartLineCap", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(PenLineCap)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Shape_StrokeEndLineCap()
    {
        var type = typeof(Shape);
        var dp = Shape.StrokeEndLineCapProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Shape)), // DeclaringType
            "StrokeEndLineCap", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(PenLineCap)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TileBrush_TileMode()
    {
        var type = typeof(TileBrush);
        var dp = TileBrush.TileModeProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TileBrush)), // DeclaringType
            "TileMode", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(TileMode)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TileBrush_ViewboxUnits()
    {
        var type = typeof(TileBrush);
        var dp = TileBrush.ViewboxUnitsProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TileBrush)), // DeclaringType
            "ViewboxUnits", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushMappingMode)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TileBrush_ViewportUnits()
    {
        var type = typeof(TileBrush);
        var dp = TileBrush.ViewportUnitsProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TileBrush)), // DeclaringType
            "ViewportUnits", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushMappingMode)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_GeometryDrawing_Pen()
    {
        var type = typeof(GeometryDrawing);
        var dp = GeometryDrawing.PenProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(GeometryDrawing)), // DeclaringType
            "Pen", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        );
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBox_TextWrapping()
    {
        var type = typeof(TextBox);
        var dp = TextBox.TextWrappingProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBox)), // DeclaringType
            "TextWrapping", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(TextWrapping)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_StackPanel_Orientation()
    {
        var type = typeof(StackPanel);
        var dp = StackPanel.OrientationProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(StackPanel)), // DeclaringType
            "Orientation", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(Orientation)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Track_Thumb()
    {
        var type = typeof(Track);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Track)), // DeclaringType
            "Thumb", // Name
            typeof(Thumb), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value) { ((Track)target).Thumb = (Thumb)value; },
            GetDelegate = delegate(object target) { return ((Track)target).Thumb; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Track_IncreaseRepeatButton()
    {
        var type = typeof(Track);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Track)), // DeclaringType
            "IncreaseRepeatButton", // Name
            typeof(RepeatButton), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((Track)target).IncreaseRepeatButton = (RepeatButton)value;
            },
            GetDelegate = delegate(object target) { return ((Track)target).IncreaseRepeatButton; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Track_DecreaseRepeatButton()
    {
        var type = typeof(Track);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Track)), // DeclaringType
            "DecreaseRepeatButton", // Name
            typeof(RepeatButton), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value)
            {
                ((Track)target).DecreaseRepeatButton = (RepeatButton)value;
            },
            GetDelegate = delegate(object target) { return ((Track)target).DecreaseRepeatButton; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_EventTrigger_RoutedEvent()
    {
        var type = typeof(EventTrigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(EventTrigger)), // DeclaringType
            "RoutedEvent", // Name
            typeof(RoutedEvent), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(RoutedEventConverter),
            SetDelegate = delegate(object target, object value)
            {
                ((EventTrigger)target).RoutedEvent = (RoutedEvent)value;
            },
            GetDelegate = delegate(object target) { return ((EventTrigger)target).RoutedEvent; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_InputBinding_Command()
    {
        var type = typeof(InputBinding);
        var dp = InputBinding.CommandProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(InputBinding)), // DeclaringType
            "Command", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(CommandConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_KeyBinding_Gesture()
    {
        var type = typeof(KeyBinding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(KeyBinding)), // DeclaringType
            "Gesture", // Name
            typeof(InputGesture), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(KeyGestureConverter),
            SetDelegate = delegate(object target, object value) { ((KeyBinding)target).Gesture = (InputGesture)value; },
            GetDelegate = delegate(object target) { return ((KeyBinding)target).Gesture; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBox_TextAlignment()
    {
        var type = typeof(TextBox);
        var dp = TextBox.TextAlignmentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBox)), // DeclaringType
            "TextAlignment", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(TextAlignment)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBlock_TextAlignment()
    {
        var type = typeof(TextBlock);
        var dp = TextBlock.TextAlignmentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBlock)), // DeclaringType
            "TextAlignment", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(TextAlignment)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_JournalEntryUnifiedViewConverter_JournalEntryPosition()
    {
        var type = typeof(JournalEntryUnifiedViewConverter);
        var dp = JournalEntryUnifiedViewConverter.JournalEntryPositionProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(JournalEntryUnifiedViewConverter)), // DeclaringType
            "JournalEntryPosition", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(JournalEntryPosition)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_GradientBrush_MappingMode()
    {
        var type = typeof(GradientBrush);
        var dp = GradientBrush.MappingModeProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(GradientBrush)), // DeclaringType
            "MappingMode", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BrushMappingMode)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MenuItem_Role()
    {
        var type = typeof(MenuItem);
        var dp = MenuItem.RoleProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MenuItem)), // DeclaringType
            "Role", // Name
            dp, // DependencyProperty
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(MenuItemRole),
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DataTrigger_Value()
    {
        var type = typeof(DataTrigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DataTrigger)), // DeclaringType
            "Value", // Name
            typeof(object), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object),
            SetDelegate = delegate(object target, object value) { ((DataTrigger)target).Value = value; },
            GetDelegate = delegate(object target) { return ((DataTrigger)target).Value; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DataTrigger_Binding()
    {
        var type = typeof(DataTrigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DataTrigger)), // DeclaringType
            "Binding", // Name
            typeof(BindingBase), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate = delegate(object target, object value) { ((DataTrigger)target).Binding = (BindingBase)value; },
            GetDelegate = delegate(object target) { return ((DataTrigger)target).Binding; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Setter_Property()
    {
        var type = typeof(Setter);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Setter)), // DeclaringType
            "Property", // Name
            typeof(DependencyProperty), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(DependencyPropertyConverter),
            Ambient = true,
            SetDelegate = delegate(object target, object value)
            {
                ((Setter)target).Property = (DependencyProperty)value;
            },
            GetDelegate = delegate(object target) { return ((Setter)target).Property; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ResourceDictionary_Source()
    {
        var type = typeof(ResourceDictionary);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ResourceDictionary)), // DeclaringType
            "Source", // Name
            typeof(Uri), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(UriTypeConverter),
            SetDelegate = delegate(object target, object value) { ((ResourceDictionary)target).Source = (Uri)value; },
            GetDelegate = delegate(object target) { return ((ResourceDictionary)target).Source; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_BeginStoryboard_Name()
    {
        var type = typeof(BeginStoryboard);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(BeginStoryboard)), // DeclaringType
            "Name", // Name
            typeof(string), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter),
            SetDelegate = delegate(object target, object value) { ((BeginStoryboard)target).Name = (string)value; },
            GetDelegate = delegate(object target) { return ((BeginStoryboard)target).Name; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ResourceDictionary_MergedDictionaries()
    {
        var type = typeof(ResourceDictionary);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ResourceDictionary)), // DeclaringType
            "MergedDictionaries", // Name
            typeof(Collection<ResourceDictionary>), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((ResourceDictionary)target).MergedDictionaries; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_KeyboardNavigation_DirectionalNavigation()
    {
        var type = typeof(KeyboardNavigation);
        var dp = KeyboardNavigation.DirectionalNavigationProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(KeyboardNavigation)), // DeclaringType
            "DirectionalNavigation", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(KeyboardNavigationMode)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_KeyboardNavigation_TabNavigation()
    {
        var type = typeof(KeyboardNavigation);
        var dp = KeyboardNavigation.TabNavigationProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(KeyboardNavigation)), // DeclaringType
            "TabNavigation", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(KeyboardNavigationMode)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ScrollBar_Orientation()
    {
        var type = typeof(ScrollBar);
        var dp = ScrollBar.OrientationProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ScrollBar)), // DeclaringType
            "Orientation", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(Orientation)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Trigger_Property()
    {
        var type = typeof(Trigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Trigger)), // DeclaringType
            "Property", // Name
            typeof(DependencyProperty), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(DependencyPropertyConverter),
            Ambient = true,
            SetDelegate = delegate(object target, object value)
            {
                ((Trigger)target).Property = (DependencyProperty)value;
            },
            GetDelegate = delegate(object target) { return ((Trigger)target).Property; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_EventTrigger_SourceName()
    {
        var type = typeof(EventTrigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(EventTrigger)), // DeclaringType
            "SourceName", // Name
            typeof(string), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter),
            SetDelegate = delegate(object target, object value) { ((EventTrigger)target).SourceName = (string)value; },
            GetDelegate = delegate(object target) { return ((EventTrigger)target).SourceName; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DefinitionBase_SharedSizeGroup()
    {
        var type = typeof(DefinitionBase);
        var dp = DefinitionBase.SharedSizeGroupProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DefinitionBase)), // DeclaringType
            "SharedSizeGroup", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ToolTipService_ToolTip()
    {
        var type = typeof(ToolTipService);
        var dp = ToolTipService.ToolTipProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ToolTipService)), // DeclaringType
            "ToolTip", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_PathFigure_IsClosed()
    {
        var type = typeof(PathFigure);
        var dp = PathFigure.IsClosedProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(PathFigure)), // DeclaringType
            "IsClosed", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_PathFigure_IsFilled()
    {
        var type = typeof(PathFigure);
        var dp = PathFigure.IsFilledProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(PathFigure)), // DeclaringType
            "IsFilled", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ButtonBase_ClickMode()
    {
        var type = typeof(ButtonBase);
        var dp = ButtonBase.ClickModeProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ButtonBase)), // DeclaringType
            "ClickMode", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(ClickMode)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Block_TextAlignment()
    {
        var type = typeof(Block);
        var dp = Block.TextAlignmentProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Block)), // DeclaringType
            "TextAlignment", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(TextAlignment)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UIElement_RenderTransformOrigin()
    {
        var type = typeof(UIElement);
        var dp = UIElement.RenderTransformOriginProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UIElement)), // DeclaringType
            "RenderTransformOrigin", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(PointConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Pen_LineJoin()
    {
        var type = typeof(Pen);
        var dp = Pen.LineJoinProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Pen)), // DeclaringType
            "LineJoin", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(PenLineJoin)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_BulletDecorator_Bullet()
    {
        var type = typeof(BulletDecorator);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(BulletDecorator)), // DeclaringType
            "Bullet", // Name
            typeof(UIElement), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            SetDelegate =
                delegate(object target, object value) { ((BulletDecorator)target).Bullet = (UIElement)value; },
            GetDelegate = delegate(object target) { return ((BulletDecorator)target).Bullet; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UIElement_SnapsToDevicePixels()
    {
        var type = typeof(UIElement);
        var dp = UIElement.SnapsToDevicePixelsProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UIElement)), // DeclaringType
            "SnapsToDevicePixels", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UIElement_CommandBindings()
    {
        var type = typeof(UIElement);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UIElement)), // DeclaringType
            "CommandBindings", // Name
            typeof(CommandBindingCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((UIElement)target).CommandBindings; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UIElement_InputBindings()
    {
        var type = typeof(UIElement);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UIElement)), // DeclaringType
            "InputBindings", // Name
            typeof(InputBindingCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((UIElement)target).InputBindings; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_SolidColorBrush_Color()
    {
        var type = typeof(SolidColorBrush);
        var dp = SolidColorBrush.ColorProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(SolidColorBrush)), // DeclaringType
            "Color", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(ColorConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Brush_Opacity()
    {
        var type = typeof(Brush);
        var dp = Brush.OpacityProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Brush)), // DeclaringType
            "Opacity", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(DoubleConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBoxBase_AcceptsTab()
    {
        var type = typeof(TextBoxBase);
        var dp = TextBoxBase.AcceptsTabProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBoxBase)), // DeclaringType
            "AcceptsTab", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_PathSegment_IsStroked()
    {
        var type = typeof(PathSegment);
        var dp = PathSegment.IsStrokedProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(PathSegment)), // DeclaringType
            "IsStroked", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_VirtualizingPanel_IsVirtualizing()
    {
        var type = typeof(VirtualizingPanel);
        var dp = VirtualizingPanel.IsVirtualizingProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(VirtualizingPanel)), // DeclaringType
            "IsVirtualizing", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Shape_Stretch()
    {
        var type = typeof(Shape);
        var dp = Shape.StretchProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Shape)), // DeclaringType
            "Stretch", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(Stretch)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Frame_JournalOwnership()
    {
        var type = typeof(Frame);
        var dp = Frame.JournalOwnershipProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Frame)), // DeclaringType
            "JournalOwnership", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(JournalOwnership)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Frame_NavigationUIVisibility()
    {
        var type = typeof(Frame);
        var dp = Frame.NavigationUIVisibilityProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Frame)), // DeclaringType
            "NavigationUIVisibility", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(NavigationUIVisibility)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Storyboard_TargetName()
    {
        var type = typeof(Storyboard);
        var dp = Storyboard.TargetNameProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Storyboard)), // DeclaringType
            "TargetName", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_XmlDataProvider_XPath()
    {
        var type = typeof(XmlDataProvider);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(XmlDataProvider)), // DeclaringType
            "XPath", // Name
            typeof(string), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter),
            SetDelegate = delegate(object target, object value) { ((XmlDataProvider)target).XPath = (string)value; },
            GetDelegate = delegate(object target) { return ((XmlDataProvider)target).XPath; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Selector_IsSelected()
    {
        var type = typeof(Selector);
        var dp = Selector.IsSelectedProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Selector)), // DeclaringType
            "IsSelected", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_DataTemplate_DataType()
    {
        var type = typeof(DataTemplate);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(DataTemplate)), // DeclaringType
            "DataType", // Name
            typeof(object), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object),
            Ambient = true,
            SetDelegate = delegate(object target, object value) { ((DataTemplate)target).DataType = value; },
            GetDelegate = delegate(object target) { return ((DataTemplate)target).DataType; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Shape_StrokeMiterLimit()
    {
        var type = typeof(Shape);
        var dp = Shape.StrokeMiterLimitProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Shape)), // DeclaringType
            "StrokeMiterLimit", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(DoubleConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_UIElement_AllowDrop()
    {
        var type = typeof(UIElement);
        var dp = UIElement.AllowDropProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(UIElement)), // DeclaringType
            "AllowDrop", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MenuItem_IsChecked()
    {
        var type = typeof(MenuItem);
        var dp = MenuItem.IsCheckedProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MenuItem)), // DeclaringType
            "IsChecked", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Panel_IsItemsHost()
    {
        var type = typeof(Panel);
        var dp = Panel.IsItemsHostProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Panel)), // DeclaringType
            "IsItemsHost", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Binding_XPath()
    {
        var type = typeof(Binding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Binding)), // DeclaringType
            "XPath", // Name
            typeof(string), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(StringConverter),
            SetDelegate = delegate(object target, object value) { ((Binding)target).XPath = (string)value; },
            GetDelegate = delegate(object target) { return ((Binding)target).XPath; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Window_AllowsTransparency()
    {
        var type = typeof(Window);
        var dp = Window.AllowsTransparencyProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Window)), // DeclaringType
            "AllowsTransparency", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(BooleanConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ObjectDataProvider_ObjectType()
    {
        var type = typeof(ObjectDataProvider);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ObjectDataProvider)), // DeclaringType
            "ObjectType", // Name
            typeof(Type), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(Type),
            SetDelegate = delegate(object target, object value)
            {
                ((ObjectDataProvider)target).ObjectType = (Type)value;
            },
            GetDelegate = delegate(object target) { return ((ObjectDataProvider)target).ObjectType; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_ToolBar_Orientation()
    {
        var type = typeof(ToolBar);
        var dp = ToolBar.OrientationProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(ToolBar)), // DeclaringType
            "Orientation", // Name
            dp, // DependencyProperty
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(Orientation),
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBoxBase_VerticalScrollBarVisibility()
    {
        var type = typeof(TextBoxBase);
        var dp = TextBoxBase.VerticalScrollBarVisibilityProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBoxBase)), // DeclaringType
            "VerticalScrollBarVisibility", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(ScrollBarVisibility)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_TextBoxBase_HorizontalScrollBarVisibility()
    {
        var type = typeof(TextBoxBase);
        var dp = TextBoxBase.HorizontalScrollBarVisibilityProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(TextBoxBase)), // DeclaringType
            "HorizontalScrollBarVisibility", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(ScrollBarVisibility)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_FrameworkElement_Triggers()
    {
        var type = typeof(FrameworkElement);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(FrameworkElement)), // DeclaringType
            "Triggers", // Name
            typeof(TriggerCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((FrameworkElement)target).Triggers; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_MultiDataTrigger_Conditions()
    {
        var type = typeof(MultiDataTrigger);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(MultiDataTrigger)), // DeclaringType
            "Conditions", // Name
            typeof(ConditionCollection), // type
            true, // IsReadOnly
            false // IsAttachable
        )
        {
            GetDelegate = delegate(object target) { return ((MultiDataTrigger)target).Conditions; },
            IsWritePrivate = true
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_KeyBinding_Key()
    {
        var type = typeof(KeyBinding);
        var dp = KeyBinding.KeyProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(KeyBinding)), // DeclaringType
            "Key", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            TypeConverterType = typeof(KeyConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Binding_ConverterParameter()
    {
        var type = typeof(Binding);
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Binding)), // DeclaringType
            "ConverterParameter", // Name
            typeof(object), // type
            false, // IsReadOnly
            false // IsAttachable
        )
        {
            HasSpecialTypeConverter = true,
            TypeConverterType = typeof(object),
            SetDelegate = delegate(object target, object value) { ((Binding)target).ConverterParameter = value; },
            GetDelegate = delegate(object target) { return ((Binding)target).ConverterParameter; }
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Canvas_Top()
    {
        var type = typeof(Canvas);
        var dp = Canvas.TopProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Canvas)), // DeclaringType
            "Top", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Canvas_Left()
    {
        var type = typeof(Canvas);
        var dp = Canvas.LeftProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Canvas)), // DeclaringType
            "Left", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Canvas_Bottom()
    {
        var type = typeof(Canvas);
        var dp = Canvas.BottomProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Canvas)), // DeclaringType
            "Bottom", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Canvas_Right()
    {
        var type = typeof(Canvas);
        var dp = Canvas.RightProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Canvas)), // DeclaringType
            "Right", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(LengthConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WpfKnownMember Create_BamlProperty_Storyboard_TargetProperty()
    {
        var type = typeof(Storyboard);
        var dp = Storyboard.TargetPropertyProperty;
        var bamlMember = new WpfKnownMember(this, // Schema Context
            GetXamlType(typeof(Storyboard)), // DeclaringType
            "TargetProperty", // Name
            dp, // DependencyProperty
            false, // IsReadOnly
            true // IsAttachable
        )
        {
            TypeConverterType = typeof(PropertyPathConverter)
        };
        bamlMember.Freeze();
        return bamlMember;
    }
}