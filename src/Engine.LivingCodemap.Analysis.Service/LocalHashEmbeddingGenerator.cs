using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using LivingCodemap.Engine.Analysis.Contract;
using LivingCodemap.Infrastructure.Definitions;

namespace LivingCodemap.Engine.Analysis.Service;

public sealed partial class LocalHashEmbeddingGenerator() : ITextEmbeddingGenerator
{
    public int Dimensions => LivingCodemapConstants.EmbeddingDimensions;

    public float[] Generate(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var vector = new float[Dimensions];
        foreach (Match match in TokenPattern().Matches(text))
        {
            var sourceToken = match.Value;
            AddToken(vector, sourceToken.ToLowerInvariant(), 0.5F);

            foreach (Match part in IdentifierPartPattern().Matches(sourceToken))
            {
                AddToken(vector, part.Value.ToLowerInvariant(), 1F);
            }
        }

        Normalize(vector);
        return vector;
    }

    private static void AddToken(float[] vector, string token, float weight)
    {
        AddFeature(vector, token, weight);
        if (token.Length < LivingCodemapConstants.MinimumCharacterNgramLength)
        {
            return;
        }

        for (var index = 0; index <= token.Length - LivingCodemapConstants.CharacterNgramLength; index++)
        {
            AddFeature(
                vector,
                token.Substring(index, LivingCodemapConstants.CharacterNgramLength),
                LivingCodemapConstants.CharacterNgramWeight * weight);
        }
    }

    private static void AddFeature(float[] vector, string feature, float weight)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(feature));
        var hash = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
        var index = (int)(hash % (uint)vector.Length);
        var sign = (bytes[4] & 1) == 0 ? 1F : -1F;
        vector[index] += sign * weight;
    }

    private static void Normalize(float[] vector)
    {
        var magnitude = MathF.Sqrt(vector.Sum(value => value * value));
        if (magnitude <= float.Epsilon)
        {
            return;
        }

        for (var index = 0; index < vector.Length; index++)
        {
            vector[index] /= magnitude;
        }
    }

    [GeneratedRegex("[A-Za-z][A-Za-z0-9_]*", RegexOptions.CultureInvariant)]
    private static partial Regex TokenPattern();

    [GeneratedRegex("[A-Z]?[a-z]+|[A-Z]+(?![a-z])|[0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex IdentifierPartPattern();
}
