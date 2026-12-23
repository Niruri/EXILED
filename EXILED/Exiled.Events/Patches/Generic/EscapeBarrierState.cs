// -----------------------------------------------------------------------
// <copyright file="EscapeBarrierState.cs" company="ExMod Team">
// Copyright (c) ExMod Team. All rights reserved.
// Licensed under the CC BY-SA 3.0 license.
// </copyright>
// -----------------------------------------------------------------------

namespace Exiled.Events.Patches.Generic
{
    using System;
    using System.Collections.Generic;
    using System.Reflection;
    using System.Reflection.Emit;

    using Exiled.API.Features.Pools;

    using HarmonyLib;

    using static HarmonyLib.AccessTools;

    using Barrier = Exiled.API.Features.EscapeBarrier;

    /// <summary>
    /// Registers escape barriers and applies per-arm locks even when no map events are subscribed.
    /// </summary>
    [HarmonyPatch(typeof(EscapeBarrier))]
    internal static class EscapeBarrierState
    {
        [HarmonyPatch(nameof(EscapeBarrier.Awake))]
        [HarmonyPostfix]
        private static void Register([HarmonyArgument("__instance")] EscapeBarrier barrier) => Barrier.Get(barrier);

        [HarmonyPatch(nameof(EscapeBarrier.ServerUpdateState))]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes = ListPool<CodeInstruction>.Pool.Get(instructions);
            try
            {
                // Keep the game's player scan and Chaos car frame checks. Replace only the final
                // mask comparison and write so a denied request can expire even when the masks match.
                FieldInfo mask = Field(typeof(EscapeBarrier), nameof(EscapeBarrier._barrierOpenBitmask));
                MethodInfo setter = PropertySetter(typeof(EscapeBarrier), nameof(EscapeBarrier.Network_barrierOpenBitmask));
                int start = codes.FindIndex(i => i.LoadsField(mask)) - 2;
                int end = codes.FindIndex(i => i.Calls(setter));
                if (start < 0 || end <= start || codes[start].opcode != OpCodes.Ldloc_1 || codes[start + 1].opcode != OpCodes.Ldarg_0)
                    throw new InvalidOperationException("Could not locate the escape barrier mask update.");

                // Barrier.Get(this).UpdateState(openMask, civilianDetected);
                CodeInstruction loadBarrier = new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(codes[start]);
                codes.RemoveRange(start, end - start + 1);
                codes.InsertRange(start, [
                    loadBarrier,
                    new(OpCodes.Call, Method(typeof(Barrier), nameof(Barrier.Get))),
                    new(OpCodes.Ldloc_1),
                    new(OpCodes.Ldloc_0),
                    new(OpCodes.Callvirt, Method(typeof(Barrier), nameof(Barrier.UpdateState))),
                ]);

                for (int i = 0; i < codes.Count; i++)
                    yield return codes[i];
            }
            finally
            {
                ListPool<CodeInstruction>.Pool.Return(codes);
            }
        }
    }
}