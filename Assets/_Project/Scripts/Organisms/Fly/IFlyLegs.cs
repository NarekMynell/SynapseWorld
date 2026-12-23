using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // The legs of a fly of a given size, mm, about the centre of its thorax: 0..2 the left ones from front to hind, 3..5 the
    // right ones.
    public interface IFlyLegs
    {
        float Size { get; }

        // The last four segments of the foot, down to the claws.
        float Toes(int leg);

        // How far from its hip a foot can stand without the leg being stretched straight.
        float Reach(int leg);

        // Where a leg joins the thorax.
        Vector3 Hip(int leg);

        // The lower end of the coxa in a standing fly: the coxae hang inward under the thorax, and the leg goes out from there.
        Vector3 Knuckle(int leg);

        // Where the foot of a standing fly rests, on the plane of the substrate.
        Vector3 FootRest(int leg);
    }
}
