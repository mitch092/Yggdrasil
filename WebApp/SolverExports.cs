using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using WebApp.Services;

namespace WebApp
{
    /// <summary>
    /// What the solver's web worker calls (see wwwroot/js/solver-worker.js).
    /// The worker starts a .NET runtime of its own, so nothing here shares memory with the page: requests and answers cross as json text.
    /// </summary>
    [SupportedOSPlatform("browser")]
    public static partial class SolverExports
    {
        /// <summary>
        /// Solves a PlannerUtils.PlanRequest and returns the PlannerUtils.PlanResponse, both as json.
        /// </summary>
        [JSExport]
        public static string Plan(string requestJson) => SolverHost.Plan(requestJson);

        /// <summary>
        /// Builds what the Solver needs for a game and a progress level, so that the first real request does not have to wait for it.
        /// Returns how long that took, in milliseconds.
        /// </summary>
        [JSExport]
        public static int Prepare(int game, int progressLevel) => SolverHost.Prepare(game, progressLevel);
    }
}
