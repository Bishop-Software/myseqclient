using System.Windows.Forms;
using myseq;
using NUnit.Framework;

namespace MySEQ.Tests
{
    [SetUpFixture]
    public class TestSetUp
    {
        /// <summary>The client does this before it creates a window. With another font, the windows change size.</summary>
        [OneTimeSetUp]
        public void UseTheFontOfTheClient() => Application.SetDefaultFont(Program.DefaultFont);
    }
}
