using SynapseWorld.Organisms.Ciona;
using SynapseWorld.Organisms.Fly;
using SynapseWorld.Organisms.Platynereis;
using SynapseWorld.Organisms.Worm;

namespace SynapseWorld.Organisms.Core
{
    internal interface IOrganismViewFactory
    {
        IOrganismView CreateWorm(IWormPose pose);

        IOrganismView CreateMaleWorm(IMaleWormPose pose);

        IOrganismView CreateFly(IFlyPose pose);

        IOrganismView CreateMaleFly(IFlyPose pose);

        IOrganismView CreateCiona(ICionaPose pose);

        IOrganismView CreatePlatynereis(IPlatynereisPose pose);
    }
}
