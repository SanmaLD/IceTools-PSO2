using System;

public class PrsCompDecomp
{
    private byte ctrlByte;
    private int ctrlByteCounter;
    private int currDecompPos;
    private byte[] decompBuffer;

    private bool getCtrlBit()
    {
        --this.ctrlByteCounter;
        if (this.ctrlByteCounter == 0)
        {
            this.ctrlByte = this.decompBuffer[this.currDecompPos++];
            this.ctrlByteCounter = 8;
        }
        int num = ((uint)this.ctrlByte & 1U) > 0U ? 1 : 0;
        this.ctrlByte >>= 1;
        return num != 0;
    }

    public static byte[] Decompress(byte[] input, uint outCount)
    {
        return new PrsCompDecomp().localDecompress(input, outCount);
    }

    public byte[] localDecompress(byte[] input, uint outCount)
    {
        byte[] numArray = new byte[(int)outCount];
        this.decompBuffer = input;
        this.ctrlByte = (byte)0;
        this.ctrlByteCounter = 1;
        this.currDecompPos = 0;
        int num1 = 0;
        try
        {
        label_17:
            while ((long)num1 < (long)outCount)
            {
                if (this.currDecompPos < input.Length)
                {
                    while (this.getCtrlBit())
                        numArray[num1++] = this.decompBuffer[this.currDecompPos++];
                    int num2;
                    int num3;
                    if (this.getCtrlBit())
                    {
                        if (this.currDecompPos < this.decompBuffer.Length)
                        {
                            int num4 = (int)this.decompBuffer[this.currDecompPos++];
                            int num5 = (int)this.decompBuffer[this.currDecompPos++];
                            if (num4 == 0)
                            {
                                if (num5 == 0)
                                    break;
                            }
                            num2 = (num5 << 5) + (num4 >> 3) - 8192 /*0x2000*/;
                            int num6 = num4 & 7;
                            num3 = num6 != 0 ? num6 + 2 : (int)this.decompBuffer[this.currDecompPos++] + 10;
                        }
                        else
                            break;
                    }
                    else
                    {
                        num3 = 2;
                        if (this.getCtrlBit())
                            num3 += 2;
                        if (this.getCtrlBit())
                            ++num3;
                        num2 = (int)this.decompBuffer[this.currDecompPos++] - 256 /*0x0100*/;
                    }
                    int num7 = num2 + num1;
                    int num8 = 0;
                    while (true)
                    {
                        if (num8 < num3 && num1 < numArray.Length)
                        {
                            numArray[num1++] = numArray[num7++];
                            ++num8;
                        }
                        else
                            goto label_17;
                    }
                }
                else
                    break;
            }
        }
        catch (Exception ex)
        {
            throw new ZamboniException(ex);
        }
        return numArray;
    }

    public static byte[] compress(byte[] toCompress) => new PrsCompressor().compress(toCompress);
}
