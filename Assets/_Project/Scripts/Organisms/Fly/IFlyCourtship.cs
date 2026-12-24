using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // The half of a fly that belongs to its sex: what it senses of other flies and writes into its brain, and what its
    // brain makes it do with wings, abdomen and mouth toward them.
    internal interface IFlyCourtship
    {
        FlySex Sex { get; }

        IFlyMate Mate { get; }

        IFlyBody Partner { get; }

        float Song { get; }

        bool SongPulsed { get; }

        // What it is doing toward another fly, or null when nothing.
        string Behaviour { get; }

        string Condition { get; }

        // Whether what it is doing keeps its feet where they are.
        bool Still { get; }

        // Whether it holds back from walking for a fly that courts it.
        bool Pausing { get; }

        IReadOnlyList<NeuralChannel> Channels { get; }

        // How many readings it reports.
        int Readings { get; }

        // Whose body this is. Before anything else.
        void Bind(IFlyBody self, IFlyPose pose);

        void Sense(float seconds);

        // Reads its neurons and holds wings, abdomen and mouth as they say.
        void Act(float seconds, ref FlyBearing bearing);

        // Joined to another fly so that its body is carried: where it is, and where its six feet hold on.
        bool TryHeld(out Pose body, Vector3[] feet);

        // The song another fly sings as it arrives at a place on this one: speed of the air, mm/s, and carrier, Hz.
        float Hears(Vector3 point, out float carrier);

        void Report(SensorReading[] readings, int first);

        // The fly is taken out of the tank.
        void Leave();
    }
}
