using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;

namespace System.Printing
{
    internal sealed class PrintSystemDispatcherObject : System.Windows.Threading.DispatcherObject { public void VerifyThreadLocality() => VerifyAccess(); }
}
namespace MS.Internal.PrintWin32Thunk
{
    internal sealed class SafeMemoryHandle : SafeHandle
    {
        private SafeMemoryHandle() : base(IntPtr.Zero, true) { }
        public static SafeMemoryHandle Null => new SafeMemoryHandle();
        public static SafeMemoryHandle Wrap(IntPtr pointer) => throw new PlatformNotSupportedException("Velora native printing memory is not implemented.");
        public void CopyFromArray(byte[] buffer, int offset, int count) => throw new PlatformNotSupportedException("Velora native printing memory is not implemented.");
        public void CopyToArray(byte[] buffer, int offset, int count) => throw new PlatformNotSupportedException("Velora native printing memory is not implemented.");
        public override bool IsInvalid => handle == IntPtr.Zero;
        public static SafeMemoryHandle Create(int length) => throw new PlatformNotSupportedException("Velora native printing memory is not implemented.");
        protected override bool ReleaseHandle() => true;
    }
}

namespace MS.Internal.Printing
{
    internal static class VeloraNativePrinting
    {
        internal static uint GetRasterizationDpi(System.Printing.ILegacyDevice deviceContext) =>
            throw new PlatformNotSupportedException("Velora printer device capabilities are not implemented.");
    }
}
