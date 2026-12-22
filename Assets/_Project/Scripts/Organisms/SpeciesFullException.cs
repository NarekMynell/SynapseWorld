using System;
using SynapseWorld.Organisms.Configs;

namespace SynapseWorld.Organisms
{
    // The tank already holds as many of a kind as it can.
    public sealed class SpeciesFullException : InvalidOperationException
    {
        public SpeciesFullException(SpeciesDefinition species) : base($"{species.CommonName}: no more than {species.MaxCount} at once")
        {
        }
    }
}
