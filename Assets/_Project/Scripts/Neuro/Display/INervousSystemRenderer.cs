namespace SynapseWorld.Neuro.Display
{
    public interface INervousSystemRenderer
    {
        // What of the nervous system is drawn: the cell bodies, the nerve fibres, or both.
        bool ShowCells { get; set; }

        bool ShowFibres { get; set; }

        void Show(INeuralDisplaySubject subject);

        void Hide(INeuralDisplaySubject subject);

        bool IsShown(INeuralDisplaySubject subject);
    }
}
