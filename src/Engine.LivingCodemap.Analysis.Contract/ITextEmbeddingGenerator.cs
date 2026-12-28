namespace LivingCodemap.Engine.Analysis.Contract;

public interface ITextEmbeddingGenerator
{
    int Dimensions { get; }

    float[] Generate(string text);
}
