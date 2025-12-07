public class Crc32Alt
{
    private readonly uint[] _table = new uint[256 /*0x0100*/];
    private readonly uint DefaultSeed = uint.MaxValue;

    public Crc32Alt()
    {
        for (uint index1 = 0; index1 < 256U /*0x0100*/; ++index1)
        {
            uint num = index1;
            for (int index2 = 0; index2 < 8; ++index2)
                num = num >> 1 ^ ((num & 1U) > 0U ? 3988292384U : 0U);
            this._table[(int)index1] = num;
        }
    }

    public uint GetCrc32(byte[] data, uint crc = 0)
    {
        int num = 0;
        int length = data.Length;
        crc ^= this.DefaultSeed;
        if (data != null && data.Length != 0)
        {
            for (; length > 0; --length)
                crc = this._table[((int)data[num++] ^ (int)crc) & (int)byte.MaxValue] ^ crc >> 8;
        }
        return crc ^ this.DefaultSeed;
    }
}
