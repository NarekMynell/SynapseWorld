using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // How a fly holds the parts of its body that do not carry it.
    public struct FlyBearing
    {
        // Each wing, 0 folded over the back .. 1 held straight out to the side.
        public float LeftWing, RightWing;

        // 0..1, how strongly a wing that is out beats for the song.
        public float Song;

        // How far the abdomen is bent under the body and to the right, degrees from its base to its tip.
        public float Curl, Sway;

        // 0..1, how far the end of the abdomen is put out: the ovipositor of the female, the organ of the male.
        public float Tip;

        // The head on its neck: to the right and down, degrees.
        public Vector2 Head;

        // 0..1, how fully the front legs are lifted off the ground.
        public float Reaching;

        // 0..1, how far the proboscis is put out at another fly.
        public float Lick;
    }
}
