namespace Baghchal.Core
{
    /// <summary>
    /// Goat placement vs. free movement. Derived from GameState.GoatsToPlace
    /// rather than stored separately, so it can never drift out of sync.
    /// </summary>
    public enum GamePhase
    {
        Placement,
        Movement
    }
}
