// -----------------------------------------------------------------------
// <copyright file="EscapeBarrierArm.cs" company="ExMod Team">
// Copyright (c) ExMod Team. All rights reserved.
// Licensed under the CC BY-SA 3.0 license.
// </copyright>
// -----------------------------------------------------------------------

namespace Exiled.API.Features
{
    using System;

    using Exiled.API.Enums;
    using Exiled.API.Interfaces;

    using UnityEngine;

    /// <summary>
    /// A single arm of an <see cref="EscapeBarrier"/>.
    /// </summary>
    public sealed class EscapeBarrierArm : IPosition
    {
        private readonly int mask;
        private EscapeBarrierChangeReason? deniedReason;
        private bool changing;

        /// <summary>
        /// Initializes a new instance of the <see cref="EscapeBarrierArm"/> class.
        /// </summary>
        /// <param name="barrier">The owning barrier.</param>
        /// <param name="index">The index of this arm in the barrier.</param>
        internal EscapeBarrierArm(EscapeBarrier barrier, int index)
        {
            Barrier = barrier;
            Index = index;
            mask = 1 << index;
        }

        /// <summary>
        /// Gets the barrier that controls this arm.
        /// </summary>
        public EscapeBarrier Barrier { get; }

        /// <summary>
        /// Gets the zero-based index of this arm in <see cref="EscapeBarrier.Barriers"/>.
        /// </summary>
        public int Index { get; }

        /// <inheritdoc/>
        public Vector3 Position => Barrier.Base._barriers[Index]._targetTransform.position;

        /// <summary>
        /// Gets a value indicating whether the arm is targeting the open position.
        /// The arm may still be moving.
        /// </summary>
        public bool IsOpen => (Barrier.Base._barrierOpenBitmask & mask) != 0;

        /// <summary>
        /// Gets or sets a value indicating whether the arm ignores automatic changes.
        /// Unlocking also clears a previously denied automatic request.
        /// </summary>
        public bool IsLocked
        {
            get;
            set
            {
                field = value;
                deniedReason = null;
            }
        }

        /// <summary>
        /// Gets or sets the callback that checks whether a target change is allowed.
        /// </summary>
        internal static Func<EscapeBarrierArm, bool, EscapeBarrierChangeReason, bool> Changing { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked after the synchronized target changes.
        /// </summary>
        internal static Action<EscapeBarrierArm, bool, EscapeBarrierChangeReason> Changed { get; set; }

        /// <summary>
        /// Opens the arm and holds it open until <see cref="Reset"/> or another manual change.
        /// </summary>
        public void Open() => SetState(true, EscapeBarrierChangeReason.Plugin);

        /// <summary>
        /// Closes the arm and holds it closed until <see cref="Reset"/> or another manual change.
        /// </summary>
        public void Close() => SetState(false, EscapeBarrierChangeReason.Plugin);

        /// <summary>
        /// Returns the arm to automatic control on the next physics update.
        /// </summary>
        public void Reset() => IsLocked = false;

        /// <summary>
        /// Processes an automatic request once per uninterrupted cause.
        /// </summary>
        /// <param name="openMask">The arms the game wants to open.</param>
        /// <param name="civilianDetected">Whether a civilian triggered the barrier.</param>
        internal void UpdateState(byte openMask, bool civilianDetected)
        {
            if (IsLocked)
                return;

            bool open = (openMask & mask) != 0;
            EscapeBarrierChangeReason reason = !open
                ? EscapeBarrierChangeReason.AutomaticClose
                : civilianDetected ? EscapeBarrierChangeReason.Civilian : EscapeBarrierChangeReason.ChaosCar;

            // The game recomputes the same request every physics tick, even after a denial.
            if (deniedReason == reason)
                return;

            deniedReason = null;
            SetState(open, reason);
        }

        private void SetState(bool open, EscapeBarrierChangeReason reason)
        {
            if (changing)
                return;

            bool manual = reason == EscapeBarrierChangeReason.Plugin;
            if (open == IsOpen)
            {
                if (manual)
                    IsLocked = true;

                return;
            }

            changing = true;
            try
            {
                if (Changing?.Invoke(this, open, reason) == false)
                {
                    if (!manual)
                        deniedReason = reason;

                    return;
                }

                if (!manual && IsLocked)
                    return;

                if (manual)
                    IsLocked = true;

                // A handler may have changed another arm. Read the current mask after the callback.
                int current = Barrier.Base._barrierOpenBitmask;
                Barrier.Base.Network_barrierOpenBitmask = (byte)(open ? current | mask : current & ~mask);
                Changed?.Invoke(this, open, reason);
            }
            finally
            {
                changing = false;
            }
        }
    }
}