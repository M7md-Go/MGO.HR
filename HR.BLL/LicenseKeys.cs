using System;

namespace HR.BLL
{
    /// <summary>
    /// Embeds the RSA-2048 PUBLIC key (Modulus + Exponent) whose private half
    /// is held exclusively by the developer. Every licence file is verified
    /// against this key, so a client can never forge, extend or modify a
    /// licence - only the developer's private key can produce a valid
    /// signature. To rotate the key pair: Tools/LicenseManager.ps1
    /// generate-keys, then paste the new Modulus/Exponent here and refresh the
    /// known-good sample in HR.Tests/LicenseTests.cs (the tool prints both).
    /// </summary>
    public static class LicenseKeys
    {
        /// <summary>RSA-2048 modulus (Base64, big-endian) of the developer's signing key.</summary>
        public const string ModulusBase64 =
            "qxDloe5Mt2GoYU8Utt7ZJCQ6WGWt8s/x0vFuV0+r94f1RQVPW5Ob8xH5modUeRW+X5r210sTBe1nkddXrt7qxIF5bXvrRcR2jy+d3h++ZzexdMrB21w0MwxshLaekx1ClnOV7FxgGRj7vThXqupvBLIzqjwDhV9P6p94t8lB9ZNG+QvgDqr/z87T8XF8VpKqZNqQWxiPE7gAuu3n8IObIz9hIV3/JywNKnKLei5bTqF5o8Y4KM0wfqD45EnpCvtw2/uueEBUOmkjFayvqjIoLohi8My+SLQ/GJ3EqgF/N+D2VMWnmcZoKsdnr3WhziM6DRAl0m11BNYa1PO9VtEU6w==";

        /// <summary>RSA public exponent (Base64) - the standard 65537.</summary>
        public const string ExponentBase64 = "AQAB";
    }
}
