namespace SynapseWorld.Habitat.Items
{
    // A loose thing under gravity: it is followed each frame until it has come to rest.
    internal interface IMovingProp
    {
        // Carries the thing's drawing to where physics has put it. True once it has settled and been parked.
        bool Follow();
    }
}
