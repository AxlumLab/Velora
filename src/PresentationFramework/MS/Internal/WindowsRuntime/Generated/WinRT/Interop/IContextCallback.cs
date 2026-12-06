// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;
using WinRT;
using WinRT.Interop;

#pragma warning disable 0169 // warning CS0169: The field '...' is never used
#pragma warning disable 0649 // warning CS0169: Field '...' is never assigned to

namespace WinRT.Interop
{
    internal struct ComCallData
    {
        public int dwDispid;
        public int dwReserved;
        public IntPtr pUserDefined;
    }

    internal unsafe delegate int PFNCONTEXTCALL(ComCallData* data);

    [Guid("000001da-0000-0000-C000-000000000046")]
    internal unsafe interface IContextCallback
    {
        // The pUnk parameter is intentionally excluded here
        // since it is required to always be null.
        void ContextCallback(
            PFNCONTEXTCALL pfnCallback,
            ComCallData* pParam,
            Guid riid,
            int iMethod);
    }
}


namespace ABI.WinRT.Interop
{
    [Guid("000001da-0000-0000-C000-000000000046")]
    internal class IContextCallback : global::WinRT.Interop.IContextCallback
    {
        protected readonly ObjectReference<Vftbl> _obj;

        public IContextCallback(IObjectReference obj) : this(obj.As<Vftbl>())
        {
        }

        public IContextCallback(ObjectReference<Vftbl> obj)
        {
            _obj = obj;
        }

        public IntPtr ThisPtr => _obj.ThisPtr;

        public unsafe void ContextCallback(PFNCONTEXTCALL pfnCallback, ComCallData* pParam, Guid riid, int iMethod)
        {
            Marshal.ThrowExceptionForHR(_obj.Vftbl.ContextCallback_4(ThisPtr, pfnCallback, pParam, ref riid, iMethod,
                IntPtr.Zero));
        }

        public static ObjectReference<Vftbl> FromAbi(IntPtr thisPtr)
        {
            return ObjectReference<Vftbl>.FromAbi(thisPtr);
        }

        public static implicit operator IContextCallback(IObjectReference obj)
        {
            return (obj != null) ? new IContextCallback(obj) : null;
        }

        public static implicit operator IContextCallback(ObjectReference<Vftbl> obj)
        {
            return (obj != null) ? new IContextCallback(obj) : null;
        }

        public ObjectReference<I> AsInterface<I>()
        {
            return _obj.As<I>();
        }

        public A As<A>()
        {
            return _obj.AsType<A>();
        }

        [Guid("000001da-0000-0000-C000-000000000046")]
        internal unsafe struct Vftbl
        {
            public delegate int _ContextCallback(
                IntPtr pThis,
                PFNCONTEXTCALL pfnCallback,
                ComCallData* pData,
                ref Guid riid,
                int iMethod,
                IntPtr pUnk);

            private IUnknownVftbl IUnknownVftbl;
            public _ContextCallback ContextCallback_4;
        }

        private unsafe struct ContextCallData
        {
            public IntPtr delegateHandle;
            public ComCallData* userData;
        }
    }
}