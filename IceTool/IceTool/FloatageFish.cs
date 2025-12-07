public class FloatageFish
{
    public static byte[] decrypt_block(byte[] data_block, uint length, uint key)
    {
        return FloatageFish.decrypt_block(data_block, length, key, 16 /*0x10*/);
    }

    public static byte[] decrypt_block(byte[] data_block, uint length, uint key, int shift)
    {
        byte num = (byte)(((int)(key >> shift) ^ (int)key) & (int)byte.MaxValue);
        byte[] numArray = new byte[(int)length];
        for (uint index = 0; index < length; ++index)
            numArray[(int)index] = data_block[(int)index] == (byte)0 || (int)data_block[(int)index] == (int)num ? data_block[(int)index] : (byte)((uint)data_block[(int)index] ^ (uint)num);
        return numArray;
    }
}
