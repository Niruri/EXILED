// -----------------------------------------------------------------------
// <copyright file="ChangingEscapeBarrier.cs" company="ExMod Team">
// Copyright (c) ExMod Team. All rights reserved.
// Licensed under the CC BY-SA 3.0 license.
// </copyright>
// -----------------------------------------------------------------------

namespace Exiled.Events.Patches.Events.Map
{
    using System.Collections.Generic;
    using System.Reflection.Emit;

    using Exiled.API.Enums;
    using Exiled.API.Features;
    using Exiled.API.Features.Pools;
    using Exiled.Events.Attributes;
    using Exiled.Events.EventArgs.Map;

    using HarmonyLib;

    using static HarmonyLib.AccessTools;

    using BaseEscapeBarrier = global::EscapeBarrier;

    /// <summary>
    /// Patches the <see cref="BaseEscapeBarrier.Network_barrierOpenBitmask"/> setter.
    /// Adds the <see cref="Handlers.Map.ChangingEscapeBarrier"/> and <see cref="Handlers.Map.ChangedEscapeBarrier"/> events.
    /// </summary>
    [EventPatch(typeof(Handlers.Map), nameof(Handlers.Map.ChangingEscapeBarrier))]
    [EventPatch(typeof(Handlers.Map), nameof(Handlers.Map.ChangedEscapeBarrier))]
    [HarmonyPatch(typeof(BaseEscapeBarrier), nameof(BaseEscapeBarrier.Network_barrierOpenBitmask), MethodType.Setter)]
    internal static class ChangingEscapeBarrier
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            List<CodeInstruction> newInstructions = ListPool<CodeInstruction>.Pool.Get(instructions);

            LocalBuilder barrier = generator.DeclareLocal(typeof(EscapeBarrier));
            LocalBuilder changed = generator.DeclareLocal(typeof(byte));
            Label returnLabel = generator.DefineLabel();

            newInstructions.InsertRange(0, new[]
            {
                // EscapeBarrier barrier = EscapeBarrier.Get(this);
                new CodeInstruction(OpCodes.Ldarg_0),
                new(OpCodes.Call, Method(typeof(EscapeBarrier), nameof(EscapeBarrier.Get), new[] { typeof(BaseEscapeBarrier) })),
                new(OpCodes.Dup),
                new(OpCodes.Stloc_S, barrier.LocalIndex),

                // byte changed = CallChangingEvent(barrier, ref value);
                new(OpCodes.Ldarga_S, (byte)1),
                new(OpCodes.Call, Method(typeof(ChangingEscapeBarrier), nameof(CallChangingEvent))),
                new(OpCodes.Dup),
                new(OpCodes.Stloc_S, changed.LocalIndex),

                // if (changed == 0)
                //     return;
                new(OpCodes.Brfalse_S, returnLabel),
            });

            int index = newInstructions.FindLastIndex(i => i.opcode == OpCodes.Ret);
            newInstructions[index].labels.Add(returnLabel);

            newInstructions.InsertRange(index, new[]
            {
                // CallChangedEvent(barrier, changed);
                new CodeInstruction(OpCodes.Ldloc_S, barrier.LocalIndex),
                new(OpCodes.Ldloc_S, changed.LocalIndex),
                new(OpCodes.Call, Method(typeof(ChangingEscapeBarrier), nameof(CallChangedEvent))),
            });

            for (int z = 0; z < newInstructions.Count; z++)
                yield return newInstructions[z];

            ListPool<CodeInstruction>.Pool.Return(newInstructions);
        }

        private static byte CallChangingEvent(EscapeBarrier barrier, ref byte value)
        {
            int requested = barrier.Base._barrierOpenBitmask ^ value;
            byte changed = 0;

            for (int i = 0; i < barrier.Barriers.Count; i++)
            {
                EscapeBarrierArm arm = barrier.Barriers[i];
                if ((requested & arm.Mask) == 0 || arm.IsChanging)
                    continue;

                // A previous arm's handler may already have moved or locked this one.
                bool automatic = arm.Reason != EscapeBarrierChangeReason.Plugin;
                bool open = (value & arm.Mask) != 0;
                if (open == arm.IsOpen || (automatic && arm.IsLocked))
                    continue;

                arm.IsChanging = true;
                ChangingEscapeBarrierEventArgs ev = new(arm, open, arm.Reason);
                Handlers.Map.OnChangingEscapeBarrier(ev);

                if (!ev.IsAllowed || ev.IsOpening != open || (automatic && arm.IsLocked))
                {
                    if (automatic)
                        arm.DeniedReason = arm.Reason;

                    arm.IsChanging = false;
                    continue;
                }

                changed |= (byte)arm.Mask;
            }

            // Preserve changes a handler made to other arms during the event.
            value = (byte)(barrier.Base._barrierOpenBitmask ^ changed);
            return changed;
        }

        private static void CallChangedEvent(EscapeBarrier barrier, byte changed)
        {
            for (int i = 0; i < barrier.Barriers.Count; i++)
            {
                EscapeBarrierArm arm = barrier.Barriers[i];
                if ((changed & arm.Mask) == 0)
                    continue;

                Handlers.Map.OnChangedEscapeBarrier(new ChangedEscapeBarrierEventArgs(arm, arm.IsOpen, arm.Reason));
                arm.IsChanging = false;
            }
        }
    }
}