using System;

namespace HR.BLL
{
    /// <summary>
    /// Embeds the RSA-2048 PUBLIC key (Modulus + Exponent) whose private half
    /// is held exclusively by the developer. Every licence file is verified
    /// against this key, so a client can never forge, extend or modify a
    /// licence - only the developer's private key can produce a valid
    /// signature. Licence issuing and key rotation live in the standalone
    /// developer tool LicenseStudio (never inside this application): generate
    /// a new pair there, paste the new Modulus/Exponent here and refresh the
    /// known-good sample in HR.Tests/LicenseTests.cs (the tool prints both).
    /// </summary>
    public static class LicenseKeys
    {
        /// <summary>RSA-2048 modulus (Base64, big-endian) of the developer's signing key.</summary>
        public const string ModulusBase64 =
            "0D41aMiW1UlXFxQsUOqzh+T/OhcIszhpkZop7VWADhggP/OsKljb4oI2mC2ViDY6Zt/YZUBI/kHBS0z5BOgB79Vip8YDgE7Mp60H5+8DsWFOgJlqxJT0Dzuq0QxrFyzHBOYqDjfyG2Ytcyb86hUrBQNd/gP6vZoyPsYgq7oxfTRSMauG/S/C1eq1N9EsdBpmjT2nxqKVDArswQWq/MxYEe9NZKurmPcHqDert6jymlyJEnoVKhIklQpiWGAgKEMM1XCxpQjhRlf3twJpthLksgr5Q9+4s2PSTauNmGvrnaXnR2AOAD50mBaUD9i/uyfyO+G1PKVbgLFCqGUvbdlVeQ==";

        /// <summary>RSA public exponent (Base64) - the standard 65537.</summary>
        public const string ExponentBase64 = "AQAB";
    }
}
