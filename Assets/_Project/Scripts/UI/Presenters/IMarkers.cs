using SynapseWorld.Organisms;

namespace SynapseWorld.UI.Presenters
{
    // A mark over the view that shows where one animal is. It appears when the animal is picked from the list and
    // fades after a few seconds; nothing is marked otherwise.
    public interface IMarkers
    {
        // Marks the animal for a few seconds.
        void Highlight(IOrganism organism);

        // Marks the animal for as long as it is the one being pointed at in the list.
        void Point(IOrganism organism);
    }
}
