using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // The flies of the tank, for one another.
    internal interface IFlyCompany
    {
        IReadOnlyList<IFlyBody> Flies { get; }

        void Join(IFlyBody fly);

        void Leave(IFlyBody fly);

        // The loudest song at a place, as the speed of the air there, mm/s, with its carrier, Hz. A fly does not hear itself.
        float SongAt(Vector3 point, IFlyBody listener, out float carrier);
    }
}
