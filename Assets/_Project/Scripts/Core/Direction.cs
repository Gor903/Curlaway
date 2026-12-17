namespace Curlaway.Core
{
    // Up is +Y so the grid maps onto world space without a flip.
    public enum Direction
    {
        Up = 0,
        Right = 1,
        Down = 2,
        Left = 3,
    }

    public static class DirectionExtensions
    {
        public static int Dx(this Direction d)
        {
            return d == Direction.Right ? 1 : d == Direction.Left ? -1 : 0;
        }

        public static int Dy(this Direction d)
        {
            return d == Direction.Up ? 1 : d == Direction.Down ? -1 : 0;
        }

        public static Direction Opposite(this Direction d)
        {
            return (Direction)(((int)d + 2) % 4);
        }
    }
}
