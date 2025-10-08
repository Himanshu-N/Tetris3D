// Assets/Scripts/IMovable.cs
public interface IMovable
{
    // Move the active object instantly one grid unit left/right (direction -1 or +1)
    void MoveHorizontalInstant(int direction);

    // (Optional) if you want rotation via interface as well:
    // void Rotate90();
}
