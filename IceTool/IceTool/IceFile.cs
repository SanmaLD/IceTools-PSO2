using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

public abstract class IceFile
{
  protected int decryptShift = 16 /*0x10*/;

  public byte[][] groupOneFiles { get; set; }

  public byte[][] groupTwoFiles { get; set; }

  public byte[] header { get; set; }

  protected abstract int SecondPassThreshold { get; }

  public static IceFile LoadIceFile(Stream inStream)
  {
    inStream.Seek(8L, SeekOrigin.Begin);
    int num = inStream.ReadByte();
    inStream.Seek(0L, SeekOrigin.Begin);
    IceFile iceFile;
    switch (num)
    {
      case 3:
        iceFile = (IceFile) new IceV3File(inStream);
        break;
      case 4:
        iceFile = (IceFile) new IceV4File(inStream);
        break;
      case 5:
        iceFile = (IceFile) new IceV5File(inStream);
        break;
      case 6:
        iceFile = (IceFile) new IceV5File(inStream);
        break;
      case 7:
        iceFile = (IceFile) new IceV5File(inStream);
        break;
      case 8:
        iceFile = (IceFile) new IceV5File(inStream);
        break;
      case 9:
        iceFile = (IceFile) new IceV5File(inStream);
        break;
      default:
        throw new ZamboniException("Invalid version: " + num.ToString());
    }
    inStream.Dispose();
    return iceFile;
  }

  public static string getFileName(byte[] fileToWrite) => IceFile.getFileName(fileToWrite, -1);

  public static string getFileName(byte[] fileToWrite, int index = -1)
  {
    if (fileToWrite == null || fileToWrite.Length == 0)
      return "nullFile";
    if (fileToWrite[0] == (byte) 78 && fileToWrite[1] == (byte) 73 && fileToWrite[2] == (byte) 70 && fileToWrite[3] == (byte) 76)
      return $"namelessNIFLFile_{index}.bin";
    if (((fileToWrite[0] > (byte) 126 ? 1 : (fileToWrite[0] < (byte) 91 ? 1 : 0)) & (fileToWrite[0] > (byte) 64 /*0x40*/ ? (true ? 1 : 0) : (fileToWrite[0] < (byte) 32 /*0x20*/ ? 1 : 0))) != 0)
      return $"namelessFile_{index}.bin";
    int int32 = BitConverter.ToInt32(fileToWrite, 16 /*0x10*/);
    return Encoding.ASCII.GetString(fileToWrite, 64 /*0x40*/, int32).TrimEnd(new char[1]);
  }

  protected byte[][] splitGroup(byte[] groupToSplit, int fileCount)
  {
    byte[][] numArray = new byte[fileCount][];
    int sourceIndex = 0;
    if (groupToSplit == null || groupToSplit.Length == 0)
      return numArray;
    bool flag1 = groupToSplit[0] > (byte) 126 || groupToSplit[0] < (byte) 91;
    bool flag2 = groupToSplit[0] > (byte) 64 /*0x40*/ || groupToSplit[0] < (byte) 32 /*0x20*/;
    if (groupToSplit[0] == (byte) 78 && groupToSplit[1] == (byte) 73 && groupToSplit[2] == (byte) 70 && groupToSplit[3] == (byte) 76)
    {
      for (int index = 0; index < fileCount && sourceIndex < groupToSplit.Length; ++index)
      {
        if (groupToSplit[sourceIndex] == (byte) 78 && groupToSplit[sourceIndex + 1] == (byte) 73 && groupToSplit[sourceIndex + 2] == (byte) 70 && groupToSplit[sourceIndex + 3] == (byte) 76)
        {
          int int32 = BitConverter.ToInt32(groupToSplit, sourceIndex + 20);
          int num1 = BitConverter.ToInt32(groupToSplit, sourceIndex + int32 + 4) + 8;
          int num2 = num1 + (16 /*0x10*/ - num1 % 16 /*0x10*/);
          int length = int32 + (num2 + 16 /*0x10*/);
          numArray[index] = new byte[length];
          Array.Copy((Array) groupToSplit, sourceIndex, (Array) numArray[index], 0, length);
          sourceIndex += length;
        }
        else
        {
          int length = groupToSplit.Length - sourceIndex;
          numArray[index] = new byte[length];
          int num = index + 1;
          Array.Copy((Array) groupToSplit, sourceIndex, (Array) numArray[index], 0, length);
          return numArray;
        }
      }
      return numArray;
    }
    if (flag1 & flag2)
    {
      numArray[0] = groupToSplit;
      return numArray;
    }
    for (int index = 0; index < fileCount && sourceIndex < groupToSplit.Length; ++index)
    {
      int int32 = BitConverter.ToInt32(groupToSplit, sourceIndex + 4);
      numArray[index] = new byte[int32];
      Array.Copy((Array) groupToSplit, sourceIndex, (Array) numArray[index], 0, int32);
      sourceIndex += int32;
    }
    return numArray;
  }

