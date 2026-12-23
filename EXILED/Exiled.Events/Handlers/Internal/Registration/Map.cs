// -----------------------------------------------------------------------
// <copyright file="Map.cs" company="ExMod Team">
// Copyright (c) ExMod Team. All rights reserved.
// Licensed under the CC BY-SA 3.0 license.
// </copyright>
// -----------------------------------------------------------------------

namespace Exiled.Events.Handlers.Internal.Registration
{
    using Exiled.API.Enums;
    using Exiled.API.Features;
    using Exiled.Events.EventArgs.Map;

    using LabApi.Events.Handlers;

    /// <summary>
    /// Registers the <see cref="Handlers.Map"/> methods that are fed by LabAPI events and game delegates.
    /// </summary>
    internal static class Map
    {
        /// <summary>
        /// Subscribes the map handlers.
        /// </summary>
        public static void Register()
        {
            EscapeBarrierArm.Changing = OnChangingEscapeBarrier;
            EscapeBarrierArm.Changed = OnChangedEscapeBarrier;

            ServerEvents.ProjectileExploding += Handlers.Map.OnSpawningGrenadeEffect;
            ServerEvents.GeneratorActivating += Handlers.Map.OnGeneratorActivating;
            ServerEvents.LczDecontaminationAnnounced += Handlers.Map.OnAnnouncingDecontamination;
            ServerEvents.LczDecontaminationStarting += Handlers.Map.OnDecontaminating;
            ServerEvents.ElevatorSequenceChanged += Handlers.Map.OnElevatorSequencesUpdated;
        }

        /// <summary>
        /// Unsubscribes the map handlers.
        /// </summary>
        public static void Unregister()
        {
            EscapeBarrierArm.Changing = null;
            EscapeBarrierArm.Changed = null;

            ServerEvents.ProjectileExploding -= Handlers.Map.OnSpawningGrenadeEffect;
            ServerEvents.GeneratorActivating -= Handlers.Map.OnGeneratorActivating;
            ServerEvents.LczDecontaminationAnnounced -= Handlers.Map.OnAnnouncingDecontamination;
            ServerEvents.LczDecontaminationStarting -= Handlers.Map.OnDecontaminating;
            ServerEvents.ElevatorSequenceChanged -= Handlers.Map.OnElevatorSequencesUpdated;
        }

        private static bool OnChangingEscapeBarrier(EscapeBarrierArm arm, bool isOpening, EscapeBarrierChangeReason reason)
        {
            if (!Handlers.Map.ChangingEscapeBarrier.Patched)
                return true;

            ChangingEscapeBarrierEventArgs ev = new(arm, isOpening, reason);
            Handlers.Map.OnChangingEscapeBarrier(ev);
            return ev.IsAllowed && ev.IsOpening == isOpening;
        }

        private static void OnChangedEscapeBarrier(EscapeBarrierArm arm, bool isOpening, EscapeBarrierChangeReason reason)
        {
            if (Handlers.Map.ChangedEscapeBarrier.Patched)
                Handlers.Map.OnChangedEscapeBarrier(new ChangedEscapeBarrierEventArgs(arm, isOpening, reason));
        }
    }
}