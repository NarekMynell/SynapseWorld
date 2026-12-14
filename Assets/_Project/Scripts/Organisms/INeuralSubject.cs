using System.Collections.Generic;
using SynapseWorld.Neuro.Display;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Organisms
{
    public interface INeuralSubject
    {
        INeuralNetwork Network { get; }

        IReadOnlyList<NeuralChannel> Channels { get; }

        INeuralDisplaySubject Display { get; }
    }
}
