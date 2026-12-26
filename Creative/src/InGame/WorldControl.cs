using System.Linq;
using UnityEngine;

namespace RyfylkiCreative.InGame
{
    /// <summary>Asks the server for changes that everyone can see, and shows what the server answers.</summary>
    internal sealed class WorldControl
    {
        private const string RequestMessage = "RyfylkiCreative_Request";
        private const string StateMessage = "RyfylkiCreative_State";
        private const float SecondsBetweenQuestions = 10f;

        private WorldServer _server;
        private float _nextQuestionTime;

        public WorldState State { get; private set; } = new WorldState();

        /// <summary>False on servers that do not have this mod.</summary>
        public bool HasAnswer { get; private set; }

        public bool IsAllowed => HasAnswer && State.IsAllowed;

        public void OnWorldStarted()
        {
            State = new WorldState();
            HasAnswer = false;
            _nextQuestionTime = 0f;
            _server = ZNet.instance.IsServer() ? new WorldServer() : null;
            ZRoutedRpc.instance.Register<ZPackage>(RequestMessage, OnRequest);
            ZRoutedRpc.instance.Register<ZPackage>(StateMessage, OnState);
        }

        /// <summary>Asks again now and then, so a change in the white list file is noticed.</summary>
        public void Update()
        {
            if (Player.m_localPlayer != null && ZRoutedRpc.instance != null && Time.time >= _nextQuestionTime)
            {
                _nextQuestionTime = Time.time + SecondsBetweenQuestions;
                Ask(WorldRequest.State);
            }
        }

        public void Ask(WorldRequest request, string text = "", float number = 0f)
        {
            ZPackage package = new ZPackage();
            package.Write((int)request);
            package.Write(text);
            package.Write(number);
            ZRoutedRpc.instance.InvokeRoutedRPC(RequestMessage, package);
        }

        private void OnRequest(long sender, ZPackage package)
        {
            if (_server == null)
            {
                return;
            }

            bool isForEveryone = _server.Handle(sender, (WorldRequest)package.ReadInt(), package.ReadString(), package.ReadSingle());
            if (isForEveryone)
            {
                foreach (ZNetPeer peer in ZNet.instance.GetPeers().Where(peer => peer.IsReady()).ToList())
                {
                    SendState(peer.m_uid);
                }

                SendState(ZNet.GetUID());
            }
            else
            {
                SendState(sender);
            }
        }

        private void SendState(long receiver)
        {
            ZRoutedRpc.instance.InvokeRoutedRPC(receiver, StateMessage, _server.DescribeFor(receiver).ToPackage());
        }

        private void OnState(long sender, ZPackage package)
        {
            WorldState earlier = State;
            State = WorldState.Read(package);
            HasAnswer = true;
            EnvMan sky = EnvMan.instance;
            if (State.IsTimeFrozen || earlier.IsTimeFrozen)
            {
                sky.m_debugTimeOfDay = State.IsTimeFrozen;
                sky.m_debugTime = State.FrozenSun;
            }

            if (State.Weather != earlier.Weather)
            {
                sky.m_debugEnv = State.Weather;
            }
        }
    }
}
