namespace SynapseWorld.Interaction.Messages
{
    public readonly struct NoticeRaised
    {
        public NoticeRaised(string text, bool isProblem)
        {
            Text = text;
            IsProblem = isProblem;
        }

        public string Text { get; }

        public bool IsProblem { get; }
    }
}
