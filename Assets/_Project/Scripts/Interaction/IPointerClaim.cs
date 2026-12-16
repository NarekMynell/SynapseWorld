namespace SynapseWorld.Interaction
{
    // Whether the button that is down now belongs to something in the tank (a thing being carried, a probe being held)
    // and not to the view.
    internal interface IPointerClaim
    {
        bool IsClaimed { get; }
    }
}
