using System.Collections.Generic;

namespace Yggdrasil.Json
{
    public static class SynthesesJsonUtils
    {
        public const string ResourcePath = "Yggdrasil.Data.computed.Syntheses.json";
        public sealed record SynthesisRawJson(string Result, string? Parent1, string? Parent2, string? GrandParent1A, string? GrandParent1B, string? GrandParent2A, string? GrandParent2B);
        public static List<SynthesisRawJson> GetSynthesesRawJson() => JsonUtils.GetJsonObject<List<SynthesisRawJson>>(ResourcePath) ?? [];

        public abstract record FusionJson;
        public sealed record ParentFusionJson(string Result, string Parent1, string Parent2) : FusionJson;
        public sealed record GrandparentFusionJson(string Result, string Parent1, string Parent2, string Parent3, string Parent4) : FusionJson;

        public static IEnumerable<FusionJson> GetSynthesesJson(this IEnumerable<SynthesisRawJson> synths) 
        {
            foreach (var synth in synths) 
            {
                if (!string.IsNullOrWhiteSpace(synth.Parent1) && !string.IsNullOrWhiteSpace(synth.Parent2))
                {
                    yield return new ParentFusionJson(synth.Result, synth.Parent1, synth.Parent2);
                }
                else if (!string.IsNullOrWhiteSpace(synth.GrandParent1A) && 
                    !string.IsNullOrWhiteSpace(synth.GrandParent1B) && 
                    !string.IsNullOrWhiteSpace(synth.GrandParent2A) && 
                    !string.IsNullOrWhiteSpace(synth.GrandParent2B)) 
                {
                    yield return new GrandparentFusionJson(synth.Result, synth.GrandParent1A, synth.GrandParent1B, synth.GrandParent2A, synth.GrandParent2B);
                }
            }
        }

        public static IEnumerable<FusionJson> GetSynths() => GetSynthesesRawJson().GetSynthesesJson();
    }
}
