// -----------------------------------------------------------------------
// <copyright file="EscapeBarrier.cs" company="ExMod Team">
// Copyright (c) ExMod Team. All rights reserved.
// Licensed under the CC BY-SA 3.0 license.
// </copyright>
// -----------------------------------------------------------------------

namespace Exiled.API.Features
{
    using System;
    using System.Collections.Generic;

    using Exiled.API.Interfaces;

    using UnityEngine;

    using BaseEscapeBarrier = global::EscapeBarrier;

    /// <summary>
    /// A group of independently controlled barrier arms at the surface exit.
    /// </summary>
    public sealed class EscapeBarrier : IWrapper<BaseEscapeBarrier>, IWorldSpace
    {
        private static readonly Dictionary<BaseEscapeBarrier, EscapeBarrier> Wrappers = new();

        private readonly EscapeBarrierArm[] arms;

        private EscapeBarrier(BaseEscapeBarrier barrier)
        {
            Base = barrier;
            arms = new EscapeBarrierArm[barrier._barriers.Length];
            for (int i = 0; i < arms.Length; i++)
                arms[i] = new EscapeBarrierArm(this, i);

            Wrappers.Add(barrier, this);
            barrier.destroyCancellationToken.Register(() => Wrappers.Remove(barrier));
        }

        /// <summary>
        /// Gets all escape barriers on the map.
        /// </summary>
        public static IReadOnlyCollection<EscapeBarrier> List => Wrappers.Values;

        /// <inheritdoc/>
        public BaseEscapeBarrier Base { get; }

        /// <summary>
        /// Gets the barrier's game object.
        /// </summary>
        public GameObject GameObject => Base.gameObject;

        /// <summary>
        /// Gets the barrier's transform.
        /// </summary>
        public Transform Transform => Base.transform;

        /// <inheritdoc/>
        public Vector3 Position => Transform.position;

        /// <inheritdoc/>
        public Quaternion Rotation => Transform.rotation;

        /// <summary>
        /// Gets or sets the world-space bounds used to detect Class-D personnel and scientists.
        /// Changing these bounds does not change the escape zones.
        /// </summary>
        public Bounds DetectionBounds
        {
            get => Base._worldspaceBounds;
            set => Base._worldspaceBounds = value;
        }

        /// <summary>
        /// Gets the arms in the order used by the game's synchronized bitmask.
        /// </summary>
        public IReadOnlyList<EscapeBarrierArm> Barriers => arms;

        /// <summary>
        /// Gets a value indicating whether all arms are targeting the open position.
        /// </summary>
        public bool IsOpen => Array.TrueForAll(arms, arm => arm.IsOpen);

        /// <summary>
        /// Gets or sets a value indicating whether automatic control is disabled for all arms.
        /// </summary>
        public bool IsLocked
        {
            get => Array.TrueForAll(arms, arm => arm.IsLocked);
            set
            {
                foreach (EscapeBarrierArm arm in arms)
                    arm.IsLocked = value;
            }
        }

        /// <summary>
        /// Gets the wrapper for a base-game escape barrier.
        /// </summary>
        /// <param name="barrier">The base-game barrier.</param>
        /// <returns>The wrapper, or <see langword="null"/> if the barrier does not exist.</returns>
        public static EscapeBarrier Get(BaseEscapeBarrier barrier)
        {
            if (barrier == null)
                return null;

            return Wrappers.TryGetValue(barrier, out EscapeBarrier wrapper) ? wrapper : new EscapeBarrier(barrier);
        }

        /// <summary>
        /// Opens and holds each arm unless its change is denied.
        /// </summary>
        public void Open()
        {
            foreach (EscapeBarrierArm arm in arms)
                arm.Open();
        }

        /// <summary>
        /// Closes and holds each arm unless its change is denied.
        /// </summary>
        public void Close()
        {
            foreach (EscapeBarrierArm arm in arms)
                arm.Close();
        }

        /// <summary>
        /// Returns all arms to automatic control on the next physics update.
        /// </summary>
        public void Reset() => IsLocked = false;

        /// <summary>
        /// Applies the targets computed by the game's civilian and Chaos car checks.
        /// </summary>
        /// <param name="openMask">The arms requested to open.</param>
        /// <param name="civilianDetected">Whether a civilian triggered the barrier.</param>
        internal void UpdateState(byte openMask, bool civilianDetected)
        {
            foreach (EscapeBarrierArm arm in arms)
                arm.UpdateState(openMask, civilianDetected);
        }
    }
}