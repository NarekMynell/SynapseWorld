namespace SynapseWorld.Simulation
{
    // Systems advance in this order every frame: the world changes, organisms sense it, brains integrate,
    // motor programs read the brains, bodies move, bodies that touch settle against each other, and views catch up.
    public enum SimulationPhase
    {
        Environment = 0,
        Sensing = 1,
        Neural = 2,
        Motor = 3,
        Body = 4,
        Mechanics = 5,
        Presentation = 6,
    }
}
