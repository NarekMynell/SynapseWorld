using System;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Organisms.Core
{
    internal interface ILivingOrganism : IOrganism, IDisposable
    {
        INeuralNetwork Network { get; }

        IOrganismModel Model { get; }

        IOrganismView View { get; }
    }
}
