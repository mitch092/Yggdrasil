using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.Tasks;
using MudBlazor;
using MudBlazor.Services;
using WebApp.Services;

namespace WebApp
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebAssemblyHostBuilder.CreateDefault(args);
            builder.RootComponents.Add<App>("#app");
            builder.RootComponents.Add<HeadOutlet>("head::after");

            builder.Services.AddMudServices(config =>
            {
                config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomCenter;
                config.SnackbarConfiguration.MaxDisplayedSnackbars = 1;
                config.SnackbarConfiguration.VisibleStateDuration = 5000;
                // Left unset, a snack bar with a button stays until someone presses it. Ours offer Undo, which the Plan panel has as well, so they may go.
                config.SnackbarConfiguration.RequireInteraction = false;
                config.SnackbarConfiguration.ShowTransitionDuration = 150;
                config.SnackbarConfiguration.HideTransitionDuration = 150;
                config.SnackbarConfiguration.ShowCloseIcon = false;
                config.SnackbarConfiguration.HideIcon = true;
                config.SnackbarConfiguration.MaximumOpacity = 100;
            });

            // One of each for the whole app: there is one player, one Solver and one page.
            builder.Services.AddSingleton<Browser>();
            builder.Services.AddSingleton<SolverClient>();
            builder.Services.AddSingleton<PlannerEngine>();
            builder.Services.AddSingleton<AppState>();

            await builder.Build().RunAsync();
        }
    }
}
