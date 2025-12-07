using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

public class IceHeaderStructures
{
  public class IceArchiveHeader
  {
    public uint const80 = 128 /*0x80*/;
    public uint constFF = (uint) byte.MaxValue;
    public uint crc32;
    public byte[] emptyBytes = new byte[256 /*0x0100*/];
    public uint encFlag = 1;
    public uint filesize;
    public IceHeaderStructures.groupStruct group1Header;
    public uint group1Size;
    public IceHeaderStructures.groupStruct group2Header;
    public uint group2Size;
    public uint key;
    public uint reserve1;
    public uint reserve2;
    public uint signature = 4539209;
    public uint version = 4;

    public IceArchiveHeader()
    {
    }

    public IceArchiveHeader(bool compress) => this.encFlag = compress ? 8U : 1U;

    public byte[] GetBytes()
    {
      List<byte> byteList = new List<byte>();
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.signature));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.reserve1));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.version));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.const80));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes((int) byte.MaxValue));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.crc32));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.encFlag));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.filesize));
      byteList.AddRange((IEnumerable<byte>) this.emptyBytes);
      byteList.AddRange((IEnumerable<byte>) IceHeaderStructures.groupStruct.GetBytes(this.group1Header));
      byteList.AddRange((IEnumerable<byte>) IceHeaderStructures.groupStruct.GetBytes(this.group2Header));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.group1Size));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.group2Size));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.key));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.reserve2));
      return byteList.ToArray();
    }
  }

  public struct groupStruct
  {
    public uint originalSize;
    public uint dataSize;
    public uint fileCount;
    public uint crc32;

    public static byte[] GetBytes(IceHeaderStructures.groupStruct gp)
    {
      List<byte> byteList = new List<byte>();
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(gp.originalSize));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(gp.dataSize));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(gp.fileCount));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(gp.crc32));
      return byteList.ToArray();
    }
  }

  public class IceFileHeader
  {
    public uint dataSize;
    public byte[] extension = new byte[4];
    public uint field_0x14 = 1;
    public byte[] fileNameBytes = new byte[32 /*0x20*/];
    public uint filenameLength;
    public uint fileSize;
    public uint headerSize = 96 /*0x60*/;
    public uint reserve0;
    public uint reserve1;
    public byte[] reserveBytes = new byte[32 /*0x20*/];

    public IceFileHeader(string fileName, uint givenFileSize)
    {
      this.extension = Encoding.UTF8.GetBytes(Path.GetExtension(fileName).Replace(".", ""));
      Array.Resize<byte>(ref this.extension, 4);
      this.dataSize = givenFileSize;
      string fileName1 = Path.GetFileName(fileName);
      this.filenameLength = (uint) fileName1.Length;
      byte[] bytes = Encoding.UTF8.GetBytes(fileName1);
      Array.Resize<byte>(ref bytes, bytes.Length + 1);
      this.fileNameBytes = new byte[16 /*0x10*/ - bytes.Length % 16 /*0x10*/ + bytes.Length];
      Array.Copy((Array) bytes, 0, (Array) this.fileNameBytes, 0, bytes.Length);
      this.headerSize = (uint) (64 /*0x40*/ + this.fileNameBytes.Length);
      this.fileSize = givenFileSize + this.headerSize;
    }

    public IceFileHeader()
    {
    }

    public byte[] GetBytes()
    {
      List<byte> byteList = new List<byte>();
      byteList.AddRange((IEnumerable<byte>) this.extension);
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.fileSize));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.dataSize));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.headerSize));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.filenameLength));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.field_0x14));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.reserve0));
      byteList.AddRange((IEnumerable<byte>) BitConverter.GetBytes(this.reserve1));
      byteList.AddRange((IEnumerable<byte>) this.reserveBytes);
      byteList.AddRange((IEnumerable<byte>) this.fileNameBytes);
      return byteList.ToArray();
    }
  }
}
