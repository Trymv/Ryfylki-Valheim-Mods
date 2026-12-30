using System.Linq;
using HarmonyLib;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.Thralls
{
    /// <summary>Thralls take a cart in the same way as players do.</summary>
    internal static class CartPulling
    {
        /// <summary>The game wants them within one metre of the handle, so the last step is done at once.</summary>
        private const float HandleDistance = 1.2f;
        private const float RunDistance = 6f;

        public static bool IsPulling(SettlerBody body, Vagon cart) => cart != null && body != null && PullerOf(cart) == body.gameObject;

        public static void LetGo(SettlerBody body, Vagon cart)
        {
            if (IsPulling(body, cart))
            {
                GameAccess.DetachCart(cart);
            }
        }

        public static void Forget(Companion companion)
        {
            LetGo(companion.Body, companion.Cart);
            companion.Cart = null;
        }

        /// <summary>The player gives the cart to the nearest thrall without one, or takes it back.</summary>
        public static void GiveOrder(Player player, Vagon cart)
        {
            Companion puller = Companions.All.FirstOrDefault(companion => companion.Cart == cart);
            if (puller != null)
            {
                Forget(puller);
                player.Message(MessageHud.MessageType.Center, $"{NameOf(puller)} lets the cart go");
                return;
            }

            if (PullerOf(cart) == player.gameObject)
            {
                GameAccess.DetachCart(cart);
            }

            Companion free = Companions.All
                .Where(companion => companion.Cart == null && companion.Boat == null && companion.Body != null)
                .OrderBy(companion => Vector3.Distance(companion.Body.transform.position, cart.transform.position))
                .FirstOrDefault();
            if (free == null)
            {
                player.Message(MessageHud.MessageType.Center, "None of your thralls is free");
            }
            else if (cart.IsAttached())
            {
                player.Message(MessageHud.MessageType.Center, "Somebody else pulls this cart");
            }
            else
            {
                free.Cart = cart;
                free.Follow();
                player.Message(MessageHud.MessageType.Center, $"{NameOf(free)} takes the cart");
            }
        }

        /// <returns>False when there is no cart to fetch, or the thrall has it.</returns>
        public static bool TryFetch(Companion companion, SettlerMind mind, float dt)
        {
            Vagon cart = companion.Cart;
            if (cart == null || IsPulling(mind.Body, cart))
            {
                return false;
            }

            if (cart.IsAttached())
            {
                // Somebody took it while the thrall was fighting.
                companion.Cart = null;
                return false;
            }

            mind.Body.Status = "Fetching the cart";
            Vector3 handle = cart.m_attachPoint.position;
            float distance = Utils.DistanceXZ(mind.transform.position, handle);
            if (distance < HandleDistance)
            {
                mind.Stop();
                TryTake(companion, mind.Body);
            }
            else if (mind.WalkTo(handle, HandleDistance * 0.5f, distance > RunDistance, dt, true) != WalkResult.Walking)
            {
                GiveUp(companion);
            }

            return true;
        }

        /// <returns>Null when nobody on this computer pulls it.</returns>
        public static GameObject PullerOf(Vagon cart)
        {
            ConfigurableJoint joint = GameAccess.CartJoint(cart);
            return joint == null || joint.connectedBody == null ? null : joint.connectedBody.gameObject;
        }

        private static void TryTake(Companion companion, SettlerBody body)
        {
            Vagon cart = companion.Cart;
            Vector3 handle = cart.m_attachPoint.position;
            body.PutAt(new Vector3(handle.x, body.transform.position.y, handle.z));
            if (!GameAccess.CanAttachCart(cart, body.gameObject))
            {
                GiveUp(companion);
                return;
            }

            cart.GetComponent<ZNetView>().ClaimOwnership();
            GameAccess.AttachCart(cart, body.gameObject);
        }

        private static void GiveUp(Companion companion)
        {
            companion.Cart = null;
            Player.m_localPlayer.Message(MessageHud.MessageType.Center, $"{NameOf(companion)} cannot take the cart there");
        }

        private static string NameOf(Companion companion) => companion.Settler?.Name ?? "The thrall";
    }

    [HarmonyPatch(typeof(Vagon), nameof(Vagon.Interact))]
    internal static class CartOrderPatch
    {
        private static bool Prefix(Vagon __instance, Humanoid character, bool hold, bool alt, ref bool __result)
        {
            if (character != Player.m_localPlayer || Companions.All.Count == 0)
            {
                return true;
            }

            if (!alt)
            {
                // The game itself takes the cart from the thrall, who must not fetch it again.
                Companion puller = hold ? null : Companions.All.FirstOrDefault(companion => companion.Cart == __instance);
                if (puller != null)
                {
                    puller.Cart = null;
                }

                return true;
            }

            if (!hold)
            {
                CartPulling.GiveOrder(Player.m_localPlayer, __instance);
            }

            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(Vagon), nameof(Vagon.GetHoverText))]
    internal static class CartTextPatch
    {
        private static void Postfix(Vagon __instance, ref string __result)
        {
            if (Companions.All.Count > 0)
            {
                bool isTaken = Companions.All.Any(companion => companion.Cart == __instance);
                __result += Localization.instance.Localize($"\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] {(isTaken ? "Let the thrall stop pulling" : "Let a thrall pull it")}");
            }
        }
    }

    [HarmonyPatch(typeof(Vagon), "AttachTo")]
    internal static class CartPullerPatch
    {
        /// <summary>Who takes a cart now.</summary>
        public static GameObject Puller { get; private set; }

        private static void Prefix(GameObject go) => Puller = go;
    }

    /// <summary>The game drops every other cart when somebody takes one, as it only knows one puller on each computer.</summary>
    [HarmonyPatch(typeof(Vagon), "DetachAll")]
    internal static class SeveralCartsPatch
    {
        private static bool Prefix()
        {
            GameAccess.AllCarts().Where(cart => CartPulling.PullerOf(cart) == CartPullerPatch.Puller).ToList().ForEach(cart => GameAccess.DetachCart(cart));
            return false;
        }
    }
}
