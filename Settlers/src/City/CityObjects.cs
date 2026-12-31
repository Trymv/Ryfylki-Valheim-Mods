using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.Data;
using RyfylkiSettlers.Logic;
using RyfylkiSettlers.People;
using UnityEngine;

namespace RyfylkiSettlers.City
{
    /// <summary>The beds, chairs, chests, stations and doors inside a town. Looked up now and then, because searching all pieces takes time.</summary>
    internal sealed class CityObjects
    {
        /// <summary>The start of the names of all standing torches.</summary>
        private const string TorchPrefab = "piece_groundtorch";

        private readonly List<Piece> _pieces = new List<Piece>();
        private List<Bed> _beds = new List<Bed>();
        private List<Container> _chests = new List<Container>();
        private List<Door> _doors = new List<Door>();
        private List<Chair> _chairs = new List<Chair>();
        private List<CraftingStation> _craftingStations = new List<CraftingStation>();
        private List<CookingStation> _cookingStations = new List<CookingStation>();
        private List<Fermenter> _fermenters = new List<Fermenter>();
        private List<Beehive> _beehives = new List<Beehive>();
        private List<SapCollector> _sapExtractors = new List<SapCollector>();
        private List<Piece> _torches = new List<Piece>();
        private List<Turret> _ballistas = new List<Turret>();
        private List<Piece> _ladders = new List<Piece>();

        public IEnumerable<Bed> Beds => _beds.Where(bed => bed != null);

        public IEnumerable<Container> Chests => _chests.Where(chest => chest != null);

        public IEnumerable<Chair> Chairs => _chairs.Where(chair => chair != null && chair.m_attachPoint != null);

        public IEnumerable<CraftingStation> CraftingStations => _craftingStations.Where(station => station != null);

        /// <summary>Those over a fire, and ovens.</summary>
        public IEnumerable<CookingStation> CookingStations => _cookingStations.Where(station => station != null);

        public IEnumerable<Fermenter> Fermenters => _fermenters.Where(fermenter => fermenter != null);

        /// <summary>Birds' nests too. For the game they are beehives with feathers.</summary>
        public IEnumerable<Beehive> Beehives => _beehives.Where(hive => hive != null);

        public IEnumerable<SapCollector> SapExtractors => _sapExtractors.Where(extractor => extractor != null);

        /// <summary>Those on a pole in the ground.</summary>
        public IEnumerable<Piece> Torches => _torches.Where(torch => torch != null);

        /// <summary>In the town and close around it: those that need missiles and shoot at monsters. The others are traps, or never run out.</summary>
        public IEnumerable<Turret> Ballistas => _ballistas.Where(ballista => ballista != null);

        public IEnumerable<LadderEnds> Ladders => _ladders.Where(ladder => ladder != null).Select(LadderSlopes.EndsOf);

        /// <summary>Without drawbridges, trapdoors and doors that need a key.</summary>
        public IEnumerable<Door> Doors => _doors.Where(door => door != null);

        public void Refresh(AreaRectangle area)
        {
            _pieces.Clear();
            float radius = Mathf.Sqrt(area.Width * area.Width + area.Length * area.Length) * 0.5f;

            // The game measures the distance in all three directions, and a city can have high towers.
            const float heightReserve = 50f;
            Piece.GetAllPiecesInRadius(area.Center, radius + heightReserve, _pieces);

            // They often stand on the outer wall, just outside of the town.
            _pieces.RemoveAll(piece => !area.Contains(piece.transform.position, DefensiveMeasures.DistanceFromTown));
            _ballistas = Find<Turret>().Where(ballista => ballista.m_targetEnemies && ballista.m_maxAmmo > 0).ToList();
            _pieces.RemoveAll(piece => !area.Contains(piece.transform.position));
            _beds = Find<Bed>();
            _chests = Find<Container>();
            _craftingStations = Find<CraftingStation>();
            _cookingStations = Find<CookingStation>();
            _fermenters = Find<Fermenter>();
            _beehives = Find<Beehive>();
            _sapExtractors = Find<SapCollector>();
            _ladders = _pieces.Where(LadderSlopes.IsLadder).ToList();
            _torches = _pieces.Where(piece => piece.name.StartsWith(TorchPrefab, System.StringComparison.Ordinal)).ToList();

            // A bench has several places to sit on.
            _chairs = _pieces.SelectMany(piece => piece.GetComponentsInChildren<Chair>()).ToList();
            _doors = Find<Door>().Where(IsPassage).ToList();
        }

        public Bed FindBed(long id) => id == 0L ? null : Beds.FirstOrDefault(bed => ObjectId.Of(bed) == id);

        public Container FindChest(long id) => id == 0L ? null : Chests.FirstOrDefault(chest => ObjectId.Of(chest) == id);

        /// <summary>Settlers walk through closed doors, so they would fall through one that lies in the floor.</summary>
        private static bool IsPassage(Door door)
        {
            const float lowestDoor = 1.2f;
            bool isUsable = door.m_keyItem == null && !door.m_canNotBeClosed && !door.m_invertedOpenClosedText;
            return isUsable && door.GetComponentsInChildren<Collider>().Any(part => part.bounds.size.y > lowestDoor);
        }

        private List<T> Find<T>()
            where T : Component
        {
            return _pieces.Select(piece => piece.GetComponent<T>()).Where(part => part != null).ToList();
        }
    }
}
