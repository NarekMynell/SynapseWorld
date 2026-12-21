namespace SynapseWorld.Organisms.Worm
{
    // How hard a worm's body is to press into, in the units of its own drag: the drag across a millimetre of body
    // moving a millimetre a second on wet ground is 1.
    internal static class WormContact
    {
        // Push back per millimetre of overlap. A crawling worm that is held still pushes with about 0.1, so a body in its
        // way gives by a few micrometres.
        public const float Stiffness = 30f;
        // The push at which the end of a body stops pressing against another body and slips over it instead, and which
        // an end that runs into something feels as a full touch.
        public const float GiveWay = 0.04f;
        // The share of its own width that a body keeps clear of stones and stems.
        public const float Girth = 0.8f;
    }
}
