using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiSettlers.City
{
    /// <summary>Puts the commander table in the menu of the hammer, made from the cartography table.</summary>
    internal static class TablePiece
    {
        /// <summary>Never change this: the game deletes built pieces whose name it does not know.</summary>
        public const string Name = "ryfylki_commandertable";

        public static void Add()
        {
            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(Name, "piece_cartographytable");

            // The two switches of the map would catch the use key before the table does.
            foreach (Switch part in prefab.GetComponentsInChildren<Switch>(true))
            {
                Object.DestroyImmediate(part);
            }

            Object.DestroyImmediate(prefab.GetComponent<MapTable>());
            prefab.AddComponent<CommanderTable>();

            // It can be moved, and the game remembers what a piece stands on.
            prefab.GetComponent<WearNTear>().m_noSupportWear = false;
            PieceConfig config = new PieceConfig
            {
                Name = CommanderTable.Title,
                Description = "Start a town here. Hire settlers, give them a home and a job, and decide how large the town is.",
                PieceTable = "Hammer",
                Category = "Settlers",
                CraftingStation = "piece_workbench",
                Requirements = new[] { new RequirementConfig("SurtlingCore", 10, 0, true), new RequirementConfig("FineWood", 25, 0, true) },
            };
            bool isAdded = PieceManager.Instance.AddPiece(new CustomPiece(prefab, true, config));
            SettlersPlugin.Log.LogInfo($"{CommanderTable.Title}: {(isAdded ? "added" : "could not be added")}.");
        }
    }
}
