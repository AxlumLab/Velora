// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;

namespace MS.Internal.Documents.NativeDialogs
{
    internal delegate void MethodInvoker();
    internal static class NativeWindow
    {
        internal static IWin32Window FromHandle(IntPtr handle) => throw new PlatformNotSupportedException("Velora document dialog owner is not implemented.");
    }
    internal sealed class SaveFileDialog : Form
    {
        public string FileName { get => throw new PlatformNotSupportedException(); set => throw new PlatformNotSupportedException(); }
        public string Filter { get => throw new PlatformNotSupportedException(); set => throw new PlatformNotSupportedException(); }
        public string DefaultExt { get => throw new PlatformNotSupportedException(); set => throw new PlatformNotSupportedException(); }
    }
    internal enum DialogResult { None, OK, Cancel, Abort, Retry, Ignore, Yes, No }

    internal interface IWin32Window { IntPtr Handle { get; } }

    internal class Form : IDisposable
    {
        public virtual DialogResult ShowDialog() => throw Unavailable();
        public virtual DialogResult ShowDialog(IWin32Window owner) => throw Unavailable();
        public virtual DialogResult ShowDialog(Form owner) => throw Unavailable();
        public void Show() => throw Unavailable();
        public void Close() => throw Unavailable();
        public void Hide() => throw Unavailable();
        public void Activate() => throw Unavailable();
        public void Refresh() => throw Unavailable();
        public bool Visible { get => throw Unavailable(); set => throw Unavailable(); }
        public DialogResult DialogResult { get => throw Unavailable(); set => throw Unavailable(); }
        public string Text { get => throw Unavailable(); set => throw Unavailable(); }
        public bool InvokeRequired => throw Unavailable();
        public object Invoke(Delegate method) => throw Unavailable();
        public void Dispose() { }
        private static PlatformNotSupportedException Unavailable() =>
            new PlatformNotSupportedException("Velora native document dialogs are not implemented.");
    }
}
