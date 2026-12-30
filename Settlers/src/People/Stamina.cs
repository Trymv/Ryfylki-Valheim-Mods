using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>What a settler can still do in a fight. Each attack costs some, and it comes back between the attacks.</summary>
    internal sealed class Stamina
    {
        private const float CostOfAttack = 10f;

        /// <summary>After an attack, before anything comes back.</summary>
        private const float SecondsOfEffort = 1.5f;

        /// <summary>Somebody without any left rests until they have this share again.</summary>
        private const float ShareToGoOn = 0.5f;

        private float _lastAttack = -SecondsOfEffort;

        public float Now { get; private set; } = WorkMath.StaminaOf(0);

        public float Most { get; private set; } = WorkMath.StaminaOf(0);

        /// <summary>Too tired to fight for a while.</summary>
        public bool IsExhausted { get; private set; }

        /// <param name="rank">From the research of the town.</param>
        public void Update(int rank, float dt)
        {
            Most = WorkMath.StaminaOf(rank);
            if (Time.time - _lastAttack > SecondsOfEffort)
            {
                Now += WorkMath.StaminaRegain(rank) * dt;
            }

            Now = Mathf.Min(Now, Most);
            IsExhausted = Now < CostOfAttack || (IsExhausted && Now < Most * ShareToGoOn);
        }

        public void SpendOnAttack()
        {
            _lastAttack = Time.time;
            Now = Mathf.Max(0f, Now - CostOfAttack);
        }
    }
}
