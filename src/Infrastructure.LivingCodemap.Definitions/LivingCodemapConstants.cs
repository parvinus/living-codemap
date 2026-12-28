namespace LivingCodemap.Infrastructure.Definitions;

public static class LivingCodemapConstants
{
    public const int SchemaVersion = 2;
    public const int EmbeddingDimensions = 384;
    public const int DefaultQueryLimit = 10;
    public const int MinimumQueryLimit = 1;
    public const int MaximumQueryLimit = 100;
    public const int MinimumCharacterNgramLength = 3;
    public const int CharacterNgramLength = 3;
    public const float CharacterNgramWeight = 0.35F;
    public const double ReuseExactThreshold = 0.22D;
    public const double ExtendExistingThreshold = 0.10D;

    public const string DefaultOutputDirectoryName = ".living-codemap";
    public const string DefaultIndexFileName = "codemap.json";
    public const string TemporaryFileSuffix = ".tmp";
    public const string DefaultConfiguration = "Debug";
    public const string DefaultStoreProvider = FileStoreProvider;
    public const string FileStoreProvider = "file";
    public const string PostgresStoreProvider = "postgres";
    public const string ConnectionStringEnvironmentVariable = "LIVING_CODEMAP_CONNECTION_STRING";
    public const string BuildConfigurationProperty = "Configuration";
    public const string UnknownAssemblyName = "unknown";
    public const string SymbolIdentitySeparator = "|";

    public const string IndexCommand = "index";
    public const string QueryCommand = "query";
    public const string StatusCommand = "status";
    public const string HelpCommand = "help";
    public const string SolutionOption = "--solution";
    public const string OutputOption = "--output";
    public const string InputOption = "--input";
    public const string ConfigurationOption = "--configuration";
    public const string ProviderOption = "--provider";
    public const string ConnectionOption = "--connection";
    public const string TextOption = "--text";
    public const string LimitOption = "--limit";
    public const string JsonOption = "--json";

    public const string KindTagPrefix = "kind:";
    public const string AccessibilityTagPrefix = "access:";
    public const string ProjectTagPrefix = "project:";
    public const string CallsEdgeKind = "Calls";
    public const string CreatesEdgeKind = "Creates";
    public const string ReferencesEdgeKind = "References";
    public const string InheritsEdgeKind = "Inherits";
    public const string ImplementsEdgeKind = "Implements";
    public const string OverridesEdgeKind = "Overrides";

    public const string SchemaVersionMetadataKey = "schema_version";
    public const string IndexedAtMetadataKey = "indexed_at_utc";
    public const string SolutionPathMetadataKey = "solution_path";

    public const string ReuseExactRecommendation = "ReuseExact";
    public const string ExtendExistingRecommendation = "ExtendExisting";
    public const string WriteNewRecommendation = "WriteNew";

    public const string SolutionNotFoundMessage = "The solution file was not found.";
    public const string StoreNotFoundMessage = "The codemap store was not found. Run the index command first.";
    public const string LocalPostgresRequiredMessage = "Living Codemap only accepts a PostgreSQL host on the local machine.";
}
