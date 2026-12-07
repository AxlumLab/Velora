// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++


    Abstract:

        Print System exception objects declaration.
--*/
using System.Text;
using System.Collections.ObjectModel;


using MS.Internal.PrintWin32Thunk.Win32ApiThunk;

namespace System.Printing
{
    internal abstract class  PrinterHResult
    {
        public static
        int
        HResultFromWin32(
            int win32ErrorCode
            )
        {
            return (win32ErrorCode <= 0) ?
                       win32ErrorCode :
                       (int)((win32ErrorCode & unchecked((int)0x80000000)) | ((int)Facility.Win32 << 16) | unchecked((int)0x80000000));
        }

        public static
        int
        HResultCode(
            int errorCode
            )
        {
            return ((errorCode) & 0xFFFF);
        }

        public static
        Facility
        HResultFacility(
            int errorCode
            )
        {
            return (Facility)(((errorCode) >> 16) & 0x1fff);
        }

        public enum Error
        {
            PrintSystemGenericError = (int)1801, //ERROR_INVALID_PRINTER_NAME,
            PrintingCancelledGenericError = (int)1223, //ERROR_CANCELLED,
        };

        public enum Facility
        {
            Win32 = 7,
        };
    }

    [System.Serializable]
    public class PrintSystemException : SystemException
    {

        public
        PrintSystemException(
            ) : base(GetMessageFromResource("PrintSystemException.Generic"))
        {
            base.HResult = PrinterHResult.HResultFromWin32((int)PrinterHResult.Error.PrintSystemGenericError);
        }

        public
        PrintSystemException(
            String             message
            ) : base(GetMessageFromResource(PrinterHResult.HResultFromWin32((int)PrinterHResult.Error.PrintSystemGenericError),
                                            message))
        {
            base.HResult = PrinterHResult.HResultFromWin32((int)PrinterHResult.Error.PrintSystemGenericError);
        }

        public
        PrintSystemException(
            String             message,
            Exception          innerException
            ) : base (GetMessageFromResource(PrinterHResult.HResultFromWin32((int)PrinterHResult.Error.PrintSystemGenericError),
                                             message),
                                             innerException)
        {
            base.HResult = PrinterHResult.HResultFromWin32((int)PrinterHResult.Error.PrintSystemGenericError);
        }

#pragma warning disable CS0672 // Member overrides obsolete member
#pragma warning disable SYSLIB0051 // Type or member is obsolete
        public override
        void
        GetObjectData(
            System.Runtime.Serialization.SerializationInfo  info,
            System.Runtime.Serialization.StreamingContext    context
            )
        {
            base.GetObjectData(info, context);
        }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
#pragma warning restore CS0672 // Member overrides obsolete member

        public
        PrintSystemException(
            int        errorCode,
            String     message
            ) : base(GetMessageFromResource(errorCode,message))
        {
            base.HResult = errorCode;
        }

        public
        PrintSystemException(
            int        errorCode,
            String     message,
            String     printerMessage
            ) : base(GetMessageFromResource(errorCode,message) + printerMessage)
        {
            base.HResult = errorCode;
        }

        public
        PrintSystemException(
            int        errorCode,
            String     message,
            Exception  innerException
            ) : base(GetMessageFromResource(errorCode,message),
                     innerException)
        {
            base.HResult = errorCode;
        }

#pragma warning disable SYSLIB0051 // Type or member is obsolete
        protected
        PrintSystemException(
            System.Runtime.Serialization.SerializationInfo  info,
            System.Runtime.Serialization.StreamingContext   context
            ) : base(info, context)
        {
        }
#pragma warning restore SYSLIB0051 // Type or member is obsolete

        private static
        String
        GetMessageFromResource(
            String     resourceKey
            )
        {
            return printResourceManager.GetString(resourceKey,
                                                  System.Threading.Thread.CurrentThread.CurrentUICulture);
        }

        private static
        String
        GetMessageFromResource(
            int        errorCode,
            String     resourceKey
            )
        {
            String exceptionMessage = null;

            String resourceString = printResourceManager.GetString(resourceKey,
                                                                   System.Threading.Thread.CurrentThread.CurrentUICulture);

            if (PrinterHResult.HResultFacility(errorCode) == PrinterHResult.Facility.Win32)
            {
                exceptionMessage = String.Format(System.Threading.Thread.CurrentThread.CurrentUICulture,
                                                 resourceString,
                                                 GetFormattedWin32Error(PrinterHResult.HResultCode(errorCode)));
            }
            else
            {
                exceptionMessage = String.Format(System.Threading.Thread.CurrentThread.CurrentUICulture,
                                                 resourceString,
                                                 errorCode);


            }
            return exceptionMessage;
        }

