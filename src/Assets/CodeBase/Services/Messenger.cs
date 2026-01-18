using System;
using System.Collections.Generic;
using Mirror;
using UniRx;

namespace Game.CodeBase.Services
{
    public class Messenger : INetworkBroker
    {
        public static INetworkBroker Instance { get; private set; }
        private readonly IMessageBroker _broker;
        private readonly HashSet<Type> _registeredHandlers = new();

        static Messenger()
        {
            Instance = new Messenger(MessageBroker.Default);
        }

        public Messenger(IMessageBroker rxBroker)
        {
            _broker = rxBroker;
        }

        public void Publish<TMessage>(TMessage message)
        {
            _broker.Publish(message);
        }

        public void PublishNetworked<TMessage>(TMessage message) where TMessage : struct, NetworkMessage
        {
            EnsureNetworkHandler<TMessage>(PublishToBroker);
            SendNetworked(message);
            _broker.Publish(message);
        }

        public IObservable<TMessage> Receive<TMessage>()
        {
            return _broker.Receive<TMessage>();
        }

        public IObservable<TMessage> ReceiveNetworked<TMessage>() where TMessage : struct, NetworkMessage
        {
            EnsureNetworkHandler<TMessage>(PublishToBroker);
            return _broker.Receive<TMessage>();
        }

        private void PublishToBroker<TMessage>(TMessage msg) where TMessage : struct, NetworkMessage
        {
            _broker.Publish(msg);
        }

        private void Retransmit<TMessage>(NetworkConnectionToClient sender, TMessage message) where TMessage : struct, NetworkMessage
        {
            foreach (var client in NetworkServer.connections.Values)
            {
                if (client == sender)
                    continue;

                client.Send(message);
            }
        }

        private void SendNetworked<TMessage>(TMessage message) where TMessage : struct, NetworkMessage
        {
            if (NetworkClient.isHostClient)
                NetworkServer.SendToAll(message);
            else
                NetworkClient.Send(message);
        }

        private void EnsureNetworkHandler<TMessage>(Action<TMessage> handler) where TMessage : struct, NetworkMessage
        {
            Type messageType = typeof(TMessage);
            if (_registeredHandlers.Contains(messageType))
                return;

            if (NetworkClient.isHostClient)
            {
                NetworkServer.RegisterHandler<TMessage>(Retransmit, false);
            }

            NetworkClient.RegisterHandler(handler);
            _registeredHandlers.Add(messageType);
        }
    }
}