  protected byte[] combineGroup(byte[][] filesToJoin, bool headerLess = true)
  {
    List<byte> byteList = new List<byte>();
    for (int index = 0; index < filesToJoin.Length; ++index)
    {
      int int32 = BitConverter.ToInt32(filesToJoin[index], 4);
      int length = 16 /*0x10*/ - int32 % 16 /*0x10*/;
      if (length > 0 && length != 16 /*0x10*/)
      {
        Array.Copy((Array) BitConverter.GetBytes(int32 + length), 0, (Array) filesToJoin[index], 4, 4);
        byteList.AddRange((IEnumerable<byte>) filesToJoin[index]);
        byteList.AddRange((IEnumerable<byte>) new byte[length]);
      }
      else
        byteList.AddRange((IEnumerable<byte>) filesToJoin[index]);
    }
    return byteList.ToArray();
  }

  protected byte[] decryptGroup(byte[] buffer, uint key1, uint key2, bool v3Decrypt)
  {
    byte[] numArray1 = new byte[buffer.Length];
    if (!v3Decrypt)
      numArray1 = FloatageFish.decrypt_block(buffer, (uint) buffer.Length, key1, this.decryptShift);
    else
      Array.Copy((Array) buffer, 0, (Array) numArray1, 0, buffer.Length);
    byte[] block = new BlewFish(this.ReverseBytes(key1)).decryptBlock(numArray1);
    byte[] numArray2 = block;
    if (block.Length <= this.SecondPassThreshold && !v3Decrypt)
      numArray2 = new BlewFish(this.ReverseBytes(key2)).decryptBlock(block);
    return numArray2;
  }

  public uint ReverseBytes(uint x)
  {
    x = x >> 16 /*0x10*/ | x << 16 /*0x10*/;
    return (x & 4278255360U /*0xFF00FF00*/) >> 8 | (uint) (((int) x & 16711935) << 8);
  }

  protected IceFile.GroupHeader[] readHeaders(byte[] decryptedHeaderData)
  {
    IceFile.GroupHeader[] groupHeaderArray = new IceFile.GroupHeader[2]
    {
      new IceFile.GroupHeader(),
      null
    };
    groupHeaderArray[0].decompSize = BitConverter.ToUInt32(decryptedHeaderData, 0);
    groupHeaderArray[0].compSize = BitConverter.ToUInt32(decryptedHeaderData, 4);
    groupHeaderArray[0].count = BitConverter.ToUInt32(decryptedHeaderData, 8);
    groupHeaderArray[0].CRC = BitConverter.ToUInt32(decryptedHeaderData, 12);
    groupHeaderArray[1] = new IceFile.GroupHeader();
    groupHeaderArray[1].decompSize = BitConverter.ToUInt32(decryptedHeaderData, 16 /*0x10*/);
    groupHeaderArray[1].compSize = BitConverter.ToUInt32(decryptedHeaderData, 20);
    groupHeaderArray[1].count = BitConverter.ToUInt32(decryptedHeaderData, 24);
    groupHeaderArray[1].CRC = BitConverter.ToUInt32(decryptedHeaderData, 28);
    return groupHeaderArray;
  }

  protected byte[] extractGroup(
    IceFile.GroupHeader header,
    BinaryReader openReader,
    bool encrypt,
    uint groupOneTempKey,
    uint groupTwoTempKey,
    bool ngsMode,
    bool v3Decrypt = false)
  {
    byte[] buffer = openReader.ReadBytes((int) header.getStoredSize());
    byte[] inData = !encrypt ? buffer : this.decryptGroup(buffer, groupOneTempKey, groupTwoTempKey, v3Decrypt);
    if (header.compSize <= 0U)
      return inData;
    return ngsMode ? this.decompressGroupNgs(inData, header.decompSize) : this.decompressGroup(inData, header.decompSize);
  }

  protected byte[] decompressGroup(byte[] inData, uint bufferLength)
  {
    byte[] numArray = new byte[inData.Length];
    Array.Copy((Array) inData, (Array) numArray, numArray.Length);
    for (int index = 0; index < numArray.Length; ++index)
      numArray[index] ^= (byte) 149;
    return PrsCompDecomp.Decompress(numArray, bufferLength);
  }

  protected byte[] decompressGroupNgs(byte[] inData, uint bufferLength)
  {
    return Oodle.OodleDecompress(inData, (long) bufferLength);
  }

  protected byte[] compressGroupNgs(byte[] buffer, Oodle.CompressorLevel compressorLevel = Oodle.CompressorLevel.Fast)
  {
    return Oodle.OodleCompress(buffer, compressorLevel);
  }

  protected byte[] getCompressedContents(
    byte[] buffer,
    bool compress,
    Oodle.CompressorLevel compressorLevel = Oodle.CompressorLevel.Fast)
  {
    return buffer.Length == 0 || !compress ? buffer : this.compressGroupNgs(buffer, compressorLevel);
  }

  protected byte[] packGroup(byte[] buffer, uint key1, uint key2, bool encrypt)
  {
    if (!encrypt)
      return buffer;
    byte[] block = buffer;
    if (buffer.Length <= this.SecondPassThreshold)
      block = new BlewFish(this.ReverseBytes(key2)).encryptBlock(buffer);
    byte[] data_block = new BlewFish(this.ReverseBytes(key1)).encryptBlock(block);
    return FloatageFish.decrypt_block(data_block, (uint) data_block.Length, key1);
  }

  public class GroupHeader
  {
    public uint compSize;
    public uint count;
    public uint CRC;
    public uint decompSize;

    public uint getStoredSize() => this.compSize <= 0U ? this.decompSize : this.compSize;
  }
}
