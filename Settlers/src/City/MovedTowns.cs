using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using RyfylkiSettlers.Data;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RyfylkiSettlers.City
{
    /// <summary>
    /// Towns without a table, which wait until their player builds a new one. Each is an invisible object of the world, so it is saved
    /// together with everything else. Only the host knows all of them, so a new table asks there.
    /// </summary>
    internal static class MovedTowns
    {
        /// <summary>Saved in worlds: never change this, or the game deletes the towns.</summary>
        private const string Name = "ryfylki_movedtown";

        private const string AskMessage = "RyfylkiAskTown";
        private const string GiveMessage = "RyfylkiGiveTown";
        private const string TakenMessage = "RyfylkiTownTaken";

        /// <summary>Saved in worlds: never change this name.</summary>
        private static readonly int s_moverKey = "ryfylki.settlers.mover".GetStableHashCode();

        /// <summary>By this computer. The host needs a moment to hear about it.</summary>
        private static readonly HashSet<ZDOID> s_taken = new HashSet<ZDOID>();
        private static ZRoutedRpc s_network;

        public static void AddPrefab()
        {
            GameObject prefab = PrefabManager.Instance.CreateEmptyPrefab(Name);
            Object.DestroyImmediate(prefab.GetComponent<Collider>());
            Object.DestroyImmediate(prefab.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(prefab.GetComponent<MeshFilter>());
            PrefabManager.Instance.AddPrefab(prefab);
        }

        /// <returns>False when it cannot be kept. Nothing may be removed then.</returns>
        public static bool TryKeep(CityRecord town, long tableId, Vector3 place)
        {
            int hash = Name.GetStableHashCode();
            if (ZNetScene.instance.GetPrefab(hash) == null)
            {
                SettlersPlugin.Log.LogError("The town cannot be moved, because this version of the game does not know how to keep it.");
                return false;
            }

            ZDO data = ZDOMan.instance.CreateNewZDO(place, hash);
            data.Persistent = true;
            data.SetPrefab(hash);
            data.SetOwner(ZDOMan.GetSessionID());
            data.Set(s_moverKey, town.MovedBy);
            data.Set(ObjectId.Key, tableId);
            data.Set(CommanderTable.CityKey, town.ToBytes());
            return true;
        }

        /// <summary>The answer comes at once on the host, and a moment later for guests.</summary>
        public static void Ask(ZDOID table, long builder) => ZRoutedRpc.instance.InvokeRoutedRPC(AskMessage, table, builder);

        public static void Update()
        {
            if (ZRoutedRpc.instance == s_network)
            {
                return;
            }

            s_network = ZRoutedRpc.instance;
            s_taken.Clear();
            if (s_network != null)
            {
                s_network.Register<ZDOID, long>(AskMessage, OnAsked);
                s_network.Register<ZPackage>(GiveMessage, OnGiven);
                s_network.Register<ZDOID>(TakenMessage, OnTaken);
            }
        }

        private static void OnAsked(long sender, ZDOID table, long builder)
        {
            if (!ZNet.instance.IsServer())
            {
                return;
            }

            ZDO town = FindAll().Find(data => data.GetLong(s_moverKey) == builder);
            ZPackage answer = new ZPackage();
            answer.Write(table);
            answer.Write(town != null);
            if (town != null)
            {
                answer.Write(town.m_uid);
                answer.Write(town.GetLong(ObjectId.Key));
                answer.Write(town.GetByteArray(CommanderTable.CityKey));
            }

            ZRoutedRpc.instance.InvokeRoutedRPC(sender, GiveMessage, answer);
        }

        private static void OnGiven(long sender, ZPackage answer)
        {
            ZDOID tableData = answer.ReadZDOID();
            CommanderTable table = Cities.All.FirstOrDefault(known => known.DataId == tableData);
            if (table == null)
            {
                return;
            }

            if (!answer.ReadBool())
            {
                table.StayNew();
                return;
            }

            ZDOID town = answer.ReadZDOID();
            long tableId = answer.ReadLong();
            byte[] saved = answer.ReadByteArray();
            if (!s_taken.Contains(town) && TryGive(table, tableId, saved))
            {
                // Only now, so that the town is never lost on the way.
                s_taken.Add(town);
                ZRoutedRpc.instance.InvokeRoutedRPC(TakenMessage, town);
            }

            table.StayNew();
        }

        private static bool TryGive(CommanderTable table, long tableId, byte[] saved)
        {
            try
            {
                return table.TryReceive(CityRecord.Read(saved), tableId);
            }
            catch (Exception exception)
            {
                SettlersPlugin.Log.LogError($"The moved town could not be read and is kept: {exception}");
                return false;
            }
        }

        private static void OnTaken(long sender, ZDOID town)
        {
            ZDO data = ZNet.instance.IsServer() ? ZDOMan.instance.GetZDO(town) : null;
            if (data != null && data.GetPrefab() == Name.GetStableHashCode())
            {
                data.SetOwner(ZDOMan.GetSessionID());
                ZDOMan.instance.DestroyZDO(data);
            }
        }

        /// <summary>Looks through the whole world, which only happens when somebody builds a table.</summary>
        private static List<ZDO> FindAll()
        {
            List<ZDO> found = new List<ZDO>();
            int index = 0;
            bool isDone = false;
            while (!isDone)
            {
                isDone = ZDOMan.instance.GetAllZDOsWithPrefabIterative(Name, found, ref index);
            }

            return found.Distinct().Where(data => data.GetByteArray(CommanderTable.CityKey) != null).ToList();
        }
    }
}
