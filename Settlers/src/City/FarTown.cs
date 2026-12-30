using RyfylkiSettlers.Data;

namespace RyfylkiSettlers.City
{
    /// <summary>A town that is not loaded now, for thralls who are out with a player.</summary>
    internal sealed class FarTown : ITown
    {
        private readonly long _tableId;
        private readonly ZDOID _dataId;
        private CityRecord _record;
        private uint _readRevision;

        public FarTown(long tableId, ZDOID dataId)
        {
            _tableId = tableId;
            _dataId = dataId;
        }

        /// <summary>The numbers of the game are used again in another world, so the own number is checked too.</summary>
        public bool IsReady => Data != null && Data.GetLong(ObjectId.Key) == _tableId;

        public CityRecord Record
        {
            get
            {
                if (_record == null || Data.DataRevision != _readRevision)
                {
                    _record = CityRecord.Read(Data.GetByteArray(CommanderTable.CityKey));
                    _readRevision = Data.DataRevision;
                }

                return _record;
            }
        }

        private ZDO Data => ZDOMan.instance?.GetZDO(_dataId);

        public void Save()
        {
            CityRecord changed = _record;
            Data.SetOwner(ZDOMan.GetSessionID());
            Data.Set(CommanderTable.CityKey, changed.ToBytes());
            _readRevision = Data.DataRevision;
        }
    }
}
