// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.


using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;

namespace System.Windows.Input.Manipulations
{
    public class ManipulationProcessor2D : ManipulationSequence.ISettings
    {
        #region Statics

        // a coefficient that defines the curve of the dampening factor
        private const double singleManipulatorTorqueFactor = 4.0;

        internal const long TimestampTicksPerMillisecond = 10000;

        #endregion


        #region Private Fields

        // minimum distance from origin for manipulator to contribute to calculations
        private float minimumScaleRotateRadius = 20f;
        // the manipulations that are supported
        private Manipulations2D supportedManipulations;
        // pivot information
        private ManipulationPivot2D pivot;

        private ManipulationSequence currentManipulation;

        #endregion


        #region Constructors

        public ManipulationProcessor2D(Manipulations2D supportedManipulations)
            : this(supportedManipulations, null)
        {
        }

        public ManipulationProcessor2D(
            Manipulations2D supportedManipulations,
            ManipulationPivot2D pivot)
        {
            supportedManipulations.CheckValue("supportedManipulations");
            this.supportedManipulations = supportedManipulations;
            this.pivot = pivot;
        }

        #endregion


        #region Public Properties


        public float MinimumScaleRotateRadius
        {
            get { return this.minimumScaleRotateRadius; }
            set
            {
                Validations.CheckFiniteNonNegative(value, "MinimumScaleRotateRadius");
                this.minimumScaleRotateRadius = value;
            }
        }

        public ManipulationPivot2D Pivot
        {
            get
            {
                return this.pivot;
            }
            set
            {
                this.pivot = value;
            }
        }

        public Manipulations2D SupportedManipulations
        {
            get
            {
                return this.supportedManipulations;
            }
            set
            {
                value.CheckValue("SupportedManipulations");
                this.supportedManipulations = value;
            }
        }

        #endregion


        #region Public Events

        public event EventHandler<Manipulation2DStartedEventArgs> Started;

        public event EventHandler<Manipulation2DDeltaEventArgs> Delta;

        public event EventHandler<Manipulation2DCompletedEventArgs> Completed;

        #endregion


        #region Public Methods

        public void ProcessManipulators(Int64 timestamp, IEnumerable<Manipulator2D> manipulators)
        {
            ManipulationSequence manipulation = this.currentManipulation;
            if (manipulation == null)
            {
                manipulation = new ManipulationSequence();
                manipulation.Started += OnManipulationStarted;
            }

            manipulation.ProcessManipulators(
                timestamp,
                manipulators,
                this);
        }

        public void CompleteManipulation(Int64 timestamp)
        {
            this.currentManipulation?.CompleteManipulation(timestamp);
            this.currentManipulation = null;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1062:Validate arguments of public methods", MessageId = "0", Justification="The parameter gets verified."),
        EditorBrowsable(EditorBrowsableState.Never)]
        public void SetParameters(ManipulationParameters2D parameters)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            parameters.Set(this);
        }

        #endregion Public Methods


        #region Private Methods
        private void OnManipulationStarted(object sender, Manipulation2DStartedEventArgs args)
        {
            // A new manipulation has begun, so make it the current one.
            Debug.Assert(sender != null);
            Debug.Assert(this.currentManipulation == null, "Manipulation was already in progress");
            this.currentManipulation = (ManipulationSequence)sender;

            // We need to register for the Delta and Completed events on the manipulation,
            // since we've deferred doing so until this point.
            this.currentManipulation.Delta += OnManipulationDelta;
            this.currentManipulation.Completed += OnManipulationCompleted;

            // Fire the Started event on the manipulation processor.
            if (Started != null)
            {
                Started(this, args);
            }
        }

        private void OnManipulationDelta(object sender, Manipulation2DDeltaEventArgs args)
        {
            Debug.Assert(object.ReferenceEquals(sender, this.currentManipulation));
            if (Delta != null)
            {
                Delta(this, args);
            }
        }

        private void OnManipulationCompleted(object sender, Manipulation2DCompletedEventArgs args)
        {
            Debug.Assert(object.ReferenceEquals(sender, this.currentManipulation));

            // We're done with the current manipulation.
            this.currentManipulation.Started -= OnManipulationStarted;
            this.currentManipulation.Delta -= OnManipulationDelta;
            this.currentManipulation.Completed -= OnManipulationCompleted;
            this.currentManipulation = null;

            // Fire the Completed event on the manipulation processor.
            if (Completed != null)
            {
                Completed(this, args);
            }
        }
        #endregion Private Methods
    }
}
