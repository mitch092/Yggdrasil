namespace WebApp.Components
{
    /// <summary>
    /// What the MonsterPicker is for.
    /// </summary>
    public enum PickerMode
    {
        /// <summary>
        /// Picking one Monster: the picker closes as soon as one is chosen.
        /// </summary>
        PickOne,

        /// <summary>
        /// Editing the inventory: every Monster has buttons for one more and one fewer, and the picker stays open.
        /// </summary>
        EditInventory,
    }
}
