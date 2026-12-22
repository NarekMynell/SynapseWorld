namespace SynapseWorld.Interaction
{
    // Chooses how finely the picture is drawn, by how the frames follow one another.
    internal interface IPictureResolution
    {
        // Of the full resolution, along each side of the picture.
        float Share { get; }

        // Takes in a frame: the seconds since the one before it, and those of them the player was at work.
        void Account(float interval, float work);
    }
}
