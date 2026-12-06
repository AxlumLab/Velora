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
    internal static class XplatExceptionExtensions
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
            return false;
        }
    }
}

namespace System.Printing
{
    namespace Interop
    {
        internal sealed class PrintTicketConverter : IDisposable
        {
            public PrintTicketConverter(string deviceName, int clientPrintSchemaVersion)
            {
            }

            public static int MaxPrintSchemaVersion => 1;

            public void Dispose()
            {
            }

            public PrintTicket ConvertDevModeToPrintTicket(byte[] devMode)
            {
                return new PrintTicket();
            }

            public byte[] ConvertPrintTicketToDevMode(PrintTicket printTicket, BaseDevModeType baseType)
            {
                return [];
            }
        }

        internal enum BaseDevModeType
        {
            UserDefault,
            PrinterDefault
        }
    }

    public sealed class PrintTicket
    {
        public PageMediaSize? PageMediaSize { get; set; }
        public PageOrientation? PageOrientation { get; set; }
        public int? CopyCount { get; set; }

        public MemoryStream GetXmlStream()
        {
            return new MemoryStream();
        }

        public PrintTicket Clone()
        {
            return new PrintTicket();
        }
    }

    public sealed class PageMediaSize
    {
        public PageMediaSize(double width, double height)
        {
            Width = width;
            Height = height;
        }

        public double? Width { get; set; }
        public double? Height { get; set; }
    }

    public enum PageOrientation
    {
        Unknown,
        Portrait,
        Landscape,
        ReversePortrait,
        ReverseLandscape
    }

    public enum EnumeratedPrintQueueTypes
    {
        Local = 1,
        Connections = 2
    }

    public enum PrintQueueIndexedProperty
    {
        Name,
        ShareName,
        Comment,
        Location,
        Description,
        Driver,
        Port,
        QueueAttributes
    }

    public sealed class PrintDocumentImageableArea
    {
        public double OriginWidth { get; set; }
        public double OriginHeight { get; set; }
        public double ExtentWidth { get; set; } = 816;
        public double ExtentHeight { get; set; } = 1056;
        public double MediaSizeWidth { get; set; } = 816;
        public double MediaSizeHeight { get; set; } = 1056;
        public PageOrientation Orientation { get; set; }
    }

    public sealed class PrintCapabilities
    {
        public int? MaxCopyCount => 1;
        public PageOrientation[] PageOrientationCapability => [];
        public double? OrientedPageMediaWidth => 816;
        public double? OrientedPageMediaHeight => 1056;
    }

    public sealed class PrintJobSettings
    {
        public string? Description { get; set; }
        public PrintTicket CurrentPrintTicket { get; set; } = new();
    }

    public sealed class PrintQueue
    {
        public PrintQueue(PrintServer server, string queueName)
        {
            Name = queueName;
        }

        public string Name { get; }
        public string FullName => Name;
        public bool InPartialTrust { get; set; }
        public PrintTicket DefaultPrintTicket { get; set; } = new();
        public PrintTicket UserPrintTicket { get; set; } = new();
        public PrintJobSettings CurrentJobSettings { get; } = new();
        public bool IsOffline => false;
        public int NumberOfJobs => 0;
        public string QueueStatus => string.Empty;

        public PrintCapabilities GetPrintCapabilities(PrintTicket printTicket)
        {
            return new PrintCapabilities();
        }

        public ValidationResult MergeAndValidatePrintTicket(PrintTicket baseTicket, PrintTicket deltaTicket)
        {
            return new ValidationResult { ValidatedPrintTicket = baseTicket ?? new PrintTicket() };
        }

        public static XpsDocumentWriter CreateXpsDocumentWriter(PrintQueue queue)
        {
            return new XpsDocumentWriter();
        }

        public static XpsDocumentWriter? CreateXpsDocumentWriter(ref PrintDocumentImageableArea? imageableArea)
        {
            imageableArea = null;
            return null;
        }

        public void Dispose()
        {
        }
    }

    public sealed class PrintQueueCollection : List<PrintQueue>
    {
    }

    public struct ValidationResult
    {
        public PrintTicket ValidatedPrintTicket { get; set; }
        public bool IsValidated => true;
    }

    public class PrintServer : IDisposable
    {
        public void Dispose()
        {
        }
    }

    public sealed class LocalPrintServer : PrintServer
    {
        public PrintQueue DefaultPrintQueue => GetDefaultPrintQueue();

        public PrintQueueCollection GetPrintQueues(EnumeratedPrintQueueTypes[] enumerationFlags)
        {
            return new PrintQueueCollection();
        }

