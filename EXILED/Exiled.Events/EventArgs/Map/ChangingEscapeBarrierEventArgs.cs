// -----------------------------------------------------------------------
// <copyright file="ChangingEscapeBarrierEventArgs.cs" company="ExMod Team">
// Copyright (c) ExMod Team. All rights reserved.
// Licensed under the CC BY-SA 3.0 license.
// </copyright>
// -----------------------------------------------------------------------

namespace Exiled.Events.EventArgs.Map
{
    using Exiled.API.Enums;
    using Exiled.API.Features;
    using Exiled.Events.EventArgs.Interfaces;

    /// <summary>
    /// Contains information about a requested change to one escape barrier arm.
    /// </summary>
    public class ChangingEscapeBarrierEventArgs : IDeniableEvent
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ChangingEscapeBarrierEventArgs"/> class.
        /// </summary>
        /// <param name="arm"><inheritdoc cref="Arm"/></param>
        /// <param name="isOpening"><inheritdoc cref="IsOpening"/></param>
        /// <param name="reason"><inheritdoc cref="Reason"/></param>
        /// <param name="isAllowed"><inheritdoc cref="IsAllowed"/></param>
        public ChangingEscapeBarrierEventArgs(EscapeBarrierArm arm, bool isOpening, EscapeBarrierChangeReason reason, bool isAllowed = true)
        {
            Arm = arm;
            IsOpening = isOpening;
            Reason = reason;
            IsAllowed = isAllowed;
        }

        /// <summary>
        /// Gets the barrier that owns the arm.
        /// </summary>
        public API.Features.EscapeBarrier Barrier => Arm.Barrier;

        /// <summary>
        /// Gets the arm whose target is about to change.
        /// </summary>
        public EscapeBarrierArm Arm { get; }

        /// <summary>
        /// Gets or sets a value indicating whether the arm should open. Selecting its current target prevents the change.
        /// </summary>
        public bool IsOpening { get; set; }

        /// <summary>
        /// Gets the reason for the request.
        /// </summary>
        public EscapeBarrierChangeReason Reason { get; }

        /// <summary>
        /// Gets or sets a value indicating whether the change is allowed.
        /// A denied automatic request is suppressed until its cause changes or the arm is reset.
        /// </summary>
        public bool IsAllowed { get; set; }
    }
}