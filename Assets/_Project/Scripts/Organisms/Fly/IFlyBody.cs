using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // A fly as another fly meets it: what it sees, touches and hears of it.
    internal interface IFlyBody
    {
        FlySex Sex { get; }

        // The middle of the thorax.
        Vector3 Position { get; }

        Quaternion Rotation { get; }

        IFlyAnatomy Anatomy { get; }

        // On its feet, not in the air.
        bool Grounded { get; }

        // The carrier of the song it sings, Hz, and whether it comes in pulses; zero while it is silent.
        float Song { get; }

        bool SongPulsed { get; }

        // A female as the male that courts her meets her; a male has none.
        IFlyMate Mate { get; }

        // The fly it is joined to in copulation, or none.
        IFlyBody Partner { get; }
    }
}
