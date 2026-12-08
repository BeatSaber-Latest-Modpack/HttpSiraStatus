using HttpSiraStatus.Models;
using Zenject;

namespace HttpSiraStatus.Installer
{
    public class HttpAppInstaller : Zenject.Installer
    {
        public override void InstallBindings()
        {
            // BindMemoryPool always registers IDisposable as an extra (non-singleton) contract. Since 1.46 the game binds
            // IDisposable with AsSingle in this same app container (PlatformInstaller), and Zenject asserts on the mix,
            // which breaks game init. Build the pool in a sub-container so only the pool type is exposed here.
            _ = this.Container.Bind<CutScoreInfoEntity.Pool>()
                .FromSubContainerResolve()
                .ByMethod(InstallPools)
                .AsSingle();
            _ = this.Container.BindInterfacesAndSelfTo<GameStatus>().AsCached();
            _ = this.Container.BindInterfacesAndSelfTo<StatusManager>().AsCached();
            _ = this.Container.BindInterfacesAndSelfTo<HTTPServer>().AsCached();
        }

        private static void InstallPools(DiContainer container)
        {
            _ = container.BindMemoryPool<CutScoreInfoEntity, CutScoreInfoEntity.Pool>().WithInitialSize(16);
        }
    }
}