        private static
        String
        GetFormattedWin32Error(
            int win32Error
            )
        {
            StringBuilder win32ErrorMessage = new StringBuilder(defaultWin32ErrorMessageLength);

            int charCount = NativeMethodsForPrintExceptions.InvokeFormatMessage(FormatMessageFromSystem,
                                                                IntPtr.Zero,
                                                                win32Error,
                                                                0,
                                                                win32ErrorMessage,
                                                                win32ErrorMessage.Capacity,
                                                                IntPtr.Zero);

            if(charCount < 0)
            {
                win32ErrorMessage.Length = 0;
            }
            else
            {
                if(charCount < win32ErrorMessage.Length)
                {
                    win32ErrorMessage.Length = charCount;
                }
            }

            return win32ErrorMessage.ToString();
        }

        static
        PrintSystemException(
            )
        {
            printResourceManager = new System.Resources.ResourceManager("System.Printing",
                                                                        (typeof(PrintSystemException)).Assembly);
        }

        private static System.Resources.ResourceManager     printResourceManager;

        private const int  defaultWin32ErrorMessageLength = 256;

        private const int  FormatMessageFromSystem = unchecked((int)0x00001000);
    };

    [System.Serializable]
    public class PrintQueueException : PrintSystemException
    {
        public
        PrintQueueException(
            ): base("PrintSystemException.PrintQueue.Generic")

        {   this.printerName = null;
        }

        public
        PrintQueueException(
            String             message
            ) : base (message)
        {
            this.printerName = null;
        }

        public
        PrintQueueException(
            String             message,
            Exception          innerException
            ): base(message,
                    innerException)
            {
                this.printerName = null;
            }

        public
        String PrinterName
        {
            get
            {
                return printerName;
            }
        }

#pragma warning disable CS0672 // Member overrides obsolete member
#pragma warning disable SYSLIB0051 // Type or member is obsolete
        public override
        void
        GetObjectData(
            System.Runtime.Serialization.SerializationInfo  info,
            System.Runtime.Serialization.StreamingContext   context
            )
        {
            info?.AddValue("PrinterName", printerName);
            base.GetObjectData(info, context);
        }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
#pragma warning restore CS0672 // Member overrides obsolete member
        public
        PrintQueueException(
            int        errorCode,
            String     message,
            String     printerName
            ) : base(errorCode, message)
        {
            this.printerName = printerName;
            base.HResult     = errorCode;
        }

        public
        PrintQueueException(
            int        errorCode,
            String     message,
            String     printerName,
            String     printerMessage
            ) : base(errorCode, message, printerMessage)
        {
            this.printerName = printerName;
            base.HResult     = errorCode;
        }

        public
        PrintQueueException(
            int                errorCode,
            String             message,
            String             printerName,
            Exception          innerException
            ) : base(errorCode,
                     message,
                     innerException)
        {
            this.printerName = printerName;
            base.HResult     = errorCode;
        }

        protected
        PrintQueueException(
            System.Runtime.Serialization.SerializationInfo  info,
            System.Runtime.Serialization.StreamingContext    context
            ) : base(info, context)
        {
            this.printerName = (String)(info.GetValue("PrinterName", typeof(System.String)));
        }

        private String     printerName;

    };

    [System.Serializable]
    public class PrintServerException : PrintSystemException
    {
        public
        PrintServerException(
            ): base ("PrintSystemException.PrintServer.Generic")

        {
            this.serverName = null;
        }

        public
        PrintServerException(
            String             message
            ): base(message)
        {
            this.serverName = null;
        }

        public
        PrintServerException(
            String             message,
            Exception          innerException
            ): base(message,
                    innerException)
        {
            this.serverName = null;
        }

        public
        String ServerName
        {
            get
            {
                return serverName;
            }
        }

#pragma warning disable CS0672 // Member overrides obsolete member
#pragma warning disable SYSLIB0051 // Type or member is obsolete
        public override
        void
        GetObjectData(
            System.Runtime.Serialization.SerializationInfo  info,
            System.Runtime.Serialization.StreamingContext   context
            )
        {
            info?.AddValue("ServerName", serverName);

            base.GetObjectData(info, context);
        }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
#pragma warning restore CS0672 // Member overrides obsolete member
        public
        PrintServerException(
            int        errorCode,
            String     message,
            String     serverName
            ): base(errorCode, message)
        {
            this.serverName = serverName;
            base.HResult    = errorCode;
        }

