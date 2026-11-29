using System;

public enum PrototypeGameState
{
    Playing,
    TrayFull,
    Complete,
    Failed
}

// A turn is resolved in the model before its terminal state is evaluated.
public sealed class GameStateManager
{
    private readonly GameplayPrototypeModel model;
    private readonly Func<bool> canRescue;

    public PrototypeGameState State { get; private set; }

    public GameStateManager(GameplayPrototypeModel model, Func<bool> canRescue = null)
    {
        this.model = model ?? throw new ArgumentNullException(nameof(model));
        this.canRescue = canRescue;
        State = PrototypeGameState.Playing;
    }

    public bool TrySelect(GameplayPrototypeModel.Tile tile)
    {
        if (State != PrototypeGameState.Playing || !model.TrySelect(tile))
            return false;

        Evaluate();
        return true;
    }

    public bool TryUndo()
    {
        if ((State != PrototypeGameState.Playing && State != PrototypeGameState.TrayFull) ||
            !model.TryUndo()) return false;
        Evaluate();
        return true;
    }

    public bool TryShuffle(Random random)
    {
        return State == PrototypeGameState.Playing && model.TryShuffle(random);
    }

    public bool TryReserve()
    {
        if ((State != PrototypeGameState.Playing && State != PrototypeGameState.TrayFull) ||
            !model.TryReserve()) return false;
        Evaluate();
        return true;
    }

    public bool TryReturnReserved(int index)
    {
        if (State != PrototypeGameState.Playing || !model.TryReturnReserved(index))
            return false;
        Evaluate();
        return true;
    }

    public void DeclineRescue()
    {
        if (State == PrototypeGameState.TrayFull)
            State = PrototypeGameState.Failed;
    }

    private void Evaluate()
    {
        if (model.RemainingTileCount == 0 && model.Tray.Count == 0 &&
            model.ReservedTiles.Count == 0)
            State = PrototypeGameState.Complete;
        else if (model.Tray.Count >= GameplayPrototypeModel.TrayCapacity)
            State = canRescue != null && canRescue()
                ? PrototypeGameState.TrayFull : PrototypeGameState.Failed;
        else
            State = PrototypeGameState.Playing;
    }

    public void Retry()
    {
        model.Reset();
        State = PrototypeGameState.Playing;
    }
}
