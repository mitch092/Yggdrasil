using System;
using Microsoft.AspNetCore.Components;
using WebApp.Services;

namespace WebApp.Components
{
    /// <summary>
    /// A component that shows something of the AppState, and is drawn again whenever that changes.
    /// </summary>
    public abstract class StateComponent : ComponentBase, IDisposable
    {
        [Inject]
        protected AppState State { get; set; } = default!;

        protected override void OnInitialized() => State.Changed += OnStateChanged;

        private void OnStateChanged() => _ = InvokeAsync(StateHasChanged);

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                State.Changed -= OnStateChanged;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
    }
}
