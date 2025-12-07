using System;
using System.Runtime.InteropServices;

public class Oodle
{
    private const string OOZ_X86 = "ooz.x86.dll";
    private const string OOZ_X64 = "ooz.x64.dll";
    private const string OodleLibraryPath = "oo2core_8_win64_";

    public static Oodle.CompressOptions GetDefaultCompressOpts(int level)
    {
        Oodle.CompressOptions compressOptions1 = Oodle.CompressOptions.GetCompressOptions(0, 0, 0, 262144 /*0x040000*/, 0, 0, 256 /*0x0100*/, 4, 0, 4194304 /*0x400000*/, 1, 0);
        Oodle.CompressOptions compressOptions2 = Oodle.CompressOptions.GetCompressOptions(0, 0, 0, 262144 /*0x040000*/, 0, 0, 256 /*0x0100*/, 2, 0, 4194304 /*0x400000*/, 1, 0);
        Oodle.CompressOptions compressOptions3 = Oodle.CompressOptions.GetCompressOptions(0, 0, 0, 262144 /*0x040000*/, 0, 0, 256 /*0x0100*/, 1, 0, 4194304 /*0x400000*/, 0, 0);
        if (level >= 5)
            return compressOptions1;
        return level < 4 ? compressOptions3 : compressOptions2;
    }

    public static int GetCompressedBufferSizeNeeded(int size)
    {
        return size + 274 * ((size + 262143 /*0x03FFFF*/) / 262144 /*0x040000*/);
    }

