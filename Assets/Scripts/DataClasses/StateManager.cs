using System;

namespace Pulsar.DataClasses
{
/// <summary>
/// Static class for tracking the state of the game.
/// Classes that are interested in knowing when the state changes can subscribe
/// to the GameStateChanged event.
/// See <see cref="GameState"/> for all possible states.
/// </summary>
public static class StateManager
{
    public static event Action<GameState> GameStateChanged;

    public static GameState CurrentState { get; private set; }
        = GameState.Loading;

    public static void SetCurrentState(GameState newState)
    {
        CurrentState = newState;
        GameStateChanged?.Invoke(CurrentState);
    }
}
}
