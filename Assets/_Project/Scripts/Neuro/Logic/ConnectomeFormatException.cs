using System;

namespace SynapseWorld.Neuro.Logic
{
    public sealed class ConnectomeFormatException : Exception
    {
        public ConnectomeFormatException(string message, Exception cause = null) : base(message, cause)
        {
        }
    }
}
