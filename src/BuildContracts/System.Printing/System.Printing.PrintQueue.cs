using System;
namespace System.Printing
{
    public class PrintQueue
    {
        internal ILegacyDevice GetLegacyDevice() => throw new PlatformNotSupportedException();
        public PrintCapabilities GetPrintCapabilities(PrintTicket ticket) => throw new PlatformNotSupportedException();
        public PrintTicket UserPrintTicket => throw new PlatformNotSupportedException();
        public string FullName => throw new PlatformNotSupportedException();
        public int ClientPrintSchemaVersion => throw new PlatformNotSupportedException();
        public PrintJobSettings CurrentJobSettings => throw new PlatformNotSupportedException();
        public ValidationResult MergeAndValidatePrintTicket(PrintTicket ticket, PrintTicket delta) => throw new PlatformNotSupportedException();
        internal static uint GetDpiX(IntPtr dc) => throw new PlatformNotSupportedException();
        internal static uint GetDpiY(IntPtr dc) => throw new PlatformNotSupportedException();
    }
    public class PrintJobSettings { public string Description => throw new PlatformNotSupportedException(); }
}
