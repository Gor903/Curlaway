using Curlaway.Core;
using NUnit.Framework;

namespace Curlaway.Tests.Core
{
    public class CoreIsolationTests
    {
        // Core must stay engine-free so rules, solver and generator run without Unity.
        [Test]
        public void CoreDoesNotReferenceUnity()
        {
            foreach (var reference in typeof(Board).Assembly.GetReferencedAssemblies())
                StringAssert.DoesNotStartWith("Unity", reference.Name);
        }
    }
}
