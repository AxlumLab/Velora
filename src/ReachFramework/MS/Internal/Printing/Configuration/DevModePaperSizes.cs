// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

/*++
All rights reserved.

--*/

namespace MS.Internal.Printing.Configuration
{
    internal static class DevModePaperSizes
    {
        public static bool IsCustom(short paperSizeCode)
        {
            return paperSizeCode >= DMPAPER_USER;
        }

        public const short DMPAPER_LETTER = 0x0001;

        public const short DMPAPER_LEGAL = 0x0005;

        public const short DMPAPER_LEGAL_EXTRA = 0x0033;

        public const short DMPAPER_9X11 = 0x002C;

        public const short DMPAPER_10X11 = 0x002D;

        public const short DMPAPER_10X14 = 0x0010;

        public const short DMPAPER_11X17 = 0x0011;

        public const short DMPAPER_12X11 = 0x005A;

        public const short DMPAPER_A_PLUS = 0x0039;

        public const short DMPAPER_A2 = 0x0042;

        public const short DMPAPER_A3 = 0x0008;

        public const short DMPAPER_A3_EXTRA = 0x003F;

        public const short DMPAPER_A3_ROTATED = 0x004C;

        public const short DMPAPER_A4 = 0x0009;

        public const short DMPAPER_A4_EXTRA = 0x0035;

        public const short DMPAPER_A4_ROTATED = 0x004D;

        public const short DMPAPER_A4SMALL = 0x000A;

        public const short DMPAPER_A4_PLUS = 0x003C;

        public const short DMPAPER_A5 = 0x000B;

        public const short DMPAPER_A5_EXTRA = 0x0040;

        public const short DMPAPER_A5_ROTATED = 0x004E;

        public const short DMPAPER_A6 = 0x0046;

        public const short DMPAPER_A6_ROTATED = 0x0053;

        public const short DMPAPER_B4 = 0x000C;

        public const short DMPAPER_B_PLUS = 0x003A;

        public const short DMPAPER_B4_JIS_ROTATED = 0x004F;

        public const short DMPAPER_B5 = 0x000D;

        public const short DMPAPER_B5_JIS_ROTATED = 0x0050;

        public const short DMPAPER_B6_JIS = 0x0058;

        public const short DMPAPER_B6_JIS_ROTATED = 0x0059;

        public const short DMPAPER_CSHEET = 0x0018;

        public const short DMPAPER_JAPANESE_POSTCARD = 0x002B;

        public const short DMPAPER_DBL_JAPANESE_POSTCARD = 0x0045;

        public const short DMPAPER_DBL_JAPANESE_POSTCARD_ROTATED = 0x0052;

        public const short DMPAPER_DSHEET = 0x0019;

        public const short DMPAPER_ENV_9 = 0x0013;

        public const short DMPAPER_ENV_10 = 0x0014;

        public const short DMPAPER_ENV_11 = 0x0015;

        public const short DMPAPER_ENV_12 = 0x0016;

        public const short DMPAPER_ENV_14 = 0x0017;

        public const short DMPAPER_ENV_C5 = 0x001C;

        public const short DMPAPER_ENV_C3 = 0x001D;

        public const short DMPAPER_ENV_C4 = 0x001E;

        public const short DMPAPER_ENV_C6 = 0x001F;

        public const short DMPAPER_ENV_C65 = 0x0020;

        public const short DMPAPER_ENV_B4 = 0x0021;

        public const short DMPAPER_ENV_B5 = 0x0022;

        public const short DMPAPER_ENV_B6 = 0x0023;

        public const short DMPAPER_ENV_DL = 0x001B;

        public const short DMPAPER_ENV_ITALY = 0x0024;

        public const short DMPAPER_ENV_MONARCH = 0x0025;

        public const short DMPAPER_ENV_PERSONAL = 0x0026;

        public const short DMPAPER_ESHEET = 0x001A;

        public const short DMPAPER_EXECUTIVE = 0x0007;

        public const short DMPAPER_FANFOLD_US = 0x0027;

        public const short DMPAPER_FANFOLD_STD_GERMAN = 0x0028;

        public const short DMPAPER_FANFOLD_LGL_GERMAN = 0x0029;

        public const short DMPAPER_FOLIO = 0x000E;

        public const short DMPAPER_JAPANESE_POSTCARD_ROTATED = 0x0051;

        public const short DMPAPER_JENV_CHOU3 = 0x0049;

        public const short DMPAPER_JENV_CHOU3_ROTATED = 0x0056;

        public const short DMPAPER_JENV_CHOU4 = 0x004A;

        public const short DMPAPER_JENV_CHOU4_ROTATED = 0x0057;

        public const short DMPAPER_JENV_KAKU2 = 0x0047;

        public const short DMPAPER_JENV_KAKU2_ROTATED = 0x0054;

        public const short DMPAPER_JENV_KAKU3 = 0x0048;

        public const short DMPAPER_JENV_KAKU3_ROTATED = 0x0055;

        public const short DMPAPER_JENV_YOU4 = 0x005B;

        public const short DMPAPER_JENV_YOU4_ROTATED = 0x005C;

        public const short DMPAPER_LEDGER = 0x0004;

        public const short DMPAPER_LETTER_EXTRA = 0x0032;

        public const short DMPAPER_LETTER_ROTATED = 0x004B;

        public const short DMPAPER_LETTERSMALL = 0x0002;

        public const short DMPAPER_NOTE = 0x0012;

        public const short DMPAPER_P16K = 0x005D;

        public const short DMPAPER_P16K_ROTATED = 0x006A;

        public const short DMPAPER_P32K = 0x005E;

        public const short DMPAPER_P32K_ROTATED = 0x006B;

        public const short DMPAPER_P32KBIG = 0x005F;

        public const short DMPAPER_P32KBIG_ROTATED = 0x006C;

        public const short DMPAPER_PENV_1 = 0x0060;

        public const short DMPAPER_PENV_1_ROTATED = 0x006D;

        public const short DMPAPER_PENV_2 = 0x0061;

        public const short DMPAPER_PENV_2_ROTATED = 0x006E;

        public const short DMPAPER_PENV_3 = 0x0062;

        public const short DMPAPER_PENV_3_ROTATED = 0x006F;

        public const short DMPAPER_PENV_4 = 0x0063;

        public const short DMPAPER_PENV_4_ROTATED = 0x0070;

        public const short DMPAPER_PENV_5 = 0x0064;

        public const short DMPAPER_PENV_5_ROTATED = 0x0071;

        public const short DMPAPER_PENV_6 = 0x0065;

        public const short DMPAPER_PENV_6_ROTATED = 0x0072;

        public const short DMPAPER_PENV_7 = 0x0066;

        public const short DMPAPER_PENV_7_ROTATED = 0x0073;

        public const short DMPAPER_PENV_8 = 0x0067;

        public const short DMPAPER_PENV_8_ROTATED = 0x0074;

        public const short DMPAPER_PENV_9 = 0x0068;

        public const short DMPAPER_PENV_9_ROTATED = 0x0075;

        public const short DMPAPER_PENV_10 = 0x0069;

        public const short DMPAPER_PENV_10_ROTATED = 0x0076;

        public const short DMPAPER_QUARTO = 0x000F;

        public const short DMPAPER_STATEMENT = 0x0006;

        public const short DMPAPER_TABLOID = 0x0003;

        public const short DMPAPER_TABLOID_EXTRA = 0x0034;

        private const short DMPAPER_USER = 0x0100;
    }
}