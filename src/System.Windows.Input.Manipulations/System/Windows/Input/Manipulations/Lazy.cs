// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics;

namespace System.Windows.Input.Manipulations
{
    internal class Lazy<T>
    {
        private Func<T> getValue;
        private T value;
        private bool gotValue;

        public Lazy(Func<T> getValue)
        {
            Debug.Assert(getValue != null);
            this.getValue = getValue;
            this.gotValue = false;
        }

        public Lazy(T value)
        {
            this.value = value;
            this.gotValue = true;
        }

        public T Value
        {
            get
            {
                if (!this.gotValue)
                {
                    this.value = getValue();
                    this.getValue = null; // no reason to hold on to reference
                    this.gotValue = true;
                }
                return this.value;
            }
        }
    }
}