// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//
// Description: A trace logging manager for collecting debug information. 
//              See doc comments below for more details. 
//
//              The underlying logging infrastructure does the right thing with
//              respect to user opt-in for CEIP. 
//

using MS.Internal;
using System.Diagnostics.Tracing;

namespace System.Windows.Documents.Tracing
{
    internal class SpellerCOMActionTraceLogger : IDisposable
    {
        private static readonly string SpellerCOMLatencyMeasurement = nameof(SpellerCOMLatencyMeasurement);

        public enum Actions : int
        {
            SpellCheckerCreation,
            RegisterUserDictionary,
            UnregisterUserDictionary,
            ComprehensiveCheck
        }

        private static readonly Dictionary<Actions, long> _timeLimits100Ns = new Dictionary<Actions, long>
        {
            {Actions.SpellCheckerCreation,      250  * 10000 }, // 250  ms
            {Actions.ComprehensiveCheck,        50   * 10000 }, // 50   ms
            {Actions.RegisterUserDictionary,    1000 * 10000 }, // 1000 ms
            {Actions.UnregisterUserDictionary,  1000 * 10000 }  // 1000 ms
        };

        private class InstanceInfo
        {
            public Guid Id { get; set; }
            public Dictionary<Actions, long> CumulativeCallTime100Ns { get; set; }
            public Dictionary<Actions, long> NumCallsMeasured { get; set; }
        }

        private static WeakDictionary<WinRTSpellerInterop, InstanceInfo> _instanceInfos
            = new WeakDictionary<WinRTSpellerInterop, InstanceInfo>();

        private static readonly object _lockObject = new object();

        private Actions _action;

        private long _beginTicks;

        private InstanceInfo _instanceInfo;

        public SpellerCOMActionTraceLogger(WinRTSpellerInterop caller, Actions action)
        {
            _action = action;

            InstanceInfo instanceInfo = null;

            lock (_lockObject)
            {
                if (!_instanceInfos.TryGetValue(caller, out instanceInfo))
                {
                    instanceInfo = new InstanceInfo
                    {
                        Id = Guid.NewGuid(),
                        CumulativeCallTime100Ns = new Dictionary<Actions, long>(),
                        NumCallsMeasured = new Dictionary<Actions, long>()
                    };

                    foreach (Actions a in Enum.GetValues<Actions>())
                    {
                        instanceInfo.CumulativeCallTime100Ns.Add(a, 0);
                        instanceInfo.NumCallsMeasured.Add(a, 0);
                    }

                    _instanceInfos.Add(caller, instanceInfo);
                }
            }

            _instanceInfo = instanceInfo;
            _beginTicks = DateTime.Now.Ticks;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1031:DoNotCatchGeneralExceptionTypes")]
        private void UpdateRunningAverageAndLogDebugInfo(long endTicks)
        {
            try
            {
                long ticks = (endTicks - _beginTicks);

                lock (_lockObject)
                {
                    _instanceInfo.NumCallsMeasured[_action]++;
                    _instanceInfo.CumulativeCallTime100Ns[_action] += ticks;
                }

                long runningAverage =
                    (long)Math.Floor(1.0d * _instanceInfo.CumulativeCallTime100Ns[_action] / _instanceInfo.NumCallsMeasured[_action]);


                // Always log dictionary register/unregister events
                // Log SpellChecker creation and ComprehensiveCheck if 
                // runningAverage > _timeout100Ns
                bool alwaysLog =
                    (_action == Actions.RegisterUserDictionary) ||
                    (_action == Actions.UnregisterUserDictionary);

                if (alwaysLog || (ticks > _timeLimits100Ns[_action]) || (runningAverage > 2 * _timeLimits100Ns[_action]))
                {
                    var logger = MS.Internal.Telemetry.PresentationFramework.TraceLoggingProvider.GetProvider();
                    var eventSourceOptions = MS.Internal.Telemetry.PresentationFramework.TelemetryEventSource.MeasuresOptions();

                    // Convert 100 ns units to ms
                    // 1 * 100 ns = (1 * 100 / 1000000) ms = (1/10000) ms
                    var traceData = new SpellerCOMTimingData
                    {
                        TextBoxBaseIdentifier = _instanceInfo.Id.ToString(),
                        SpellerCOMAction = _action.ToString(),
                        CallTimeForCOMCallMs = (long)Math.Floor(ticks * 1.0d / 10000),
                        RunningAverageCallTimeForCOMCallsMs = (long)Math.Floor(runningAverage * 1.0d / 10000)
                    };

                    logger?.Write<SpellerCOMTimingData>(SpellerCOMLatencyMeasurement, eventSourceOptions, traceData);
                }
            }
            catch
            {
                // Catch all exceptions - do not propagate any to the caller
            }
        }


        private bool _disposed = false; // To detect redundant calls

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    UpdateRunningAverageAndLogDebugInfo(endTicks: DateTime.Now.Ticks);
                }

                _disposed = true;
            }
        }

        public void Dispose()
        {
            Dispose(true);
        }


        [EventData]
        private struct SpellerCOMTimingData
        {
            public string TextBoxBaseIdentifier { get; set; }

            public string SpellerCOMAction { get; set; }

            public long CallTimeForCOMCallMs { get; set; }

            public long RunningAverageCallTimeForCOMCallsMs { get; set; }
        }
    }
}
