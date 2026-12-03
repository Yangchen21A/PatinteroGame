using NUnit.Framework;

// Week 15 (AS3): requirement R-PROFILE-01 nickname validation.
public class ProfileValidatorTests
{
    [TestCase("Juan", "Juan")]
    [TestCase("  Maria   Clara ", "Maria Clara")]   // trims and collapses spaces
    [TestCase("Niño_2", "Niño_2")]                  // Filipino letters allowed
    [TestCase("abc", "abc")]                        // boundary: minimum length
    [TestCase("abcdefghijkl", "abcdefghijkl")]      // boundary: maximum length
    public void ValidNames_AreAccepted(string raw, string expected)
    {
        Assert.IsTrue(ProfileValidator.TryValidateName(raw, out string clean, out string error), error);
        Assert.AreEqual(expected, clean);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("    ")]
    [TestCase("ab")]                 // boundary: one below minimum
    [TestCase("abcdefghijklm")]      // boundary: one above maximum
    [TestCase("<script>")]
    [TestCase("drop;table")]
    [TestCase("emoji😀")]
    public void InvalidNames_AreRejectedWithMessage(string raw)
    {
        Assert.IsFalse(ProfileValidator.TryValidateName(raw, out _, out string error));
        Assert.IsFalse(string.IsNullOrEmpty(error));
    }
}
