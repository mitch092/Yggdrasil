using System;
using System.Collections.Generic;
using System.Text;
using Yggdrasil.Json;
using static Yggdrasil.Main.GameDataUtils;

namespace Yggdrasil.Main
{
    public static class SolverUtils
    {
        public abstract record GameAction;
        public sealed record ScoutAction(Monster Monster);
        public sealed record SynthAction(Synthesis Synthesis);

        public sealed record GameActionHistory(GameAction GameAction, GameActionHistory? PreviousGameAction);

        
    }
}
