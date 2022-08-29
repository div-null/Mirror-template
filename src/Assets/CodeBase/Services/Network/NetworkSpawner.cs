using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;

namespace Game.CodeBase.Services.Network
{
    struct NetworkSingletonSpawn : NetworkMessage
    {
        public bool Spawned;
        public string Type;
        public uint NetId;

        public NetworkSingletonSpawn(Type type, uint netId, bool spawned)
        {
            Type = type.AssemblyQualifiedName;
            NetId = netId;
            Spawned = spawned;
        }
    }

    public class NetworkSpawner
    {
        private readonly List<uint> _deSpawned = new();
        private readonly Dictionary<Type, uint> _singletons = new();
        private readonly TimeoutController _timeoutController = new();

        public NetworkSpawner()
        {
            NetworkClient.RegisterHandler<ObjectDestroyMessage>(HandleDestruction);
            NetworkClient.RegisterHandler<NetworkSingletonSpawn>(HandleSingletonSpawn);
        }

        public void SpawnSingleton<TBehaviour>(TBehaviour behaviour, GameObject ownerPlayer) where TBehaviour : NetworkBehaviour
        {
            var identity = behaviour.GetComponent<NetworkIdentity>();
            NetworkServer.Spawn(behaviour.gameObject, ownerPlayer);
            NetworkServer.SendToAll(new NetworkSingletonSpawn(typeof(TBehaviour), identity.netId, true));
        }

        public void SpawnSingleton<TBehaviour>(TBehaviour behaviour, NetworkConnection conn) where TBehaviour : NetworkBehaviour
        {
            var identity = behaviour.GetComponent<NetworkIdentity>();
            NetworkServer.Spawn(behaviour.gameObject, conn);
            NetworkServer.SendToAll(new NetworkSingletonSpawn(typeof(TBehaviour), identity.netId, true));
        }

        public void Spawn(GameObject obj, GameObject ownerPlayer)
        {
            // var identity = obj.GetComponent<NetworkIdentity>();
            NetworkServer.Spawn(obj, ownerPlayer);
        }

        public void Spawn(GameObject obj, NetworkConnection ownerConnection = null)
        {
            // var identity = obj.GetComponent<NetworkIdentity>();
            NetworkServer.Spawn(obj, ownerConnection);
        }

        public void UnSpawn(GameObject obj)
        {
            var identity = obj.GetComponent<NetworkIdentity>();
            var rows = _singletons.Where(pair => pair.Value == identity.netId).ToArray();

            if (rows.Length > 0)
            {
                (Type type, uint netId) = rows.First();
                NetworkServer.SendToAll(new NetworkSingletonSpawn(type, identity.netId, false));
            }

            NetworkServer.UnSpawn(obj);
        }

        public UniTask<TEntity> AwaitSingleton<TEntity>(TimeSpan timeout) where TEntity : NetworkBehaviour
        {
            CancellationToken cancellationToken = _timeoutController.Timeout(timeout);
            uint netId = _singletons[typeof(TEntity)];
            return PullNetworkEntity<TEntity>(netId, cancellationToken);
        }


        public UniTask<TEntity> AwaitForNetworkEntity<TEntity>(uint netId, TimeSpan timeout) where TEntity : NetworkBehaviour
        {
            CancellationToken cancellationToken = _timeoutController.Timeout(timeout);
            return PullNetworkEntity<TEntity>(netId, cancellationToken);
        }

        private async UniTask<TEntity> PullNetworkEntity<TEntity>(uint netId, CancellationToken cancellationToken) where TEntity : NetworkBehaviour
        {
            if (_deSpawned.Contains(netId))
            {
                Debug.LogWarning("Cannot access despawned object");
                return null;
            }

            if (NetworkClient.isHostClient)
                return TryGetComponent<TEntity>(netId, NetworkServer.spawned);

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    await UniTask.NextFrame(cancellationToken);

                    var component = TryGetComponent<TEntity>(netId, NetworkClient.spawned);
                    if (component != null)
                        return component;
                }
            }
            catch (NullReferenceException e)
            {
                Debug.LogException(e);
            }

            return null;
        }

        private static TEntity TryGetComponent<TEntity>(uint netId, Dictionary<uint, NetworkIdentity> networkIdentities) where TEntity : NetworkBehaviour
        {
            if (networkIdentities.TryGetValue(netId, out NetworkIdentity identity))
            {
                var entity = identity.gameObject.GetComponent<TEntity>();
                if (entity == null)
                    throw new NullReferenceException($"Entity of type ({nameof(TEntity)}) is missing on object (netId={netId})");

                return entity;
            }

            return null;
        }

        private void HandleDestruction(ObjectDestroyMessage msg)
        {
            _deSpawned.Add(msg.netId);
        }

        private void HandleSingletonSpawn(NetworkSingletonSpawn msg)
        {
            if (msg.Spawned)
                _singletons.Add(Type.GetType(msg.Type), msg.NetId);
            else
                _singletons.Remove(Type.GetType(msg.Type));
        }


        // public void Dispose()
        // {
        //     _timeoutController?.Dispose();
        //     NetworkClient.UnregisterHandler<ObjectDestroyMessage>();
        // }
    }
}