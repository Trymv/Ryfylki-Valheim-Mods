using UnityEngine;

namespace RyfylkiQualityOfLife.Stands
{
    /// <summary>
    /// Turns the head of a stand. The animations of a player leave it turned aside, because the game itself points it where the player
    /// looks.
    /// </summary>
    internal static class StandHead
    {
        /// <summary>More than this would look like a broken neck.</summary>
        private const float MostTurn = 80f;

        /// <param name="stand">Must not be animated any more.</param>
        /// <param name="degreesDown">0 looks straight ahead.</param>
        public static void LookAhead(ArmorStand stand, float degreesDown)
        {
            // Helmets are fastened here, so it always points where the face does.
            Transform face = stand.m_visEquipment.m_helmet;
            Transform head = face.parent;
            Transform neck = head.parent;
            Quaternion wanted = stand.transform.rotation * Quaternion.Euler(degreesDown, 0f, 0f);
            Quaternion turn = Quaternion.RotateTowards(Quaternion.identity, wanted * Quaternion.Inverse(face.rotation), MostTurn);

            // Half in the neck and the rest in the head bends the skin less.
            Quaternion headRotation = turn * head.rotation;
            neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.5f) * neck.rotation;
            head.rotation = headRotation;
        }
    }
}