    [DllImport("ooz.x86.dll", EntryPoint = "Kraken_Decompress", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Kraken_Decompress32(
      byte[] buffer,
      uint bufferSize,
      byte[] result,
      uint outputBufferSize);

    [DllImport("ooz.x86.dll", EntryPoint = "Compress", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Compress32(
      int compressorId,
      byte[] src_in,
      byte[] dst_in,
      int src_size,
      int compressorLevel,
      IntPtr compressorOptions,
      IntPtr src_window_base,
      IntPtr c_void);

    [DllImport("ooz.x64.dll", EntryPoint = "Kraken_Decompress", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Kraken_Decompress64(
      byte[] buffer,
      uint bufferSize,
      byte[] result,
      uint outputBufferSize);

    [DllImport("ooz.x64.dll", EntryPoint = "Compress", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Compress64(
      int compressorId,
      byte[] src_in,
      byte[] dst_in,
      int src_size,
      int compressorLevel,
      IntPtr compressorOptions,
      IntPtr src_window_base,
      IntPtr c_void);

    public static byte[] Decompress(byte[] input, long decompressedLength)
    {
        byte[] result = new byte[decompressedLength];
        if (IntPtr.Size == 8)
            return Oodle.Kraken_Decompress64(input, (uint)input.Length, result, (uint)decompressedLength) != 0 ? result : (byte[])null;
        if (IntPtr.Size != 4)
            throw new ZamboniException("Could not load ooz. Place ooz.x86.dll and ooz.x64.dll in the same directory.");
        return Oodle.Kraken_Decompress32(input, (uint)input.Length, result, (uint)decompressedLength) != 0 ? result : (byte[])null;
    }

    public static byte[] Compress(byte[] input, Oodle.CompressorLevel level = Oodle.CompressorLevel.Fast)
    {
        Oodle.CompressOptions defaultCompressOpts = Oodle.GetDefaultCompressOpts((int)level);
        IntPtr num = Marshal.AllocHGlobal(Marshal.SizeOf<Oodle.CompressOptions>());
        IntPtr ptr = num;
        Marshal.StructureToPtr<Oodle.CompressOptions>(defaultCompressOpts, ptr, false);
        byte[] array = new byte[Oodle.GetCompressedBufferSizeNeeded(input.Length)];
        int newSize;
        if (IntPtr.Size == 8)
        {
            newSize = Oodle.Compress64(8, input, array, input.Length, (int)level, num, IntPtr.Zero, IntPtr.Zero);
        }
        else
        {
            if (IntPtr.Size != 4)
                throw new ZamboniException("Could not load ooz. Place ooz.x86.dll and ooz.x64.dll in the same directory.");
            newSize = Oodle.Compress32(8, input, array, input.Length, (int)level, num, IntPtr.Zero, IntPtr.Zero);
        }
        Marshal.FreeHGlobal(num);
        Array.Resize<byte>(ref array, newSize);
        return array;
    }

    [DllImport("oo2core_8_win64_", CallingConvention = CallingConvention.Cdecl)]
    private static extern long OodleLZ_GetCompressedBufferSizeNeeded(long bufferSize);

    [DllImport("oo2core_8_win64_", CallingConvention = CallingConvention.Cdecl)]
    private static extern ulong OodleLZ_Compress(
      Oodle.CompressorType codec,
      byte[] buffer,
      long bufferSize,
      byte[] result,
      Oodle.CompressorLevel level,
      IntPtr opts,
      long offs,
      ulong unk,
      IntPtr scr,
      long scrSize);

    [DllImport("oo2core_8_win64_", CallingConvention = CallingConvention.Cdecl)]
    private static extern long OodleLZ_Decompress(
      byte[] buffer,
      long bufferSize,
      byte[] result,
      long outputBufferSize,
      int a,
      int b,
      int c,
      long d,
      long e,
      long f,
      long g,
      long h,
      long i,
      int ThreadModule);

    public static byte[] OodleDecompress(byte[] input, long decompressedLength)
    {
        byte[] result = new byte[decompressedLength];
        return Oodle.OodleLZ_Decompress(input, (long)input.Length, result, decompressedLength, 0, 0, 0, 0L, 0L, 0L, 0L, 0L, 0L, 3) != 0L ? result : (byte[])null;
    }

    public static byte[] OodleCompress(byte[] source, Oodle.CompressorLevel level)
    {
        return Oodle.OodleCompress(source, Oodle.CompressorType.Kraken, level);
    }

    public static byte[] OodleCompress(
      byte[] source,
      Oodle.CompressorType codec,
      Oodle.CompressorLevel level)
    {
        byte[] array = new byte[(int)((double)source.Length * 1.1)];
        ulong newSize = Oodle.OodleLZ_Compress(codec, source, (long)source.Length, array, level, IntPtr.Zero, 0L, 0UL, IntPtr.Zero, 0L);
        Array.Resize<byte>(ref array, (int)newSize);
        return array;
    }

    public enum CompressorLevel
    {
        None,
        SuperFast,
        VeryFast,
        Fast,
        Normal,
        Optimal1,
        Optimal2,
        Optimal3,
        Optimal4,
        Optimal5,
    }

    public enum CompressorType
    {
        Kraken = 8,
        Mermaid = 9,
        Selkie = 11, // 0x0000000B
        Leviathan = 13, // 0x0000000D
    }

    public struct CompressOptions
    {
        public int unknown_0;
        public int min_match_length;
        public int seek_chunk_reset;
        public int seek_chunk_len;
        public int unknown_1;
        public int dictionary_size;
        public int space_speed_tradeoff_bytes;
        public int unknown_2;
        public int make_qhcrc;
        public int max_local_dictionary_size;
        public int make_long_range_matcher;
        public int hash_bits;

        public static Oodle.CompressOptions GetCompressOptions(
          int Unknown_0,
          int Min_match_length,
          int Seek_chunk_reset,
          int Seek_chunk_len,
          int Unknown_1,
          int Dictionary_size,
          int Space_speed_tradeoff_bytes,
          int Unknown_2,
          int Make_qhcrc,
          int Max_local_dictionary_size,
          int Make_long_range_matcher,
          int Hash_bits)
        {
            return new Oodle.CompressOptions()
            {
                unknown_0 = Unknown_0,
                min_match_length = Min_match_length,
                seek_chunk_reset = Seek_chunk_reset,
                seek_chunk_len = Seek_chunk_len,
                unknown_1 = Unknown_1,
                dictionary_size = Dictionary_size,
                space_speed_tradeoff_bytes = Space_speed_tradeoff_bytes,
                unknown_2 = Unknown_2,
                make_qhcrc = Make_qhcrc,
                max_local_dictionary_size = Max_local_dictionary_size,
                make_long_range_matcher = Make_long_range_matcher,
                hash_bits = Hash_bits
            };
        }
    }
}