        public
        PrintServerException(
            int                errorCode,
            String             message,
            String             serverName,
            Exception          innerException
            ): base(errorCode,
                             message,
                             innerException)
        {
            this.serverName = serverName;
            base.HResult    = errorCode;
        }

        protected
        PrintServerException(
            System.Runtime.Serialization.SerializationInfo  info,
            System.Runtime.Serialization.StreamingContext    context
            ): base(info, context)
        {
            this.serverName = (String)(info.GetValue("ServerName", typeof(String)));
        }

        private String     serverName;

    };

    [System.Serializable]
    public class PrintCommitAttributesException : PrintSystemException
    {

        public
        PrintCommitAttributesException(
            ): base("PrintSystemException.CommitPrintSystemAttributesException")
        {
            committedAttributes = new Collection<String>();
            failedAttributes   = new Collection<String>();
            printObjectName    = null;
        }

        public
        PrintCommitAttributesException(
            String    message
            ): base(message)
        {
            printObjectName    = null;
            committedAttributes = new Collection<String>();
            failedAttributes   = new Collection<String>();
        }

        public
        PrintCommitAttributesException(
            String                 message,
            Exception              innerException
            ): base(message,
                    innerException)
        {
            printObjectName    = null;
            committedAttributes = new Collection<String>();
            failedAttributes   = new Collection<String>();
        }

        public
        String
        PrintObjectName
        {
            get
            {
                return printObjectName;
            }
        }

#pragma warning disable CS0672 // Member overrides obsolete member
#pragma warning disable SYSLIB0051 // Type or member is obsolete
        public override
        void
        GetObjectData(
            System.Runtime.Serialization.SerializationInfo      info,
            System.Runtime.Serialization.StreamingContext       context
            )
        {
            if (info != null)
            {
                info.AddValue("CommittedAttributes", committedAttributes);
                info.AddValue("FailedAttributes",   failedAttributes);
                info.AddValue("ObjectName",         printObjectName);
            }

            base.GetObjectData(info, context);
        }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
#pragma warning restore CS0672 // Member overrides obsolete member
        public
        PrintCommitAttributesException(
            int                 errorCode,
            Collection<String>  attributesSuccessList,
            Collection<String>  attributesFailList
            ): base(errorCode,
                    "PrintSystemException.CommitPrintSystemAttributesException")
        {
            this.committedAttributes = attributesSuccessList;
            this.failedAttributes   = attributesFailList;
            this.printObjectName    = null;
        }

        public
        PrintCommitAttributesException(
            int                 errorCode,
            String              message,
            Collection<String>  attributesSuccessList,
            Collection<String>  attributesFailList,
            String              objectName
            ) : base(errorCode,message)
        {
            this.committedAttributes = attributesSuccessList;
            this.failedAttributes   = attributesFailList;
            this.printObjectName    = null;
        }

        public
        Collection<String> CommittedAttributesCollection
        {
            get
            {
                return committedAttributes;
            }
        }

        public
        Collection<String> FailedAttributesCollection
        {
            get
            {
                return failedAttributes;
            }
        }

        protected
        PrintCommitAttributesException(
            System.Runtime.Serialization.SerializationInfo      info,
            System.Runtime.Serialization.StreamingContext        context
            ): base(info, context)

            {
                committedAttributes = (Collection<String>)(info.GetValue("CommittedAttributes",  committedAttributes.GetType()));
                failedAttributes   = (Collection<String>)(info.GetValue("FailedAttributes",    failedAttributes.GetType()));
                printObjectName    = (String)(info.GetValue("ObjectName",                      printObjectName.GetType()));
            }


        private Collection<String>  committedAttributes;
        private Collection<String>  failedAttributes;
        private String              printObjectName;
    };

    [System.Serializable]
    public class PrintJobException : PrintSystemException
    {
        public
        PrintJobException(
            )
        {
            this.jobId          = 0;
            this.printQueueName = null;
            this.jobContainer   = null;
        }

        public
        PrintJobException(
            String             message
            ): base(message)
        {
            this.jobId          = 0;
            this.printQueueName = null;
            this.jobContainer   = null;
        }

        public
        PrintJobException(
            String             message,
            Exception          innerException
            ) : base(message,
                     innerException)
        {
            this.jobId          = 0;
            this.printQueueName = null;
            this.jobContainer   = null;
        }

        public
        int
        JobId
        {
            get
            {
                return jobId;
            }
        }

