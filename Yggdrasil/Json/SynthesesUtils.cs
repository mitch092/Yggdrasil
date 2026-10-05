using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Yggdrasil.Json
{
    public static class SynthesesUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.computed.Syntheses.json";
        public sealed record SynthesisRaw(string Result, string? Parent1, string? Parent2, string? GrandParent1A, string? GrandParent1B, string? GrandParent2A, string? GrandParent2B);
        public static List<SynthesisRaw> GetRawSynths() => JsonUtils.GetJsonObject<List<SynthesisRaw>>(ResourcePath) ?? [];

        public abstract record Synthesis;
        public sealed record BinarySynth(string Result, string Parent1, string Parent2) : Synthesis;
        public sealed record QuadSynth(string Result, string Parent1, string Parent2, string Parent3, string Parent4) : Synthesis;

        public static IEnumerable<Synthesis> GetSynths(this IEnumerable<SynthesisRaw> synths) 
        {
            foreach (var synth in synths) 
            {
                if (!string.IsNullOrWhiteSpace(synth.Parent1) && !string.IsNullOrWhiteSpace(synth.Parent2))
                {
                    yield return new BinarySynth(synth.Result, synth.Parent1, synth.Parent2);
                }
                else if (!string.IsNullOrWhiteSpace(synth.GrandParent1A) && 
                    !string.IsNullOrWhiteSpace(synth.GrandParent1B) && 
                    !string.IsNullOrWhiteSpace(synth.GrandParent2A) && 
                    !string.IsNullOrWhiteSpace(synth.GrandParent2B)) 
                {
                    yield return new QuadSynth(synth.Result, synth.GrandParent1A, synth.GrandParent1B, synth.GrandParent2A, synth.GrandParent2B);
                }
            }
        }

        public static IEnumerable<Synthesis> GetSynths() => GetRawSynths().GetSynths();
    }
}
