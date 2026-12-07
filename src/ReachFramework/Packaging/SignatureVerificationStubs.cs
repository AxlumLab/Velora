namespace System.IO.Packaging
{
    public partial class SignatureVerificationEventArgs : System.EventArgs
    {
        internal SignatureVerificationEventArgs()
        {
            throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
        }

        public System.IO.Packaging.PackageDigitalSignature Signature
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }

        public System.IO.Packaging.VerifyResult VerifyResult
        {
            get
            {
                throw new global::System.PlatformNotSupportedException("Velora native implementation is not available for this operation.");
            }
        }
    }
}
