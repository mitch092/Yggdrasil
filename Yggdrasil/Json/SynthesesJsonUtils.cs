using System.Collections.Generic;

namespace Yggdrasil.Json
{
    public static class SynthesesJsonUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.computed.Syntheses.json";
        public sealed record SynthesisRawJson(string Result, string? Parent1, string? Parent2, string? GrandParent1A, string? GrandParent1B, string? GrandParent2A, string? GrandParent2B);
        public static List<SynthesisRawJson> GetSynthesesRawJson() => JsonUtils.GetJsonObject<List<SynthesisRawJson>>(ResourcePath) ?? [];

        public abstract record SynthesisJson;
        public sealed record ParentSynthesisJson(string Result, string Parent1, string Parent2) : SynthesisJson;
        public sealed record GrandparentSynthesisJson(string Result, string Parent1, string Parent2, string Parent3, string Parent4) : SynthesisJson;

        public static IEnumerable<SynthesisJson> GetSynthesesJson(this IEnumerable<SynthesisRawJson> synths) 
        {
            foreach (var synth in synths) 
            {
                if (!string.IsNullOrWhiteSpace(synth.Parent1) && !string.IsNullOrWhiteSpace(synth.Parent2))
                {
                    yield return new ParentSynthesisJson(synth.Result, synth.Parent1, synth.Parent2);
                }
                else if (!string.IsNullOrWhiteSpace(synth.GrandParent1A) && 
                    !string.IsNullOrWhiteSpace(synth.GrandParent1B) && 
                    !string.IsNullOrWhiteSpace(synth.GrandParent2A) && 
                    !string.IsNullOrWhiteSpace(synth.GrandParent2B)) 
                {
                    yield return new GrandparentSynthesisJson(synth.Result, synth.GrandParent1A, synth.GrandParent1B, synth.GrandParent2A, synth.GrandParent2B);
                }
            }
        }

        public static IEnumerable<SynthesisJson> GetSynths() => GetSynthesesRawJson().GetSynthesesJson();
    }
}
