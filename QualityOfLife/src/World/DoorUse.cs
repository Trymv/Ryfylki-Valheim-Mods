using HarmonyLib;

namespace RyfylkiQualityOfLife.World
{
    /// <summary>Shift + E keeps a door open, and both halves of a double door follow each other.</summary>
    internal static class DoorUse
    {
        private static bool s_isUsingOtherHalf;

        private static bool IsKeepingAllowed => QualityOfLifePlugin.Options.ClosingDoors.Value && QualityOfLifePlugin.Options.KeepDoorsOpen.Value;

        private static ClosingDoor Find(Door door)
        {
            ClosingDoor closing = door.GetComponent<ClosingDoor>();
            return closing != null && closing.Data != null && closing.IsBuiltByPlayer ? closing : null;
        }

        private static bool HasAccess(Door door) => !door.m_checkGuardStone || PrivateArea.CheckAccess(door.transform.position, 0f, false);

        private static void KeepOpen(ClosingDoor door)
        {
            door.GetComponentInParent<ZNetView>().ClaimOwnership();
            door.IsKeptOpen = true;
        }

        [HarmonyPatch(typeof(Door), nameof(Door.Interact))]
        internal static class InteractPatch
        {
            internal struct Before
            {
                public ClosingDoor Door;
                public bool IsOpen;
                public bool IsKeeping;
            }

            /// <summary>An open door that is about to close stays as it is, and is only told to stay open.</summary>
            private static bool Prefix(Door __instance, Humanoid character, bool hold, bool alt, ref bool __result, out Before __state)
            {
                __state = default;
                ClosingDoor door = hold || character != Player.m_localPlayer || !HasAccess(__instance) ? null : Find(__instance);
                if (door == null || !door.CanBeUsed)
                {
                    return true;
                }

                bool isKeeping = alt && IsKeepingAllowed && !door.IsKeptOpen;
                __state = new Before { Door = door, IsOpen = door.IsOpen, IsKeeping = isKeeping };
                if (!isKeeping)
                {
                    return true;
                }

                // The answer to opening must come at once, or the door would forget that it should stay open.
                door.GetComponentInParent<ZNetView>().ClaimOwnership();
                if (!door.IsOpen)
                {
                    return true;
                }

                KeepOpen(door);
                character.Message(MessageHud.MessageType.Center, "Stays open");
                __result = true;
                return false;
            }

            private static void Postfix(Humanoid character, bool alt, bool __result, Before __state)
            {
                if (!__result || __state.Door == null)
                {
                    return;
                }

                if (__state.IsKeeping && __state.Door.IsOpen)
                {
                    KeepOpen(__state.Door);
                }

                if (QualityOfLifePlugin.Options.DoubleDoors.Value && !s_isUsingOtherHalf)
                {
                    UseOtherHalf(__state, character, alt);
                }
            }

            private static void UseOtherHalf(Before before, Humanoid character, bool alt)
            {
                ClosingDoor other = before.Door.FindOtherHalf();
                bool isAlreadyKept = other != null && before.IsKeeping && before.IsOpen && other.IsKeptOpen;
                if (other == null || isAlreadyKept || other.IsOpen != before.IsOpen)
                {
                    return;
                }

                s_isUsingOtherHalf = true;
                try
                {
                    other.Door.Interact(character, false, alt);
                }
                finally
                {
                    s_isUsingOtherHalf = false;
                }
            }
        }

        [HarmonyPatch(typeof(Door), nameof(Door.GetHoverText))]
        internal static class HoverPatch
        {
            private static void Postfix(Door __instance, ref string __result)
            {
                ClosingDoor door = IsKeepingAllowed && __result.Length > 0 && HasAccess(__instance) ? Find(__instance) : null;
                if (door == null)
                {
                    return;
                }

                string action = door.IsOpen ? "Keep open" : "Open and keep open";
                __result += door.IsKeptOpen ? "\nStays open" : Localization.instance.Localize($"\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] {action}");
            }
        }
    }
}
