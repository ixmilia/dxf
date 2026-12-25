using System;

namespace IxMilia.Dxf
{
    internal static class DxfHelpers
    {
        public static void SetFlag(ref int flags, int mask)
        {
            flags |= mask;
        }

        public static void ClearFlag(ref int flags, int mask)
        {
            flags &= ~mask;
        }

        public static bool GetFlag(int flags, int mask)
        {
            return (flags & mask) != 0;
        }

        public static void SetFlag(bool value, ref int flags, int mask)
        {
            if (value) SetFlag(ref flags, mask);
            else ClearFlag(ref flags, mask);
        }

        public static byte GetByte(int value, int byt)
        {
            if (byt < 0 || byt > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(byt), "Byte index must be between 0 and 3.");
            }

            var raw = value >> (byt * 8);
            var result = raw & 0xFF;
            return (byte)result;
        }

        public static int WithByte(int initialValue, int byt, byte newValue)
        {
            if (byt < 0 || byt > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(byt), "Byte index must be between 0 and 3.");
            }
            var mask = ~(0xFF << (byt * 8));
            var clearedValue = initialValue & mask;
            var newValueShifted = newValue << (byt * 8);
            return clearedValue | newValueShifted;
        }
    }
}
