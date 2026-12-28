using LivingCodemap.Infrastructure.Definitions;
using LivingCodemap.Manager.Contract;

namespace LivingCodemap.Client.Cli;

public sealed class CliApplication(ILivingCodemapIndexService indexService)
{
    public async Task<int> RunAsync(string[] args, CancellationToken cancellationToken)
    {
        if (args.Length == 0 || string.Equals(args[0], LivingCodemapConstants.HelpCommand, StringComparison.OrdinalIgnoreCase))
        {
            PrintUsage();
            return 0;
        }

        if (!string.Equals(args[0], LivingCodemapConstants.IndexCommand, StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine($"Unknown command: {args[0]}");
            PrintUsage();
            return 2;
        }

        var solutionPath = ReadRequiredOption(args, LivingCodemapConstants.SolutionOption);
        var outputPath = ReadOptionalOption(args, LivingCodemapConstants.OutputOption);
        var configuration = ReadOptionalOption(args, LivingCodemapConstants.ConfigurationOption)
            ?? LivingCodemapConstants.DefaultConfiguration;

        outputPath ??= Path.Combine(
            Path.GetDirectoryName(Path.GetFullPath(solutionPath))!,
            LivingCodemapConstants.DefaultOutputDirectoryName,
            LivingCodemapConstants.DefaultIndexFileName);

        var result = await indexService.IndexAsync(
            new IndexProjectRequest(solutionPath, outputPath, configuration),
            cancellationToken);

        Console.WriteLine($"Indexed {result.SymbolCount} symbols from {result.DocumentCount} files.");
        Console.WriteLine($"Codemap: {Path.GetFullPath(result.OutputPath)}");
        return 0;
    }

    private static string ReadRequiredOption(IReadOnlyList<string> args, string option)
    {
        return ReadOptionalOption(args, option)
            ?? throw new ArgumentException($"The {option} option is required.");
    }

    private static string? ReadOptionalOption(IReadOnlyList<string> args, string option)
    {
        var index = Array.FindIndex(args.ToArray(), value => string.Equals(value, option, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return null;
        }

        if (index == args.Count - 1 || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            throw new ArgumentException($"The {option} option requires a value.");
        }

        return args[index + 1];
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Living Codemap");
        Console.WriteLine("  index --solution <path> [--output <path>] [--configuration <name>]");
    }
}
