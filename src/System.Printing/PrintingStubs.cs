// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// ------------------------------------------------------------------------------
// Changes to this file must follow the http://aka.ms/api-review process.
// ------------------------------------------------------------------------------
using System.Reflection;

namespace System.Printing
{
    [System.FlagsAttribute]
    public enum EnumeratedPrintQueueTypes
    {
        Connections = 16,
        DirectPrinting = 2,
        EnableBidi = 2048,
        EnableDevQuery = 128,
        Fax = 16384,
        KeepPrintedJobs = 256,
        Local = 64,
        PublishedInDirectoryServices = 8192,
        PushedMachineConnection = 262144,
        PushedUserConnection = 131072,
        Queued = 1,
        RawOnly = 4096,
        Shared = 8,
        TerminalServer = 32768,
        WorkOffline = 1024,
    }

    public sealed partial class LocalPrintServer : System.Printing.PrintServer
    {
        public LocalPrintServer()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public LocalPrintServer(System.Printing.LocalPrintServerIndexedProperty[] propertiesFilter)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public LocalPrintServer(System.Printing.LocalPrintServerIndexedProperty[] propertiesFilter, System.Printing.PrintSystemDesiredAccess desiredAccess)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public LocalPrintServer(System.Printing.PrintSystemDesiredAccess desiredAccess)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public LocalPrintServer(string[] propertiesFilter)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public LocalPrintServer(string[] propertiesFilter, System.Printing.PrintSystemDesiredAccess desiredAccess)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueue DefaultPrintQueue
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public sealed override void Commit()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public bool ConnectToPrintQueue(System.Printing.PrintQueue printer)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public bool ConnectToPrintQueue(string printQueuePath)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public bool DisconnectFromPrintQueue(System.Printing.PrintQueue printer)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public bool DisconnectFromPrintQueue(string printQueuePath)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static System.Printing.PrintQueue GetDefaultPrintQueue()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public sealed override void Refresh()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public enum LocalPrintServerIndexedProperty
    {
        BeepEnabled = 5,
        DefaultPortThreadPriority = 2,
        DefaultPrintQueue = 12,
        DefaultSchedulerPriority = 4,
        DefaultSpoolDirectory = 0,
        EventLog = 7,
        MajorVersion = 8,
        MinorVersion = 9,
        NetPopup = 6,
        PortThreadPriority = 1,
        RestartJobOnPoolEnabled = 11,
        RestartJobOnPoolTimeout = 10,
        SchedulerPriority = 3,
    }

    public partial class PrintDocumentImageableArea
    {
        internal PrintDocumentImageableArea()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public double ExtentHeight
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public double ExtentWidth
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public double MediaSizeHeight
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public double MediaSizeWidth
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public double OriginHeight
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public double OriginWidth
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }
    }

