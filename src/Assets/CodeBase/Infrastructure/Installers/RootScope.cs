using Game.CodeBase.Services;
using Game.CodeBase.Services.Network;
using Mirror;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Game.CodeBase.Infrastructure.Installers
{
    public class RootScope : LifetimeScope
    {
        [SerializeField] public InitialScope Bootstrapper;
        [SerializeField] private CustomNetworkManager _networkManager;
        [SerializeField] private string container;

        private static bool _started;

        protected override void Configure(IContainerBuilder builder)
        {
            Debug.Log("In root container");
            builder.Register<PlayerProgressData>(Lifetime.Singleton);
            builder.Register<MainInputActions>(Lifetime.Singleton);
            builder.Register(resolver => resolver.Instantiate(_networkManager), Lifetime.Singleton);
            if (!_started)
            {
                builder.RegisterEntryPoint<RootEntryPoint>();
                _started = true;
            }
        }

        private CustomNetworkManager SpawnManager(IObjectResolver resolver)
        {
            return resolver.Instantiate(_networkManager);
        }
    }

    public class RootEntryPoint : IStartable
    {
        public void Start()
        {
            RootScope scope = (RootScope) LifetimeScope.Find<RootScope>();
            // var networkManager = scope.Container.Resolve<CustomNetworkManager>();
            scope.CreateChildFromPrefab(scope.Bootstrapper);
        }
    }
}