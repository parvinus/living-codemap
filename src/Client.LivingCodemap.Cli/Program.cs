using LivingCodemap.Client.Cli;
using LivingCodemap.Infrastructure.Hosting;

var application = new CliApplication(LivingCodemapHost.CreateService());

try
{
    return await application.RunAsync(args, CancellationToken.None);
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
