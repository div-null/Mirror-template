using System;
using Mirror;
using UniRx;

namespace Game.CodeBase.Services
{
    public interface INetworkBroker : IMessageBroker
    {
        void PublishNetworked<TMessage>(TMessage message) where TMessage : struct, NetworkMessage;
        IObservable<TMessage> ReceiveNetworked<TMessage>() where TMessage : struct, NetworkMessage;
    }
}