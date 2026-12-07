// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if WPF_XPLAT
#nullable enable

using System.Diagnostics.Tracing;
using System.IO;
using System.Printing;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Media;
using System.Windows.Xps;

namespace Accessibility
{
    internal interface IAccessible
    {
    }
}

namespace MS.Internal
{
    internal static class VeloraExceptionExtensions
    {
        public static bool IsCriticalException(this Exception ex)
        {
            return ex is OutOfMemoryException or StackOverflowException;
        }
    }
}

namespace MS.Internal.Telemetry.PresentationFramework
{
    internal static class TelemetryEventSource
    {
        public const EventKeywords MeasuresKeyword = 0;
        public const EventTags DropPii = 0;

        public static EventSourceOptions MeasuresOptions()
        {
            return default;
        }
    }

    internal static class ControlsTraceLogger
    {
        public static void AddControl(TelemetryControls control)
        {
        }

        public static void LogUsedControlsDetails()
        {
        }
    }

    internal enum TelemetryControls
    {
        AccessText,
        AdornerLayer,
        AdornedElementPlaceholder,
        Border,
        BulletDecorator,
        Button,
        Calendar,
        CalendarButton,
        CalendarDayButton,
        CalendarItem,
        Canvas,
        CheckBox,
        ComboBox,
        ComboBoxItem,
        ContentControl,
        ContentPresenter,
        ContextMenu,
        Control,
        DataGrid,
        DataGridCell,
        DataGridCellsPanel,
        DataGridColumnHeader,
        DataGridDetailsPresenter,
        DataGridRow,
        DataGridRowHeader,
        DataGridRowsPresenter,
        DatePicker,
        DatePickerTextBox,
        Decorator,
        DockPanel,
        DocumentPageView,
        DocumentReference,
        DocumentViewer,
        Ellipse,
        Expander,
        FixedDocument,
        FixedDocumentSequence,
        FixedPage,
        FlowDocument,
        FlowDocumentPageViewer,
        FlowDocumentReader,
        FlowDocumentScrollViewer,
        Frame,
        Grid,
        GridSplitter,
        GridView,
        GridViewColumnHeader,
        GridViewHeaderRowPresenter,
        GridViewRowPresenter,
        GroupBox,
        GroupItem,
        HeaderedContentControl,
        HeaderedItemsControl,
        Hyperlink,
        Image,
        InkCanvas,
        InkPresenter,
        ItemsControl,
        ItemsPresenter,
        Label,
        Line,
        ListBox,
        ListBoxItem,
        ListView,
        ListViewItem,
        MediaElement,
        Menu,
        MenuItem,
        NavigationWindow,
        Page,
        PageContent,
        Panel,
        PasswordBox,
        Path,
        Polygon,
        Polyline,
        Popup,
        ProgressBar,
        RadioButton,
        RangeBase,
        Rectangle,
        RepeatButton,
        ResizeGrip,
        RichTextBox,
        ScrollBar,
        ScrollContentPresenter,
        ScrollViewer,
        Separator,
        Slider,
        StackPanel,
        StatusBar,
        StatusBarItem,
        TabControl,
        TabItem,
        TabPanel,
        TextBlock,
        TextBox,
        Thumb,
        TickBar,
        ToggleButton,
        ToolBar,
        ToolBarOverflowPanel,
        ToolBarPanel,
        ToolBarTray,
        ToolTip,
        Track,
        TreeView,
        TreeViewItem,
        UniformGrid,
        UserControl,
        Viewbox,
        ViewBox = Viewbox,
        Viewport3D,
        VirtualizingStackPanel,
        WebBrowser,
        Window,
        WrapPanel
    }

    internal sealed class TraceLoggingProvider
    {
        public static EventSource? GetProvider()
        {
            return null;
        }
    }
}

namespace System.Private.Windows.BinaryFormat
{
    internal static class BinaryFormatWriter
    {
        public static bool TryWriteFrameworkObject(Stream stream, object value)
        {
            MS.Win32.VeloraStubTrace.WarnOnce("BinaryFormatWriter.TryWriteFrameworkObject");
            return false;
        }
    }
}

#endif