        public
        String
        JobName
        {
            get
            {
                return jobContainer;
            }
        }

        public
        String
        PrintQueueName
        {
            get
            {
                return printQueueName;
            }
        }

#pragma warning disable CS0672 // Member overrides obsolete member
#pragma warning disable SYSLIB0051 // Type or member is obsolete
        public override
        void
        GetObjectData(
            System.Runtime.Serialization.SerializationInfo  info,
            System.Runtime.Serialization.StreamingContext    context
            )
        {
            info?.AddValue("JobId", jobId );
            base.GetObjectData(info, context);
        }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
#pragma warning restore CS0672 // Member overrides obsolete member
        public
        PrintJobException(
            int errorCode,
            String message
            ) : base(errorCode, (message))
        {
            this.jobId = 0;
            this.printQueueName = null;
            this.jobContainer = null;
        }

        public
        PrintJobException(
            int              errorCode,
            String           message,
            String           printQueueName,
            String           jobName,
            int              jobId
            ) : base(errorCode, (message))
        {
            this.printQueueName = printQueueName;
            this.jobContainer = jobName;
            this.jobId = jobId;
        }

        public
        PrintJobException(
            int              errorCode,
            String           message,
            String           printQueueName,
            String           jobName,
            int              jobId,
            Exception        innerException
            ) : base(errorCode, (message), innerException)
        {
            this.printQueueName = printQueueName;
            this.jobContainer = jobName;
            this.jobId = jobId;
        }

        public
        PrintJobException(
            int                errorCode,
            String             message,
            Exception          innerException
            ) : base(errorCode, message, innerException)
        {
            this.jobId          = 0;
            this.printQueueName = null;
            this.jobContainer   = null;
        }

        protected
        PrintJobException(
            System.Runtime.Serialization.SerializationInfo  info,
            System.Runtime.Serialization.StreamingContext    context
            ) : base(info, context)
        {
            this.jobId = (int)(info.GetValue("JobId", typeof(int)));
        }

        private int            jobId;
        private String         printQueueName;
        private String jobContainer;
    };

    [System.Serializable]
    public class PrintingCanceledException : PrintJobException
    {
        public
        PrintingCanceledException(
            ) : base(PrinterHResult.HResultFromWin32((int)PrinterHResult.Error.PrintingCancelledGenericError), "PrintSystemException.PrintingCancelled.Generic")
        {
        }

        public
        PrintingCanceledException(
            String message
            ) : base(message)
        {
        }

        public
        PrintingCanceledException(
            String message,
            Exception innerException
            ) : base(message,
                     innerException)
        {
        }

        public
        PrintingCanceledException(
            int errorCode,
            String message
            ) : base(errorCode, message)
        {
        }

        public
        PrintingCanceledException(
            int errorCode,
            String message,
            Exception innerException
            ) : base(errorCode, message, innerException)
        {
        }

        public
        PrintingCanceledException(
            int errorCode,
            String message,
            String printQueueName,
            String jobName,
            int jobId
            ) : base(errorCode, message, printQueueName, jobName, jobId)
        {
        }

        public
        PrintingCanceledException(
            int         errorCode,
            String      message,
            String      printQueueName,
            String      jobName,
            int         jobId,
            Exception   innerException

            ) : base(errorCode, message, printQueueName, jobName, jobId, innerException)
        {
        }

        protected
        PrintingCanceledException(
            System.Runtime.Serialization.SerializationInfo  info,
            System.Runtime.Serialization.StreamingContext   context
            ) : base(info, context)
        {
        }
    };

    [System.Serializable]
    public class PrintingNotSupportedException : PrintSystemException
    {
        public PrintingNotSupportedException()
        {
        }

        public PrintingNotSupportedException(String message) : base("PrintSystemException.Generic")
        {
        }

        public PrintingNotSupportedException(string message, Exception innerException)
            : base("PrintSystemException.Generic", innerException)
        {
        }

#pragma warning disable SYSLIB0051 // Type or member is obsolete
        protected PrintingNotSupportedException(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context
            )
            : base(info, context)
        {
        }
#pragma warning restore SYSLIB0051 // Type or member is obsolete

#pragma warning disable CS0672 // Member overrides obsolete member
#pragma warning disable SYSLIB0051 // Type or member is obsolete
        public override void GetObjectData(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context
            )
        {
            base.GetObjectData(info, context);
        }
#pragma warning restore SYSLIB0051 // Type or member is obsolete
#pragma warning restore CS0672 // Member overrides obsolete member
    };
}
