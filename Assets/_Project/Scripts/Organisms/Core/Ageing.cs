using SynapseWorld.Organisms.Worm;

namespace SynapseWorld.Organisms.Core
{
    internal sealed class Ageing : IAgeing
    {
        public bool Ages(IOrganism animal) => Aged(animal) is { Ages: true };

        public void LetDayPass(IOrganism animal) => Aged(animal)?.Age(1f);

        private static IAged Aged(IOrganism animal) => (animal as ILivingOrganism)?.Model as IAged;
    }
}
