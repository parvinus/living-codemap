using System.Text.Json;
using LivingCodemap.Access.Contract;
using LivingCodemap.Infrastructure.Definitions;
using LivingCodemap.Manager.Contract;

namespace LivingCodemap.Client.Cli;

public sealed class CliApplication(ILivingCodemapService codemapService)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public async Task<int> RunAsync(string[] args, CancellationToken cancellationToken)
    {
        if (args.Length == 0 || string.Equals(args[0], LivingCodemapConstants.HelpCommand, StringComparison.OrdinalIgnoreCase))
        {
            PrintUsage();
            return 0;
        }

        return args[0].ToLowerInvariant() switch
        {
            LivingCodemapConstants.IndexCommand => await RunIndexAsync(args, cancellationToken),
            LivingCodemapConstants.QueryCommand => await RunQueryAsync(args, cancellationToken),
            LivingCodemapConstants.StatusCommand => await RunStatusAsync(args, cancellationToken),
            _ => PrintUnknownCommand(args[0])
        };
    }

    private async Task<int> RunIndexAsync(
        IReadOnlyList<string> args,
        CancellationToken cancellationToken)
    {
        var solutionPath = ReadRequiredOption(args, LivingCodemapConstants.SolutionOption);
        var configuration = ReadOptionalOption(args, LivingCodemapConstants.ConfigurationOption)
            ?? LivingCodemapConstants.DefaultConfiguration;
        var store = ResolveStore(args, solutionPath, isIndexCommand: true);

        var result = await codemapService.IndexAsync(
            new IndexProjectRequest(solutionPath, store, configuration),
            cancellationToken);

        Console.WriteLine(
            $"Indexed {result.SymbolCount} symbols, {result.EdgeCount} relationships, and {result.DocumentCount} files.");
        Console.WriteLine($"Store: {FormatStoreLocation(result.StoreProvider, result.StoreLocation)}");
        return 0;
    }

    private async Task<int> RunQueryAsync(
        IReadOnlyList<string> args,
        CancellationToken cancellationToken)
    {
        var text = ReadRequiredOption(args, LivingCodemapConstants.TextOption);
        var limit = ReadIntegerOption(args, LivingCodemapConstants.LimitOption)
            ?? LivingCodemapConstants.DefaultQueryLimit;
        var store = ResolveStore(args, solutionPath: null, isIndexCommand: false);
        var result = await codemapService.QueryAsync(
            new QueryCodeMapRequest(text, store, limit),
            cancellationToken);

        if (HasOption(args, LivingCodemapConstants.JsonOption))
        {
            Console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
            return 0;
        }

        Console.WriteLine($"Recommendation: {result.Recommendation}");
        foreach (var candidate in result.Candidates)
        {
            Console.WriteLine(
                $"{candidate.Similarity:F3}  {candidate.FullyQualifiedName}  " +
                $"({candidate.FilePath}:{candidate.StartLine})");
            foreach (var relation in candidate.Relations.Take(5))
            {
                Console.WriteLine($"       {relation.Kind}: {relation.FullyQualifiedName}");
            }
        }

        return 0;
    }

    private async Task<int> RunStatusAsync(
        IReadOnlyList<string> args,
        CancellationToken cancellationToken)
    {
        var store = ResolveStore(args, solutionPath: null, isIndexCommand: false);
        var result = await codemapService.GetStatusAsync(
            new CodeMapStatusRequest(store),
            cancellationToken);

        if (HasOption(args, LivingCodemapConstants.JsonOption))
        {
            Console.WriteLine(JsonSerializer.Serialize(result, JsonOptions));
            return 0;
        }

        Console.WriteLine($"Solution: {result.SolutionPath}");
        Console.WriteLine($"Indexed: {result.IndexedAtUtc:O}");
        Console.WriteLine(
            $"Symbols: {result.SymbolCount}; relationships: {result.EdgeCount}; files: {result.DocumentCount}");
        Console.WriteLine(
            $"Stale files: {result.StaleDocumentCount}; missing files: {result.MissingDocumentCount}");
        return result.StaleDocumentCount == 0 && result.MissingDocumentCount == 0 ? 0 : 3;
    }

    private static CodeMapStoreOptions ResolveStore(
        IReadOnlyList<string> args,
        string? solutionPath,
        bool isIndexCommand)
    {
        var provider = ReadOptionalOption(args, LivingCodemapConstants.ProviderOption)
            ?? LivingCodemapConstants.DefaultStoreProvider;

        if (string.Equals(provider, LivingCodemapConstants.PostgresStoreProvider, StringComparison.OrdinalIgnoreCase))
        {
            var connectionString = ReadOptionalOption(args, LivingCodemapConstants.ConnectionOption)
                ?? Environment.GetEnvironmentVariable(LivingCodemapConstants.ConnectionStringEnvironmentVariable)
                ?? throw new ArgumentException(
                    $"Set {LivingCodemapConstants.ConnectionStringEnvironmentVariable} or provide " +
                    $"{LivingCodemapConstants.ConnectionOption} for the PostgreSQL provider.");
            return new CodeMapStoreOptions(LivingCodemapConstants.PostgresStoreProvider, connectionString);
        }

        if (!string.Equals(provider, LivingCodemapConstants.FileStoreProvider, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Unsupported codemap provider: {provider}");
        }

        var filePath = isIndexCommand
            ? ReadOptionalOption(args, LivingCodemapConstants.OutputOption)
            : ReadOptionalOption(args, LivingCodemapConstants.InputOption);
        filePath ??= GetDefaultFilePath(solutionPath);
        return new CodeMapStoreOptions(LivingCodemapConstants.FileStoreProvider, Path.GetFullPath(filePath));
    }

    private static string GetDefaultFilePath(string? solutionPath)
    {
        var root = solutionPath is null
            ? Environment.CurrentDirectory
            : Path.GetDirectoryName(Path.GetFullPath(solutionPath))!;
        return Path.Combine(
            root,
            LivingCodemapConstants.DefaultOutputDirectoryName,
            LivingCodemapConstants.DefaultIndexFileName);
    }

    private static string FormatStoreLocation(string provider, string location)
    {
        return string.Equals(provider, LivingCodemapConstants.PostgresStoreProvider, StringComparison.OrdinalIgnoreCase)
            ? "local PostgreSQL"
            : Path.GetFullPath(location);
    }

    private static int PrintUnknownCommand(string command)
    {
        Console.Error.WriteLine($"Unknown command: {command}");
        PrintUsage();
        return 2;
    }

    private static string ReadRequiredOption(IReadOnlyList<string> args, string option)
    {
        return ReadOptionalOption(args, option)
            ?? throw new ArgumentException($"The {option} option is required.");
    }

    private static int? ReadIntegerOption(IReadOnlyList<string> args, string option)
    {
        var value = ReadOptionalOption(args, option);
        if (value is null)
        {
            return null;
        }

        return int.TryParse(value, out var result)
            ? result
            : throw new ArgumentException($"The {option} option requires an integer value.");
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

    private static bool HasOption(IReadOnlyList<string> args, string option)
    {
        return args.Any(value => string.Equals(value, option, StringComparison.OrdinalIgnoreCase));
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Living Codemap");
        Console.WriteLine("  index --solution <path> [--provider file|postgres] [--output <path>] [--configuration <name>]");
        Console.WriteLine("  query --text <text> [--provider file|postgres] [--input <path>] [--limit <count>] [--json]");
        Console.WriteLine("  status [--provider file|postgres] [--input <path>] [--json]");
        Console.WriteLine(
            $"  PostgreSQL uses {LivingCodemapConstants.ConnectionStringEnvironmentVariable} or " +
            $"{LivingCodemapConstants.ConnectionOption} <value>.");
    }
}
