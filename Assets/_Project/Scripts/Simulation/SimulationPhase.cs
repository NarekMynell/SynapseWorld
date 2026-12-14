namespace SynapseWorld.Simulation
{
    // Systems advance in this order every frame: the world changes, organisms sense it, brains integrate,
    // motor programs read the brains, bodies move, and views catch up.
    public enum SimulationPhase
    {
        Environment = 0,
        Sensing = 1,
        Neural = 2,
        Motor = 3,
        Body = 4,
        Presentation = 5,
    }
}
