using System.Collections.Generic;
using System.Linq;

namespace Yggdrasil.Json
{
    public static class SynthesesUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.computed.Syntheses.json";
        public sealed record Synthesis(string Result, string? Parent1, string? Parent2, string? GrandParent1A, string? GrandParent1B, string? GrandParent2A, string? GrandParent2B);
        public static readonly List<Synthesis> Syntheses = JsonUtils.GetJsonObject<List<Synthesis>>(ResourcePath) ?? [];

        public sealed record BinarySynth(string Result, string Parent1, string Parent2);
        public static readonly List<BinarySynth> BinarySyntheses = Syntheses
            .Where(x => !string.IsNullOrWhiteSpace(x.Parent1))
            .Where(x => !string.IsNullOrWhiteSpace(x.Parent2))
            .Select(x => new BinarySynth(x.Result, x.Parent1!, x.Parent2!))
            .ToList();

        public sealed record QuadSynth(string Result, string Parent1, string Parent2, string Parent3, string Parent4);
        public static readonly List<QuadSynth> QuadSyntheses = Syntheses
            .Where(x => !string.IsNullOrWhiteSpace(x.GrandParent1A))
            .Where(x => !string.IsNullOrWhiteSpace(x.GrandParent1B))
            .Where(x => !string.IsNullOrWhiteSpace(x.GrandParent2A))
            .Where(x => !string.IsNullOrWhiteSpace(x.GrandParent2B))
            .Select(x => new QuadSynth(x.Result, x.GrandParent1A!, x.GrandParent1B!, x.GrandParent2A!, x.GrandParent2B!))
            .ToList();
    }
}
