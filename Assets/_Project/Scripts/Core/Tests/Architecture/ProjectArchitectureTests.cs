using NUnit.Framework;
using SynapseWorld.Core.Editor.Architecture;
using SynapseWorld.Core.Proofs;

namespace SynapseWorld.Core.Tests.Architecture
{
    // The project's own code against what a script can tell of the architecture rules. Green is the floor: the design itself is judged
    // by a review, which the report's signals point. A new exception needs a reason the user would accept, and it shows in the report.
    public sealed class ProjectArchitectureTests
    {
        [Test]
        public void CodeFollowsTheArchitectureRules()
        {
            var options = new ArchitectureAuditOptions("SynapseWorld")
                .Allow("no-contract", "SynapseWorld.Neuro.Display.NervousSystemRenderer+Display",
                    "A private nested set of GPU buffers for one animal, created and drawn only by its renderer; no other code can name the type.");

            var report = ArchitectureAudit.Run(options);
            ProofReceipt.Write("architecture", report.IsClean, report.ToString());

            Assert.That(report.IsClean, report.ToString());
        }
    }
}
