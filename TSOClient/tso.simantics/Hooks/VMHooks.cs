using System;
using System.Collections.Generic;
using FSO.SimAntics.Engine;

namespace FSO.SimAntics.Hooks
{
    /// <summary>
    /// The places where code outside the engine can react to the simulation. The engine only calls these; with nothing
    /// subscribed each is a null check. One subscriber is expected: Simitone's ModHost, which isolates its modules.
    /// </summary>
    public static class VMHooks
    {
        /// <summary>After each simulation tick (also the frozen ticks while a lot loads).</summary>
        public static event Action<VM, uint> Tick;
        /// <summary>A lot context has been constructed and its global resources are loaded.</summary>
        public static event Action<VMContext> ContextReady;
        /// <summary>A SimAntics subroutine is about to be called: the calling frame and the routine number.</summary>
        public static event Action<VMStackFrame, ushort> SubroutineCalled;
        /// <summary>
        /// A SimAntics subroutine is about to be called: return true to skip it. The call then ends as if it had returned true,
        /// and nothing else of it runs.
        /// </summary>
        public static Func<VMStackFrame, ushort, bool> SubroutineSkipped;
        /// <summary>The interaction list of an object was built: (list, target, vm, caller) returns the list to show.</summary>
        public static Func<List<VMPieMenuInteraction>, VMEntity, VM, VMEntity, List<VMPieMenuInteraction>> PieMenuBuilt;

        internal static void OnTick(VM vm, uint tickID) => Tick?.Invoke(vm, tickID);
        internal static void OnContextReady(VMContext context) => ContextReady?.Invoke(context);
        internal static void OnSubroutineCalled(VMStackFrame frame, ushort opcode) => SubroutineCalled?.Invoke(frame, opcode);
        internal static bool OnSubroutineSkipped(VMStackFrame frame, ushort opcode) => SubroutineSkipped?.Invoke(frame, opcode) ?? false;
        internal static List<VMPieMenuInteraction> OnPieMenuBuilt(List<VMPieMenuInteraction> menu, VMEntity target, VM vm, VMEntity caller) =>
            PieMenuBuilt?.Invoke(menu, target, vm, caller) ?? menu;
    }
}
