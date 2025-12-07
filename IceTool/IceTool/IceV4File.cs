
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class IceV4File : IceFile
{
  private const uint keyconstant_1 = 1129510338;
  private const uint keyconstant_2 = 3444586398;
  private const uint keyconstant_3 = 613566757;
  public int groupOneCount;
  public int groupTwoCount;

  public IceV4File(Stream inFile)
  {
    byte[][] numArray = this.splitGroups(inFile);
    this.header = numArray[0];
    this.groupOneFiles = this.splitGroup(numArray[1], this.groupOneCount);
    this.groupTwoFiles = this.splitGroup(numArray[2], this.groupTwoCount);
  }

  public IceV4File(byte[] headerData, byte[][] groupOneIn, byte[][] groupTwoIn)
  {
    this.header = headerData;
    this.groupOneFiles = groupOneIn;
    this.groupTwoFiles = groupTwoIn;
    this.groupOneCount = groupOneIn.Length;
    this.groupTwoCount = groupTwoIn.Length;
  }

  protected override int SecondPassThreshold => 102400 /*0x019000*/;

  private byte[][] splitGroups(Stream inFile)
  {
    BinaryReader openReader = new BinaryReader(inFile);
    openReader.ReadBytes(4);
    openReader.ReadInt32();
    openReader.ReadInt32();
    openReader.ReadInt32();
    openReader.ReadInt32();
    openReader.ReadInt32();
    int num = openReader.ReadInt32();
    int compSize = openReader.ReadInt32();
    IceV4File.BlowfishKeys blowfishKeys = this.getBlowfishKeys(openReader.ReadBytes(256 /*0x0100*/), compSize);
    byte[][] numArray1 = new byte[3][];
    byte[] numArray2 = new byte[48 /*0x30*/];
    byte[] numArray3;
    switch (num)
    {
      case 1:
      case 9:
        inFile.Seek(0L, SeekOrigin.Begin);
        byte[] sourceArray = openReader.ReadBytes(288);
        byte[] block = openReader.ReadBytes(48 /*0x30*/);
        numArray3 = new BlewFish(blowfishKeys.groupHeadersKey).decryptBlock(block);
        numArray1[0] = new byte[336];
        byte[] destinationArray = numArray1[0];
        Array.Copy((Array) sourceArray, (Array) destinationArray, 288);
        Array.Copy((Array) numArray3, 0, (Array) numArray1[0], 288, numArray3.Length);
        break;
      case 8:
        inFile.Seek(288L, SeekOrigin.Begin);
        numArray3 = openReader.ReadBytes(48 /*0x30*/);
        inFile.Seek(0L, SeekOrigin.Begin);
        numArray1[0] = openReader.ReadBytes(336);
        break;
      case 327680 /*0x050000*/:
        inFile.Seek(288L, SeekOrigin.Begin);
        numArray3 = openReader.ReadBytes(48 /*0x30*/);
        inFile.Seek(0L, SeekOrigin.Begin);
        numArray1[0] = openReader.ReadBytes(336);
        break;
      default:
        inFile.Seek(288L, SeekOrigin.Begin);
        numArray3 = openReader.ReadBytes(48 /*0x30*/);
        inFile.Seek(0L, SeekOrigin.Begin);
        numArray1[0] = openReader.ReadBytes(336);
        break;
    }
    IceFile.GroupHeader[] groupHeaderArray = this.readHeaders(numArray3);
    this.groupOneCount = (int) groupHeaderArray[0].count;
    this.groupTwoCount = (int) groupHeaderArray[1].count;
    inFile.Seek(336L, SeekOrigin.Begin);
    numArray1[1] = new byte[0];
    numArray1[2] = new byte[0];
    if (groupHeaderArray[0].decompSize > 0U)
      numArray1[1] = this.extractGroup(groupHeaderArray[0], openReader, (num & 1) != 0, blowfishKeys.groupOneBlowfish[0], blowfishKeys.groupOneBlowfish[1], num == 8 || num == 9);
    if (groupHeaderArray[1].decompSize > 0U)
      numArray1[2] = this.extractGroup(groupHeaderArray[1], openReader, (num & 1) != 0, blowfishKeys.groupTwoBlowfish[0], blowfishKeys.groupTwoBlowfish[1], num == 8 || num == 9);
    return numArray1;
  }

  private IceV4File.BlowfishKeys getBlowfishKeys(byte[] magicNumbers, int compSize)
  {
    IceV4File.BlowfishKeys blowfishKeys = new IceV4File.BlowfishKeys();
    uint temp_key = (uint) ((int) BitConverter.ToUInt32(((IEnumerable<byte>) new Crc32().ComputeHash(magicNumbers, 124, 96 /*0x60*/)).Reverse<byte>().ToArray<byte>(), 0) ^ (int) BitConverter.ToUInt32(magicNumbers, 108) ^ compSize ^ 1129510338);
    uint key = this.getKey(magicNumbers, temp_key);
    blowfishKeys.groupOneBlowfish[0] = this.calcBlowfishKeys(magicNumbers, key);
    blowfishKeys.groupOneBlowfish[1] = this.getKey(magicNumbers, blowfishKeys.groupOneBlowfish[0]);
    blowfishKeys.groupTwoBlowfish[0] = blowfishKeys.groupOneBlowfish[0] >> 15 | blowfishKeys.groupOneBlowfish[0] << 17;
    blowfishKeys.groupTwoBlowfish[1] = blowfishKeys.groupOneBlowfish[1] >> 15 | blowfishKeys.groupOneBlowfish[1] << 17;
    uint x = blowfishKeys.groupOneBlowfish[0] << 13 | blowfishKeys.groupOneBlowfish[0] >> 19;
    blowfishKeys.groupHeadersKey = this.ReverseBytes(x);
    return blowfishKeys;
  }

  private uint getKey(byte[] keys, uint temp_key)
  {
    uint index1 = (uint) (((int) temp_key & (int) byte.MaxValue) + 93 & (int) byte.MaxValue);
    uint index2 = (uint) ((int) (temp_key >> 8) + 63 /*0x3F*/ & (int) byte.MaxValue);
    uint index3 = (uint) ((int) (temp_key >> 16 /*0x10*/) + 69 & (int) byte.MaxValue);
    uint index4 = (uint) ((int) (temp_key >> 24) - 58 & (int) byte.MaxValue);
    return (uint) ((int) (byte) (((int) keys[(int) index2] << 7 | (int) keys[(int) index2] >> 1) & (int) byte.MaxValue) << 24 | (int) (byte) (((int) keys[(int) index4] << 6 | (int) keys[(int) index4] >> 2) & (int) byte.MaxValue) << 16 /*0x10*/ | (int) (byte) (((int) keys[(int) index1] << 5 | (int) keys[(int) index1] >> 3) & (int) byte.MaxValue) << 8) | (uint) (byte) (((int) keys[(int) index3] << 5 | (int) keys[(int) index3] >> 3) & (int) byte.MaxValue);
  }

  private uint calcBlowfishKeys(byte[] keys, uint temp_key)
  {
    uint temp_key1 = 2382545500U ^ temp_key;
    uint num1 = (uint) (613566757L * (long) temp_key1 >> 32 /*0x20*/);
    uint num2 = ((temp_key1 - num1 >> 1) + num1 >> 2) * 7U;
    for (int index = (int) temp_key1 - (int) num2 + 2; index > 0; --index)
      temp_key1 = this.getKey(keys, temp_key1);
    return (uint) ((int) temp_key1 ^ 1129510338 ^ -850380898);
  }

  public byte[] getRawData(
    bool compress,
    bool forceUnencrypted,
    Oodle.CompressorLevel compressorLevel)
  {
    return this.packFile(this.header, this.combineGroup(this.groupOneFiles), this.combineGroup(this.groupTwoFiles), this.groupOneCount, this.groupTwoCount, compress, forceUnencrypted, compressorLevel);
  }

  public byte[] getRawData(bool compress, bool forceUnencrypted)
  {
    return this.packFile(this.header, this.combineGroup(this.groupOneFiles), this.combineGroup(this.groupTwoFiles), this.groupOneCount, this.groupTwoCount, compress, forceUnencrypted);
  }

  private byte[] packFile(
    byte[] headerData,
    byte[] groupOneIn,
    byte[] groupTwoIn,
    int groupOneCount,
    int groupTwoCount,
    bool compress,
    bool forceUnencrypted = false,
    Oodle.CompressorLevel compressorLevel = Oodle.CompressorLevel.Fast)
  {
    Array.Copy((Array) BitConverter.GetBytes(groupOneIn.Length), 0, (Array) headerData, 288, 4);
    Array.Copy((Array) BitConverter.GetBytes(groupTwoIn.Length), 0, (Array) headerData, 304, 4);
    Array.Copy((Array) BitConverter.GetBytes(groupOneCount), 0, (Array) headerData, 296, 4);
    Array.Copy((Array) BitConverter.GetBytes(groupTwoCount), 0, (Array) headerData, 312, 4);
    Array.Copy((Array) BitConverter.GetBytes(groupOneIn.Length), 0, (Array) headerData, 320, 4);
    Array.Copy((Array) BitConverter.GetBytes(groupTwoIn.Length), 0, (Array) headerData, 324, 4);
    byte[] compressedContents1 = this.getCompressedContents(groupOneIn, compress, compressorLevel);
    byte[] compressedContents2 = this.getCompressedContents(groupTwoIn, compress, compressorLevel);
    int compSize = headerData.Length + compressedContents1.Length + compressedContents2.Length;
    List<byte> byteList = new List<byte>((IEnumerable<byte>) compressedContents1);
    byteList.AddRange((IEnumerable<byte>) compressedContents2);
    int crc32 = (int) new Crc32Alt().GetCrc32(byteList.ToArray());
    byteList.Clear();
    Array.Copy((Array) BitConverter.GetBytes((uint) crc32), 0, (Array) headerData, 20, 4);
    if (compress)
      forceUnencrypted = true;
    if (forceUnencrypted)
    {
      for (int index = 0; index < 256 /*0x0100*/; ++index)
        headerData[32 /*0x20*/ + index] = (byte) 0;
      headerData[320] = (byte) 0;
      headerData[321] = (byte) 0;
      headerData[322] = (byte) 0;
      headerData[323] = (byte) 0;
      headerData[324] = (byte) 0;
      headerData[325] = (byte) 0;
      headerData[326] = (byte) 0;
      headerData[327] = (byte) 0;
    }
    bool encrypt = !forceUnencrypted && BitConverter.ToBoolean(headerData, 24);
    byte[] numArray1 = new byte[256 /*0x0100*/];
    Array.Copy((Array) headerData, 32 /*0x20*/, (Array) numArray1, 0, 256 /*0x0100*/);
    IceV4File.BlowfishKeys blowfishKeys = this.getBlowfishKeys(numArray1, compSize);
    byte[] numArray2 = new byte[0];
    byte[] numArray3 = new byte[0];
    byte[] destinationArray1 = new byte[compSize];
    int destinationIndex1 = 336;
    int destinationIndex2 = 288;
    Array.Copy((Array) BitConverter.GetBytes(groupOneIn.Length), 0, (Array) headerData, destinationIndex2, 4);
    Array.Copy((Array) BitConverter.GetBytes(groupTwoIn.Length), 0, (Array) headerData, destinationIndex2 + 16 /*0x10*/, 4);
    if (compress)
    {
      if (groupOneIn.Length != 0)
      {
        Array.Copy((Array) BitConverter.GetBytes(compressedContents1.Length), 0, (Array) headerData, destinationIndex2 + 4, 4);
        int length = groupTwoIn.Length;
      }
      if (groupTwoIn.Length != 0)
      {
        Array.Copy((Array) BitConverter.GetBytes(compressedContents2.Length), 0, (Array) headerData, destinationIndex2 + 20, 4);
        if (groupOneIn.Length == 0)
          ;
      }
    }
    else
    {
      headerData[destinationIndex2 + 4] = (byte) 0;
      headerData[destinationIndex2 + 5] = (byte) 0;
      headerData[destinationIndex2 + 6] = (byte) 0;
      headerData[destinationIndex2 + 7] = (byte) 0;
      headerData[destinationIndex2 + 20] = (byte) 0;
      headerData[destinationIndex2 + 21] = (byte) 0;
      headerData[destinationIndex2 + 22] = (byte) 0;
      headerData[destinationIndex2 + 23] = (byte) 0;
    }
    if (compressedContents1.Length != 0)
    {
      byte[] sourceArray = this.packGroup(compressedContents1, blowfishKeys.groupOneBlowfish[0], blowfishKeys.groupOneBlowfish[1], encrypt);
      Array.Copy((Array) sourceArray, 0, (Array) destinationArray1, destinationIndex1, sourceArray.Length);
      destinationIndex1 += sourceArray.Length;
    }
    if (compressedContents2.Length != 0)
    {
      byte[] sourceArray = this.packGroup(compressedContents2, blowfishKeys.groupTwoBlowfish[0], blowfishKeys.groupTwoBlowfish[1], encrypt);
      Array.Copy((Array) sourceArray, 0, (Array) destinationArray1, destinationIndex1, sourceArray.Length);
      int length = sourceArray.Length;
    }
    Array.Copy((Array) BitConverter.GetBytes(new Crc32Alt().GetCrc32(compressedContents1)), 0, (Array) headerData, 300, 4);
    Array.Copy((Array) BitConverter.GetBytes(new Crc32Alt().GetCrc32(compressedContents2)), 0, (Array) headerData, 316, 4);
    Array.Copy((Array) headerData, (Array) destinationArray1, 336);
    if (encrypt && !compress)
    {
      BlewFish blewFish = new BlewFish(blowfishKeys.groupHeadersKey);
      byte[] destinationArray2 = new byte[48 /*0x30*/];
      Array.Copy((Array) headerData, 288, (Array) destinationArray2, 0, 48 /*0x30*/);
      byte[] block = destinationArray2;
      Array.Copy((Array) blewFish.encryptBlock(block), 0, (Array) destinationArray1, 288, 48 /*0x30*/);
    }
    Array.Copy((Array) BitConverter.GetBytes(compSize), 0, (Array) destinationArray1, 28, 4);
    return destinationArray1;
  }

  private class BlowfishKeys
  {
    public uint groupHeadersKey;

    public uint[] groupOneBlowfish { get; } = new uint[2];

    public uint[] groupTwoBlowfish { get; } = new uint[2];
  }
}
