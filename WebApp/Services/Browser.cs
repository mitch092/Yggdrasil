using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace WebApp.Services
{
    /// <summary>
    /// The few things that the app asks of the browser directly (see wwwroot/js/app.js).
    /// None of them is worth failing over: if a call does not work, the app goes on without it.
    /// </summary>
    public sealed class Browser(IJSRuntime js)
    {
        // In WebAssembly the JS runtime is in the same process, so these small calls are made without awaiting them.
        private readonly IJSInProcessRuntime js = (IJSInProcessRuntime)js;

        /// <summary>
        /// Reads from localStorage, where the app keeps what the player entered. Null if there is nothing, or if storage is switched off.
        /// </summary>
        public string? StorageGet(string key)
        {
            try
            {
                return js.Invoke<string?>("yggdrasil.storageGet", key);
            }
            catch (JSException)
            {
                return null;
            }
        }

        /// <summary>
        /// Writes to localStorage. Storage can be switched off or full, and then nothing is kept.
        /// </summary>
        public void StorageSet(string key, string value) => Call("yggdrasil.storageSet", key, value);

        /// <summary>
        /// Whether the page is showing its dark theme. Before the app starts, that is the player's saved choice or else the device's preference.
        /// </summary>
        public bool IsDark()
        {
            try
            {
                return js.Invoke<bool>("yggdrasil.isDark");
            }
            catch (JSException)
            {
                return false;
            }
        }

        public void SetDark(bool dark) => Call("yggdrasil.setDark", dark);

        /// <summary>
        /// Tells the page that a sheet has opened over it: the page stops scrolling, and the keyboard focus moves into the sheet and stays there.
        /// The focus goes to the element in the sheet that is marked data-autofocus, where typing is likely (a device with a mouse);
        /// on a touch screen that would cover half of the sheet with a keyboard, so there it goes to the sheet itself.
        /// </summary>
        public void OpenSheet(ElementReference panel) => Call("yggdrasil.openSheet", panel);

        /// <summary>
        /// Tells the page that the sheet that was opened last has closed. The focus goes back to where it was before.
        /// </summary>
        public void CloseSheet() => Call("yggdrasil.closeSheet");

        /// <summary>
        /// Scrolls the page back to its top.
        /// </summary>
        public void ScrollToTop() => Call("yggdrasil.scrollToTop");

        /// <summary>
        /// Scrolls a list back to its top.
        /// </summary>
        public void ScrollToTop(ElementReference element) => Call("yggdrasil.scrollToTop", element);

        private void Call(string function, params object?[] arguments)
        {
            try
            {
                js.InvokeVoid(function, arguments);
            }
            catch (JSException)
            {
            }
        }
    }
}
