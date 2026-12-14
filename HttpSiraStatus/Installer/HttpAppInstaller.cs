using HttpSiraStatus.Models;
using Zenject;

namespace HttpSiraStatus.Installer
{
    public class HttpAppInstaller : Zenject.Installer
    {
        public override void InstallBindings()
        {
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
