// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: See <summary> for RetryHelper class below.
//

using MS.Internal;

namespace System.Windows.Documents.MsSpellCheckLib
{
    internal static class RetryHelper
    {

        internal delegate bool RetryPreamble();
        internal delegate bool RetryActionPreamble(out Action action);
        internal delegate bool RetryFunctionPreamble<TResult>(out Func<TResult> func);


        internal static bool TryCallAction(
            Action action, 
            RetryActionPreamble preamble, 
            List<Type> ignoredExceptions,
            int retries = 3, 
            bool throwOnFailure = false)
        {
            ValidateExceptionTypeList(ignoredExceptions);

            int retryCount = retries;
            bool success = false;

            bool retryPreambleSucceeded = true;
            do
            {
                try
                {
                    action?.Invoke();
                    success = true;
                    break;
                }
                catch (Exception e) when (MatchException(e, ignoredExceptions))
                {
                    // do nothing here
                    // the exception filter does it all
                }

                retryCount--;
                if (retryCount > 0)
                {
                    retryPreambleSucceeded = preamble(out action);
                }
            }
            while ((retryCount > 0) && retryPreambleSucceeded);

            if (!success && throwOnFailure)
            {
                throw new RetriesExhaustedException();
            }

            return success;
        }

        internal static bool TryCallAction(
            Action action,
            RetryPreamble preamble,
            List<Type> ignoredExceptions,
            int retries = 3,
            bool throwOnFailure = false)
        {
            ValidateExceptionTypeList(ignoredExceptions);

            int retryCount = retries;
            bool success = false;

            bool retryPreambleSucceeded = true;
            do
            {
                try
                {
                    action?.Invoke();
                    success = true;
                    break;
                }
                catch (Exception e) when (MatchException(e, ignoredExceptions))
                {
                    // do nothing here
                    // the exception filter does it all
                }

                retryCount--;
                if (retryCount > 0)
                {
                    retryPreambleSucceeded = preamble();
                }
            }
            while ((retryCount > 0) && retryPreambleSucceeded);

            if (!success && throwOnFailure)
            {
                throw new RetriesExhaustedException();
            }

            return success;
        }


        internal static bool TryExecuteFunction<TResult>(
            Func<TResult> func, 
            out TResult result, 
            RetryFunctionPreamble<TResult> preamble, 
            List<Type> ignoredExceptions, 
            int retries = 3, 
            bool throwOnFailure = false)
        {
            ValidateExceptionTypeList(ignoredExceptions);

            result = default(TResult);
            
            int retryCount = retries;
            bool success = false;


            bool retryPreambleSucceeded = true;
            do
            {
                try
                {
                    if (func != null)
                    {
                        result = func.Invoke();
                    }
                    
                    success = true;
                    break;
                }
                catch (Exception e) when (MatchException(e, ignoredExceptions))
                {
                }

                retryCount--;
                if (retryCount > 0)
                {
                    retryPreambleSucceeded = preamble(out func); 
                }
            }
            while ((retryCount > 0) && retryPreambleSucceeded);

            if (!success && throwOnFailure)
            {
                throw new RetriesExhaustedException();
            }

            return success;
        }

        internal static bool TryExecuteFunction<TResult>(
            Func<TResult> func,
            out TResult result,
            RetryPreamble preamble,
            List<Type> ignoredExceptions,
            int retries = 3,
            bool throwOnFailure = false)
        {
            ValidateExceptionTypeList(ignoredExceptions);

            result = default(TResult);

            int retryCount = retries;
            bool success = false;


            bool retryPreambleSucceeded = true;
            do
            {
                try
                {
                    if (func != null)
                    {
                        result = func.Invoke();
                    }

                    success = true;
                    break;
                }
                catch (Exception e) when (MatchException(e, ignoredExceptions))
                {
                }

                retryCount--;
                if (retryCount > 0)
                {
                    retryPreambleSucceeded = preamble();
                }
            }
            while ((retryCount > 0) && retryPreambleSucceeded);

            if (!success && throwOnFailure)
            {
                throw new RetriesExhaustedException();
            }

            return success;
        }


        private static bool MatchException(Exception exception, List<Type> exceptions)
        {
            ArgumentNullException.ThrowIfNull(exception);
            ArgumentNullException.ThrowIfNull(exceptions);

            Type exceptionType = exception.GetType();

            Type match = exceptions.Find((e) => e.IsAssignableFrom(exceptionType));
            return (match != null);
        }

        private static void ValidateExceptionTypeList(List<Type> exceptions)
        {
            ArgumentNullException.ThrowIfNull(exceptions);

            Invariant.Assert(exceptions.TrueForAll((t) => typeof(Exception).IsAssignableFrom(t)));
        }

    }

    internal class RetriesExhaustedException : Exception
    {
        internal RetriesExhaustedException() : base() { }
        internal RetriesExhaustedException(string message) : base(message) { }
        internal RetriesExhaustedException(string message, Exception innerException) : base(message, innerException) { }
    }
}