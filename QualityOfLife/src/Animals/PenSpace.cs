namespace RyfylkiQualityOfLife.Animals
{
    /// <summary>Animals stop breeding when there are too many of them close together, counted as the game does it.</summary>
    internal static class PenSpace
    {
        public static bool IsFull(Tameable animal)
        {
            Procreation breeding = animal.GetComponent<Procreation>();
            return breeding != null && CountNearby(breeding) >= breeding.m_maxCreatures;
        }

        /// <summary>Grown animals of the same kind and their young.</summary>
        public static int CountNearby(Procreation breeding)
        {
            ZDO data = GameAccess.SavedData(breeding);
            if (data == null || breeding.m_offspring == null)
            {
                return 0;
            }

            UnityEngine.Vector3 place = breeding.transform.position;
            int grown = SpawnSystem.GetNrOfInstances(ZNetScene.instance.GetPrefab(data.GetPrefab()), place, breeding.m_totalCheckRange);
            return grown + SpawnSystem.GetNrOfInstances(breeding.m_offspring, place, breeding.m_totalCheckRange);
        }
    }
}
