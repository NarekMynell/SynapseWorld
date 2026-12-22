namespace SynapseWorld.Organisms.Worm
{
    // The eggs on the ground as what hatches from them.
    internal interface IEggClutch
    {
        // The next egg, looked for from the given place among them on, that was fertilised at least this long ago, seconds at
        // 20 C.
        bool TryFindDue(float age, int from, out int place, out LaidEgg egg);

        // Takes the egg of that number away, if it is still there.
        void Remove(int number);
    }
}
