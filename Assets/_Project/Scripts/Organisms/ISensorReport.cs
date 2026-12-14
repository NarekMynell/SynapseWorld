using System.Collections.Generic;

namespace SynapseWorld.Organisms
{
    public interface ISensorReport
    {
        IReadOnlyList<SensorReading> Readings { get; }
    }
}
