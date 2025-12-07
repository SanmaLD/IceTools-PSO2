using System.IO;

public class IceV3File : IceFile
{
    public int groupOneCount;
    public int groupTwoCount;

    public IceV3File(Stream inFile)
    {
        byte[][] numArray = this.splitGroups(inFile);
        this.header = numArray[0];
        this.groupOneFiles = this.splitGroup(numArray[1], this.groupOneCount);
        this.groupTwoFiles = this.splitGroup(numArray[2], this.groupTwoCount);
    }

    public IceV3File(byte[] headerData, byte[][] groupOneIn, byte[][] groupTwoIn)
    {
        this.header = headerData;
        this.groupOneFiles = groupOneIn;
        this.groupTwoFiles = groupTwoIn;
    }

    protected override int SecondPassThreshold => 102400 /*0x019000*/;

    private byte[][] splitGroups(Stream inFile)
    {
        byte[][] numArray = new byte[3][];
        BinaryReader openReader = new BinaryReader(inFile);
        numArray[0] = openReader.ReadBytes(128 /*0x80*/);
        inFile.Seek(16L /*0x10*/, SeekOrigin.Begin);
        IceV3File.stGroup group = new IceV3File.stGroup();
        group.group1 = new IceFile.GroupHeader();
        group.group2 = new IceFile.GroupHeader();
        this.ReadGroupInfoGroup(openReader, group.group1);
        this.ReadGroupInfoGroup(openReader, group.group2);
        group.group1Size = openReader.ReadUInt32();
        group.group2Size = openReader.ReadUInt32();
        group.key = openReader.ReadUInt32();
        group.key = openReader.ReadUInt32();
        IceV3File.stInfo stInfo = new IceV3File.stInfo();
        stInfo.r1 = openReader.ReadUInt32();
        stInfo.crc32 = openReader.ReadUInt32();
        stInfo.r2 = openReader.ReadUInt32();
        stInfo.filesize = openReader.ReadUInt32();
        inFile.Seek(48L /*0x30*/, SeekOrigin.Current);
        uint num = group.group1Size;
        if (num > 0U)
            num = this.ReverseBytes(num);
        else if (stInfo.r2 > 0U)
            num = this.GetKey(group);
        if (group.group1.decompSize > 0U)
            numArray[1] = this.extractGroup(group.group1, openReader, (stInfo.r2 & 1U) > 0U, num, 0U, stInfo.r2 == 8U || stInfo.r2 == 9U, true);
        if (group.group2.decompSize > 0U)
            numArray[2] = this.extractGroup(group.group2, openReader, (stInfo.r2 & 1U) > 0U, num, 0U, stInfo.r2 == 8U || stInfo.r2 == 9U, true);
        this.groupOneCount = (int)group.group1.count;
        this.groupTwoCount = (int)group.group2.count;
        return numArray;
    }

    private void ReadGroupInfoGroup(BinaryReader openReader, IceFile.GroupHeader grp)
    {
        grp.decompSize = openReader.ReadUInt32();
        grp.compSize = openReader.ReadUInt32();
        grp.count = openReader.ReadUInt32();
        grp.CRC = openReader.ReadUInt32();
    }

    private uint bswap(uint v)
    {
        int num1 = ((int)v & (int)byte.MaxValue) << 8;
        v >>= 8;
        int num2 = (int)v & (int)byte.MaxValue;
        int num3 = (num1 | num2) << 8;
        v >>= 8;
        int num4 = (int)v & (int)byte.MaxValue;
        int num5 = (num3 | num4) << 8;
        v >>= 8;
        int num6 = (int)v & (int)byte.MaxValue;
        return (uint)(num5 | num6);
    }

    private uint GetKey(IceV3File.stGroup group)
    {
        return (uint)((int)group.group1.decompSize ^ (int)group.group2.decompSize ^ (int)group.group2Size ^ (int)group.key ^ -925415782);
    }

    public struct group
    {
        public uint originalSize;
        public uint dataSize;
        public uint fileCount;
        public uint crc32;
    }

    public struct stGroup
    {
        public GroupHeader group1;
        public GroupHeader group2;
        public uint group1Size;
        public uint group2Size;
        public uint key;
        public uint reserve;
    }

    public struct stInfo
    {
        public uint r1;
        public uint crc32;
        public uint r2;
        public uint filesize;
    }
}
