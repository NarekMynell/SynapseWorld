namespace SynapseWorld.Neuro.Display
{
    public interface INervousSystemRenderer
    {
        void Show(INeuralDisplaySubject subject);

        void Hide(INeuralDisplaySubject subject);

        bool IsShown(INeuralDisplaySubject subject);
    }
}
