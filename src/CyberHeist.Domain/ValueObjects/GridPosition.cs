using CyberHeist.Domain.Enums;

namespace CyberHeist.Domain.ValueObjects;

public readonly record struct GridPosition(int X, int Y)
{
    public int ManhattanDistance(GridPosition other) =>
        Math.Abs(X - other.X) + Math.Abs(Y - other.Y);

    public GridPosition Move(Direction direction) => direction switch
    {
        Direction.Up => new GridPosition(X, Y - 1),
        Direction.Down => new GridPosition(X, Y + 1),
        Direction.Left => new GridPosition(X - 1, Y),
        Direction.Right => new GridPosition(X + 1, Y),
        _ => this
    };

    public override string ToString() => $"({X}, {Y})";
}