        public PrintQueueCollection GetPrintQueues(PrintQueueIndexedProperty[] propertiesFilter,
            EnumeratedPrintQueueTypes[] enumerationFlags)
        {
            return new PrintQueueCollection();
        }

        public static PrintQueue GetDefaultPrintQueue()
        {
            return new PrintQueue(new PrintServer(), "Default");
        }
    }

    public sealed class PrintSystemException : Exception
    {
    }

    public sealed class PrintQueueException : Exception
    {
    }

    public sealed class PrintingNotSupportedException : Exception
    {
    }
}

namespace System.Windows.Xps
{
    namespace Serialization
    {
        public enum PrintTicketLevel
        {
            None = 0,
            FixedDocumentSequencePrintTicket = 1,
            FixedDocumentPrintTicket = 2,
            FixedPagePrintTicket = 3
        }

        public sealed class XpsSerializerFactory : ISerializerFactory
        {
            public string DisplayName => "XPS";
            public string ManufacturerName => "WPF";
            public Uri? ManufacturerWebsite => null;
            public string DefaultFileExtension => ".xps";

            public SerializerWriter? CreateSerializerWriter(Stream stream)
            {
                return null;
            }
        }
    }

    public sealed class XpsDocumentWriter
    {
        public event WritingCompletedEventHandler WritingCompleted
        {
            add { }
            remove { }
        }

        public event WritingCancelledEventHandler WritingCancelled
        {
            add { }
            remove { }
        }

        public event WritingPrintTicketRequiredEventHandler WritingPrintTicketRequired
        {
            add { }
            remove { }
        }

        public event WritingProgressChangedEventHandler WritingProgressChanged
        {
            add { }
            remove { }
        }

        public void Write(FixedDocument document)
        {
        }

        public void Write(FixedDocumentSequence sequence)
        {
        }

        public void Write(DocumentPaginator paginator)
        {
        }

        public void Write(DocumentPaginator paginator, PrintTicket printTicket)
        {
        }

        public void Write(Visual visual)
        {
        }

        public void Write(Visual visual, PrintTicket printTicket)
        {
        }

        public void WriteAsync(DocumentPaginator documentPaginator)
        {
        }

        public void WriteAsync(DocumentPaginator documentPaginator, object userState)
        {
        }

        public void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket)
        {
        }

        public void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket, object userState)
        {
        }

        public void WriteAsync(FixedDocument fixedDocument)
        {
        }

        public void WriteAsync(FixedDocument fixedDocument, object userState)
        {
        }

        public void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket)
        {
        }

        public void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket, object userState)
        {
        }

        public void WriteAsync(FixedDocumentSequence fixedDocumentSequence)
        {
        }

        public void WriteAsync(FixedDocumentSequence fixedDocumentSequence, object userState)
        {
        }

        public void WriteAsync(Visual visual)
        {
        }

        public void WriteAsync(Visual visual, PrintTicket printTicket)
        {
        }

        public void CancelAsync()
        {
        }
    }

    public sealed class XpsSerializerFactory : ISerializerFactory
    {
        public string DisplayName => "XPS";
        public string ManufacturerName => "WPF";
        public Uri? ManufacturerWebsite => null;
        public string DefaultFileExtension => ".xps";

        public SerializerWriter? CreateSerializerWriter(Stream stream)
        {
            return null;
        }
    }
}

namespace System.Windows.Documents
{
    internal static class PresentationUIStyleResources
    {
    }
}

namespace MS.Internal.Documents
{
    internal sealed class FindToolBar : Control
    {
        public string SearchText => string.Empty;
        public bool SearchUp { get; set; }
        public bool MatchCase { get; set; }
        public bool MatchWholeWord { get; set; }
        public bool MatchDiacritic { get; set; }
        public bool MatchDiacritics { get; set; }
        public bool MatchKashida { get; set; }
        public bool MatchAlefHamza { get; set; }
        public bool DocumentLoaded { get; set; }
        public event EventHandler? FindClicked;

        public void GoToTextBox()
        {
        }

        internal void OnFindClick()
        {
            FindClicked?.Invoke(this, EventArgs.Empty);
        }
    }

    internal sealed class DocumentApplicationState
    {
    }

    internal sealed class DocumentApplicationDocumentViewer : DocumentViewer
    {
        public DocumentApplicationState? StoredDocumentApplicationState { get; set; }

        public void SetUIToStoredState()
        {
        }
    }
}

#endif