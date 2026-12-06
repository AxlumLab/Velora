// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

//

// 
//
// Description: DecoderFallbackWithFailureFlag is used when the developer wants Encoding.GetChars() method to fail
//              without throwing an exception when decoding cannot be performed.
//  Usage pattern is:
//      DecoderFallbackWithFailureFlag fallback = new DecoderFallbackWithFailureFlag();
//      Encoding e = Encoding.GetEncoding(codePage, EncoderFallback.ExceptionFallback, fallback);
//      e.GetChars(bytesToDecode);
//      if (fallback.HasFailed)
//      {
//          // Perform fallback and reset the failure flag.
//          fallback.HasFailed = false;
//      }
//
//  
//
//

using System.Text;

namespace MS.Internal;

internal class DecoderFallbackWithFailureFlag : DecoderFallback
{
    public override int MaxCharCount => 0;

    public bool HasFailed { get; set; }

    public override DecoderFallbackBuffer CreateFallbackBuffer()
    {
        return new FallbackBuffer(this);
    }

    private class FallbackBuffer : DecoderFallbackBuffer
    {
        private readonly DecoderFallbackWithFailureFlag _parent;

        public FallbackBuffer(DecoderFallbackWithFailureFlag parent)
        {
            _parent = parent;
        }

        public override int Remaining => 0;

        public override bool Fallback(byte[] bytesUnknown, int index)
        {
            _parent.HasFailed = true;
            return false;
        }

        public override char GetNextChar()
        {
            return (char)0;
        }

        public override bool MovePrevious()
        {
            return false;
        }
    }
}