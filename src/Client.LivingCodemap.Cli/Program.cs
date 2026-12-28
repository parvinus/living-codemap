using LivingCodemap.Access.Service;
using LivingCodemap.Client.Cli;
using LivingCodemap.Infrastructure.Analyzers;
using LivingCodemap.Manager.Service;

var symbolIndexer = new RoslynSolutionSymbolIndexer();
var storeFactory = new FileCodeMapStoreFactory();
var indexService = new LivingCodemapIndexService(symbolIndexer, storeFactory);
var application = new CliApplication(indexService);

try
{
    return await application.RunAsync(args, CancellationToken.None);
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
