using LivingCodemap.Access.Service;
using LivingCodemap.Engine.Analysis.Service;
using LivingCodemap.Manager.Contract;
using LivingCodemap.Manager.Service;

namespace LivingCodemap.Infrastructure.Hosting;

public static class LivingCodemapHost
{
    public static ILivingCodemapService CreateService()
    {
        return new LivingCodemapService(
            new RoslynSolutionAnalyzer(),
            new LocalHashEmbeddingGenerator(),
            new CodeMapStoreFactory());
    }
}