    public sealed partial class PrintDriver : System.Printing.PrintFilter
    {
        internal PrintDriver()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public sealed override void Commit()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public sealed override void Refresh()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public abstract partial class PrintFilter : System.Printing.PrintSystemObject
    {
        internal PrintFilter()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public partial class PrintJobInfoCollection : System.Printing.PrintSystemObjects, System.Collections.Generic.IEnumerable<System.Printing.PrintSystemJobInfo>, System.Collections.IEnumerable, System.IDisposable
    {
        public PrintJobInfoCollection(System.Printing.PrintQueue printQueue, string[] propertyFilter)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void Add(System.Printing.PrintSystemJobInfo printObject)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected override void Dispose(bool A_0)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public virtual System.Collections.Generic.IEnumerator<System.Printing.PrintSystemJobInfo> GetEnumerator()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        // manual
        public virtual System.Collections.IEnumerator GetNonGenericEnumerator()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public enum PrintJobPriority
    {
        Default = 1,
        Maximum = 99,
        Minimum = 1,
        None = 0,
    }

    public partial class PrintJobSettings
    {
        internal PrintJobSettings()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintTicket CurrentPrintTicket
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public string Description
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }
    }

    [System.FlagsAttribute]
    public enum PrintJobStatus
    {
        Blocked = 512,
        Completed = 4096,
        Deleted = 256,
        Deleting = 4,
        Error = 2,
        None = 0,
        Offline = 32,
        PaperOut = 64,
        Paused = 1,
        Printed = 128,
        Printing = 16,
        Restarted = 2048,
        Retained = 8192,
        Spooling = 8,
        UserIntervention = 1024,
    }

    public enum PrintJobType
    {
        Legacy = 2,
        None = 0,
        Xps = 1,
    }

    public sealed partial class PrintPort : System.Printing.PrintSystemObject
    {
        internal PrintPort()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public sealed override void Commit()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public sealed override void Refresh()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public sealed partial class PrintProcessor : System.Printing.PrintFilter
    {
        internal PrintProcessor()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public sealed override void Commit()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public sealed override void Refresh()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public partial class PrintQueue : System.Printing.PrintSystemObject
    {
        public PrintQueue(System.Printing.PrintServer printServer, string printQueueName)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueue(System.Printing.PrintServer printServer, string printQueueName, int printSchemaVersion)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueue(System.Printing.PrintServer printServer, string printQueueName, int printSchemaVersion, System.Printing.PrintSystemDesiredAccess desiredAccess)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueue(System.Printing.PrintServer printServer, string printQueueName, System.Printing.PrintQueueIndexedProperty[] propertyFilter)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueue(System.Printing.PrintServer printServer, string printQueueName, System.Printing.PrintQueueIndexedProperty[] propertyFilter, System.Printing.PrintSystemDesiredAccess desiredAccess)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueue(System.Printing.PrintServer printServer, string printQueueName, System.Printing.PrintSystemDesiredAccess desiredAccess)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueue(System.Printing.PrintServer printServer, string printQueueName, string[] propertyFilter)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueue(System.Printing.PrintServer printServer, string printQueueName, string[] propertyFilter, System.Printing.PrintSystemDesiredAccess desiredAccess)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public virtual int AveragePagesPerMinute
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int ClientPrintSchemaVersion
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual string Comment
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Printing.PrintJobSettings CurrentJobSettings
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual System.Printing.PrintTicket DefaultPrintTicket
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual int DefaultPriority
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual string Description
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public string FullName
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool HasPaperProblem
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool HasToner
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual System.Printing.PrintServer HostingPrintServer
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            protected set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool InPartialTrust
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsBidiEnabled
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsBusy
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsDevQueryEnabled
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsDirect
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsDoorOpened
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsHidden
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsInError
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsInitializing
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsIOActive
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsManualFeedRequired
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsNotAvailable
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsOffline
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsOutOfMemory
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsOutOfPaper
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsOutputBinFull
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsPaperJammed
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsPaused
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsPendingDeletion
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsPowerSaveOn
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsPrinting
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsProcessing
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsPublished
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsQueued
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsRawOnlyEnabled
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsServerUnknown
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsShared
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsTonerLow
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsWaiting
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsWarmingUp
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsXpsDevice
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool KeepPrintedJobs
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual string Location
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public static int MaxPrintSchemaVersion
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public sealed override string Name
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            internal set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool NeedUserIntervention
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual int NumberOfJobs
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool PagePunt
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool PrintingIsCancelled
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual int Priority
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Printing.PrintQueueAttributes QueueAttributes
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual System.Printing.PrintDriver QueueDriver
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual System.Printing.PrintPort QueuePort
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual System.Printing.PrintProcessor QueuePrintProcessor
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Printing.PrintQueueStatus QueueStatus
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool ScheduleCompletedJobsFirst
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual string SeparatorFile
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual string ShareName
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual int StartTimeOfDay
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual int UntilTimeOfDay
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual System.Printing.PrintTicket UserPrintTicket
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Printing.PrintSystemJobInfo AddJob()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintSystemJobInfo AddJob(string jobName)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintSystemJobInfo AddJob(string jobName, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintSystemJobInfo AddJob(string jobName, string documentPath, bool fastCopy)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintSystemJobInfo AddJob(string jobName, string documentPath, bool fastCopy, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Commit()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static System.Windows.Xps.XpsDocumentWriter CreateXpsDocumentWriter(ref double width, ref double height)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static System.Windows.Xps.XpsDocumentWriter CreateXpsDocumentWriter(ref System.Printing.PrintDocumentImageableArea documentImageableArea)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static System.Windows.Xps.XpsDocumentWriter CreateXpsDocumentWriter(ref System.Printing.PrintDocumentImageableArea documentImageableArea, ref System.Windows.Controls.PageRangeSelection pageRangeSelection, ref System.Windows.Controls.PageRange pageRange)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static System.Windows.Xps.XpsDocumentWriter CreateXpsDocumentWriter(System.Printing.PrintQueue printQueue)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static System.Windows.Xps.XpsDocumentWriter CreateXpsDocumentWriter(string jobDescription, ref System.Printing.PrintDocumentImageableArea documentImageableArea)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static System.Windows.Xps.XpsDocumentWriter CreateXpsDocumentWriter(string jobDescription, ref System.Printing.PrintDocumentImageableArea documentImageableArea, ref System.Windows.Controls.PageRangeSelection pageRangeSelection, ref System.Windows.Controls.PageRange pageRange)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintSystemJobInfo GetJob(int jobId)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintCapabilities GetPrintCapabilities()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintCapabilities GetPrintCapabilities(System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.IO.MemoryStream GetPrintCapabilitiesAsXml()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.IO.MemoryStream GetPrintCapabilitiesAsXml(System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintJobInfoCollection GetPrintJobInfoCollection()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.ValidationResult MergeAndValidatePrintTicket(System.Printing.PrintTicket basePrintTicket, System.Printing.PrintTicket deltaPrintTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.ValidationResult MergeAndValidatePrintTicket(System.Printing.PrintTicket basePrintTicket, System.Printing.PrintTicket deltaPrintTicket, System.Printing.PrintTicketScope scope)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public virtual void Pause()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public virtual void Purge()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Refresh()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public virtual void Resume()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    [System.FlagsAttribute]
    public enum PrintQueueAttributes
    {
        Direct = 2,
        EnableBidi = 2048,
        EnableDevQuery = 128,
        Hidden = 32,
        KeepPrintedJobs = 256,
        None = 0,
        Published = 8192,
        Queued = 1,
        RawOnly = 4096,
        ScheduleCompletedJobsFirst = 512,
        Shared = 8,
    }

    public partial class PrintQueueCollection : System.Printing.PrintSystemObjects, System.Collections.Generic.IEnumerable<System.Printing.PrintQueue>, System.Collections.IEnumerable, System.IDisposable
    {
        public PrintQueueCollection()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueueCollection(System.Printing.PrintServer printServer, string[] propertyFilter)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueueCollection(System.Printing.PrintServer printServer, string[] propertyFilter, System.Printing.EnumeratedPrintQueueTypes[] enumerationFlag)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static object SyncRoot
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public void Add(System.Printing.PrintQueue printObject)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected override void Dispose(bool A_0)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public virtual System.Collections.Generic.IEnumerator<System.Printing.PrintQueue> GetEnumerator()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        //manual
        public virtual System.Collections.IEnumerator GetNonGenericEnumerator()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public enum PrintQueueIndexedProperty
    {
        AveragePagesPerMinute = 9,
        Comment = 2,
        DefaultPrintTicket = 19,
        DefaultPriority = 6,
        Description = 4,
        HostingPrintServer = 15,
        Location = 3,
        Name = 0,
        NumberOfJobs = 10,
        Priority = 5,
        QueueAttributes = 11,
        QueueDriver = 12,
        QueuePort = 13,
        QueuePrintProcessor = 14,
        QueueStatus = 16,
        SeparatorFile = 17,
        ShareName = 1,
        StartTimeOfDay = 7,
        UntilTimeOfDay = 8,
        UserPrintTicket = 18,
    }

    [System.FlagsAttribute]
    public enum PrintQueueStatus
    {
        Busy = 512,
        DoorOpen = 4194304,
        Error = 2,
        Initializing = 32768,
        IOActive = 256,
        ManualFeed = 32,
        None = 0,
        NotAvailable = 4096,
        NoToner = 262144,
        Offline = 128,
        OutOfMemory = 2097152,
        OutputBinFull = 2048,
        PagePunt = 524288,
        PaperJam = 8,
        PaperOut = 16,
        PaperProblem = 64,
        Paused = 1,
        PendingDeletion = 4,
        PowerSave = 16777216,
        Printing = 1024,
        Processing = 16384,
        ServerUnknown = 8388608,
        TonerLow = 131072,
        UserIntervention = 1048576,
        Waiting = 8192,
        WarmingUp = 65536,
    }

    public partial class PrintQueueStream : System.IO.Stream
    {
        public PrintQueueStream(System.Printing.PrintQueue printQueue, string printJobName)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueueStream(System.Printing.PrintQueue printQueue, string printJobName, bool commitDataOnClose)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueueStream(System.Printing.PrintQueue printQueue, string printJobName, bool commitDataOnClose, System.Printing.PrintTicket printTicket)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override bool CanRead
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public override bool CanSeek
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public override bool CanWrite
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int JobIdentifier
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public override long Length
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public override long Position
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public override System.IAsyncResult BeginWrite(byte[] buffer, int offset, int count, System.AsyncCallback callback, object state)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Close()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected override void Dispose(bool A_0)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void EndWrite(System.IAsyncResult asyncResult)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        ~PrintQueueStream()
        {
        }

        public override void Flush()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void HandlePackagingProgressEvent(object sender, System.Windows.Xps.Packaging.PackagingProgressEventArgs e)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override long Seek(long offset, System.IO.SeekOrigin origin)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void SetLength(long value)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public partial class PrintQueueStringProperty
    {
        public PrintQueueStringProperty()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public string Name
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Printing.PrintQueueStringPropertyType Type
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }
    }

    public enum PrintQueueStringPropertyType
    {
        Comment = 1,
        Location = 0,
        ShareName = 2,
    }

    public partial class PrintServer : System.Printing.PrintSystemObject
    {
        public PrintServer()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintServer(System.Printing.PrintSystemDesiredAccess desiredAccess)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintServer(string path)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintServer(string path, System.Printing.PrintServerIndexedProperty[] propertiesFilter)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintServer(string path, System.Printing.PrintServerIndexedProperty[] propertiesFilter, System.Printing.PrintSystemDesiredAccess desiredAccess)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintServer(string path, System.Printing.PrintSystemDesiredAccess desiredAccess)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintServer(string path, string[] propertiesFilter)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintServer(string path, string[] propertiesFilter, System.Printing.PrintSystemDesiredAccess desiredAccess)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public bool BeepEnabled
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Threading.ThreadPriority DefaultPortThreadPriority
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Threading.ThreadPriority DefaultSchedulerPriority
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public string DefaultSpoolDirectory
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Printing.PrintServerEventLoggingTypes EventLog
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected bool IsDelayInitialized
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int MajorVersion
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int MinorVersion
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public sealed override string Name
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool NetPopup
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Threading.ThreadPriority PortThreadPriority
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool RestartJobOnPoolEnabled
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int RestartJobOnPoolTimeout
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Threading.ThreadPriority SchedulerPriority
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public byte SubSystemVersion
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public override void Commit()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static bool DeletePrintQueue(System.Printing.PrintQueue printQueue)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static bool DeletePrintQueue(string printQueueName)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueue GetPrintQueue(string printQueueName)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueue GetPrintQueue(string printQueueName, string[] propertiesFilter)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueueCollection GetPrintQueues()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueueCollection GetPrintQueues(System.Printing.EnumeratedPrintQueueTypes[] enumerationFlag)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueueCollection GetPrintQueues(System.Printing.PrintQueueIndexedProperty[] propertiesFilter)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueueCollection GetPrintQueues(System.Printing.PrintQueueIndexedProperty[] propertiesFilter, System.Printing.EnumeratedPrintQueueTypes[] enumerationFlag)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueueCollection GetPrintQueues(string[] propertiesFilter)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueueCollection GetPrintQueues(string[] propertiesFilter, System.Printing.EnumeratedPrintQueueTypes[] enumerationFlag)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueue InstallPrintQueue(string printQueueName, string driverName, string[] portNames, string printProcessorName, System.Printing.IndexedProperties.PrintPropertyDictionary initialParameters)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueue InstallPrintQueue(string printQueueName, string driverName, string[] portNames, string printProcessorName, System.Printing.PrintQueueAttributes printQueueAttributes)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueue InstallPrintQueue(string printQueueName, string driverName, string[] portNames, string printProcessorName, System.Printing.PrintQueueAttributes printQueueAttributes, System.Printing.PrintQueueStringProperty printQueueProperty, int printQueuePriority, int printQueueDefaultPriority)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueue InstallPrintQueue(string printQueueName, string driverName, string[] portNames, string printProcessorName, System.Printing.PrintQueueAttributes printQueueAttributes, string printQueueShareName, string printQueueComment, string printQueueLocation, string printQueueSeparatorFile, int printQueuePriority, int printQueueDefaultPriority)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Refresh()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    [System.FlagsAttribute]
    public enum PrintServerEventLoggingTypes
    {
        LogAllPrintingEvents = 5,
        LogPrintingErrorEvents = 2,
        LogPrintingInformationEvents = 4,
        LogPrintingSuccessEvents = 1,
        LogPrintingWarningEvents = 3,
        None = 0,
    }

    public enum PrintServerIndexedProperty
    {
        BeepEnabled = 5,
        DefaultPortThreadPriority = 2,
        DefaultSchedulerPriority = 4,
        DefaultSpoolDirectory = 0,
        EventLog = 7,
        MajorVersion = 8,
        MinorVersion = 9,
        NetPopup = 6,
        PortThreadPriority = 1,
        RestartJobOnPoolEnabled = 11,
        RestartJobOnPoolTimeout = 10,
        SchedulerPriority = 3,
    }

    public enum PrintSystemDesiredAccess
    {
        AdministratePrinter = 983052,
        AdministrateServer = 983041,
        EnumerateServer = 131074,
        None = 0,
        UsePrinter = 131080,
    }

    public partial class PrintSystemJobInfo : System.Printing.PrintSystemObject
    {
        internal PrintSystemJobInfo()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Printing.PrintQueue HostingPrintQueue
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Printing.PrintServer HostingPrintServer
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsBlocked
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsCompleted
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsDeleted
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsDeleting
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsInError
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsOffline
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsPaperOut
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsPaused
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsPrinted
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsPrinting
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsRestarted
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsRetained
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsSpooling
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public bool IsUserInterventionRequired
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int JobIdentifier
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public string JobName
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int JobSize
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Printing.PrintJobStatus JobStatus
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.IO.Stream JobStream
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int NumberOfPages
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int NumberOfPagesPrinted
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int PositionInPrintQueue
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Printing.PrintJobPriority Priority
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int StartTimeOfDay
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public string Submitter
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.DateTime TimeJobSubmitted
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int TimeSinceStartedPrinting
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public int UntilTimeOfDay
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public void Cancel()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Commit()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static System.Printing.PrintSystemJobInfo Get(System.Printing.PrintQueue printQueue, int jobIdentifier)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void Pause()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void Refresh()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void Restart()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void Resume()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public abstract partial class PrintSystemObject : System.IDisposable
    {
        protected PrintSystemObject()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected PrintSystemObject(System.Printing.PrintSystemObjectLoadMode mode)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected bool IsDisposed
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual string Name
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            internal set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual System.Printing.PrintSystemObject Parent
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.Printing.IndexedProperties.PrintPropertyDictionary PropertiesCollection
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected static string[] BaseAttributeNames()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public abstract void Commit();
        public void Dispose()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected virtual void Dispose(bool A_0)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        ~PrintSystemObject()
        {
        }

        protected void Initialize()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected virtual void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public abstract void Refresh();
    }

    public enum PrintSystemObjectLoadMode
    {
        LoadInitialized = 2,
        LoadUninitialized = 1,
        None = 0,
    }

    public partial class PrintSystemObjectPropertiesChangedEventArgs : System.EventArgs, System.IDisposable
    {
        public PrintSystemObjectPropertiesChangedEventArgs(System.Collections.Specialized.StringCollection events)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.Collections.Specialized.StringCollection PropertiesNames
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public void Dispose()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected virtual void Dispose(bool A_0)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public partial class PrintSystemObjectPropertyChangedEventArgs : System.EventArgs, System.IDisposable
    {
        public PrintSystemObjectPropertyChangedEventArgs(string eventName)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public string PropertyName
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public void Dispose()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected virtual void Dispose(bool A_0)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public abstract partial class PrintSystemObjects : System.IDisposable
    {
        protected PrintSystemObjects()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void Dispose()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected virtual void Dispose(bool A_0)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }
}

namespace System.Printing.IndexedProperties
{
    public sealed partial class PrintBooleanProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintBooleanProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintBooleanProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator bool (System.Printing.IndexedProperties.PrintBooleanProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintByteArrayProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintByteArrayProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintByteArrayProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator byte[](System.Printing.IndexedProperties.PrintByteArrayProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintDateTimeProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintDateTimeProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintDateTimeProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.ValueType(System.Printing.IndexedProperties.PrintDateTimeProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintDriverProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintDriverProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintDriverProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Printing.PrintDriver(System.Printing.IndexedProperties.PrintDriverProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintInt32Property : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintInt32Property(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintInt32Property(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator int (System.Printing.IndexedProperties.PrintInt32Property attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintJobPriorityProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintJobPriorityProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintJobPriorityProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Printing.PrintJobPriority(System.Printing.IndexedProperties.PrintJobPriorityProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintJobStatusProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintJobStatusProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintJobStatusProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Printing.PrintJobStatus(System.Printing.IndexedProperties.PrintJobStatusProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintPortProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintPortProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintPortProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Printing.PrintPort(System.Printing.IndexedProperties.PrintPortProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintProcessorProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintProcessorProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintProcessorProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Printing.PrintProcessor(System.Printing.IndexedProperties.PrintProcessorProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public abstract partial class PrintProperty : System.IDisposable, System.Runtime.Serialization.IDeserializationCallback
    {
        protected PrintProperty(string attributeName)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected bool IsDisposed
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected internal bool IsInitialized
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            protected set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public virtual string Name
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public abstract object Value { get; set; }

        public void Dispose()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected virtual void Dispose(bool A_0)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        ~PrintProperty()
        {
        }

        protected virtual void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public virtual void OnDeserialization(object sender)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    [DefaultMember("Property")]
    public partial class PrintPropertyDictionary : System.Collections.Hashtable, System.IDisposable, System.Runtime.Serialization.IDeserializationCallback, System.Runtime.Serialization.ISerializable
    {
        public PrintPropertyDictionary()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected PrintPropertyDictionary(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void Add(System.Printing.IndexedProperties.PrintProperty attributeValue)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void Dispose()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        protected virtual void Dispose(bool A_0)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

#pragma warning disable CS0672 // Member overrides obsolete member

        public override void GetObjectData(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

#pragma warning restore CS0672 // Member overrides obsolete member

        public System.Printing.IndexedProperties.PrintProperty GetProperty(string attribName)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override void OnDeserialization(object sender)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public void SetProperty(string attribName, System.Printing.IndexedProperties.PrintProperty attribValue)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }
    }

    public sealed partial class PrintQueueAttributeProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintQueueAttributeProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueueAttributeProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Printing.PrintQueueAttributes(System.Printing.IndexedProperties.PrintQueueAttributeProperty attributeRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintQueueProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintQueueProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueueProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Printing.PrintQueue(System.Printing.IndexedProperties.PrintQueueProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintQueueStatusProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintQueueStatusProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintQueueStatusProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Printing.PrintQueueStatus(System.Printing.IndexedProperties.PrintQueueStatusProperty attributeRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintServerLoggingProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintServerLoggingProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintServerLoggingProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Printing.PrintServerEventLoggingTypes(System.Printing.IndexedProperties.PrintServerLoggingProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintServerProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintServerProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintServerProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Printing.PrintServer(System.Printing.IndexedProperties.PrintServerProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintStreamProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintStreamProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintStreamProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.IO.Stream(System.Printing.IndexedProperties.PrintStreamProperty attributeRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintStringProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintStringProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintStringProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator string (System.Printing.IndexedProperties.PrintStringProperty attributeRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintSystemTypeProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintSystemTypeProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintSystemTypeProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Type(System.Printing.IndexedProperties.PrintSystemTypeProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintThreadPriorityProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintThreadPriorityProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintThreadPriorityProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Threading.ThreadPriority(System.Printing.IndexedProperties.PrintThreadPriorityProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }

    public sealed partial class PrintTicketProperty : System.Printing.IndexedProperties.PrintProperty
    {
        public PrintTicketProperty(string attributeName) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public PrintTicketProperty(string attributeName, object attributeValue) : base(default(string))
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public override object Value
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }

            set
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        protected sealed override void InternalDispose(bool disposing)
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public static implicit operator System.Printing.PrintTicket(System.Printing.IndexedProperties.PrintTicketProperty attribRef)
        {
            throw new global::System.PlatformNotSupportedException("Velora native printing is not implemented.");
        }
    }
}
