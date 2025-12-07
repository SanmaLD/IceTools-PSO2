using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

public class UILogic
{
    public static string GetUniqueIceFileName(string folder, string baseName)
    {
        string nameWithoutExt = Path.GetFileNameWithoutExtension(baseName);
        string ext = Path.GetExtension(baseName);
        string fullPath = Path.Combine(folder, baseName);

        int counter = 1;
        while (File.Exists(fullPath))
        {
            fullPath = Path.Combine(folder, $"{nameWithoutExt}_{counter}{ext}");
            counter++;
        }

        return fullPath;
    }

    public static void packIceFromDirectoryToFileMaxScript(
    string path,
    string[] group1WhiteList,
    bool searchSub,
    bool compress,
    bool useFolderGroup,
    string newFilename = null) // <-- tambahkan parameter
{
    // Generate nama unik jika null
    if (string.IsNullOrEmpty(newFilename))
    {
        string defaultName = Path.GetFileName(path) + ".ice";
        newFilename = GetUniqueIceFileName(path, defaultName);
    }

    packIceFromDirectoryToFile(path, new List<string>(group1WhiteList), searchSub, compress, useFolderGroup, false, newFilename);
}


    public static void packIceFromDirectoryToFile(
    string path,
    List<string> group1WhiteList,
    bool searchSub,
    bool compress,
    bool useFolderGroup,
    bool forceUnencrypted = false,
    string newFilename = null)
  {
    if (!Directory.Exists(path))
      return;
    byte[][] group1;
    byte[][] group2;
    UILogic.loadFilesFromDirectory(path, searchSub, group1WhiteList, out group1, out group2, useFolderGroup);
    byte[] rawData = new IceV4File(new IceHeaderStructures.IceArchiveHeader(compress).GetBytes(), group1, group2).getRawData(compress, forceUnencrypted);
    newFilename = UILogic.GetTrueFileName(path, newFilename);
    File.WriteAllBytes(newFilename, rawData);
  }

  

  public static byte[] packIceFromDirectoryToMemory(
    string path,
    List<string> group1WhiteList,
    bool searchSub,
    bool compress,
    bool useFolderGroup,
    bool forceUnencrypted = false)
  {
    if (!Directory.Exists(path))
      return (byte[]) null;
    byte[][] group1;
    byte[][] group2;
    UILogic.loadFilesFromDirectory(path, searchSub, group1WhiteList, out group1, out group2, useFolderGroup);
    return new IceV4File(new IceHeaderStructures.IceArchiveHeader(compress).GetBytes(), group1, group2).getRawData(compress, forceUnencrypted);
  }

  public static byte[] packIceFromMemoryToMemory(
    string[] fileNames,
    byte[][] files,
    List<string> group1WhiteList,
    bool compress,
    Dictionary<string, int> presetGroups,
    bool forceUnencrypted = false)
  {
    byte[][] group1;
    byte[][] group2;
    UILogic.loadFilesFromMemory(fileNames, files, group1WhiteList, presetGroups, out group1, out group2);
    return new IceV4File(new IceHeaderStructures.IceArchiveHeader(compress).GetBytes(), group1, group2).getRawData(compress, forceUnencrypted);
  }

  public static void packIceFromMemoryToFile(
    string path,
    string[] fileNames,
    byte[][] files,
    List<string> group1WhiteList,
    bool compress,
    Dictionary<string, int> presetGroups,
    bool forceUnencrypted = false,
    string newFilename = null)
  {
    byte[][] group1;
    byte[][] group2;
    UILogic.loadFilesFromMemory(fileNames, files, group1WhiteList, presetGroups, out group1, out group2);
    byte[] rawData = new IceV4File(new IceHeaderStructures.IceArchiveHeader(compress).GetBytes(), group1, group2).getRawData(compress, forceUnencrypted);
    UILogic.GetTrueFileName(path, newFilename);
    File.WriteAllBytes(newFilename, rawData);
  }

  public static List<string> ReadWhiteList(string group1WhiteListName)
  {
    List<string> stringList = new List<string>();
    if (group1WhiteListName != null && File.Exists(group1WhiteListName))
    {
      stringList = new List<string>((IEnumerable<string>) File.ReadAllLines(group1WhiteListName));
      for (int index = stringList.Count - 1; index > 0; --index)
      {
        if (!stringList[index].Contains("//") && !stringList[index].Contains(";") && !stringList[index].Contains(" ") && !(stringList[index] == ""))
        {
          if (!stringList[index].Contains(Encoding.UTF8.GetString(new byte[1]
          {
            (byte) 9
          })))
            continue;
        }
        stringList.RemoveAt(index);
      }
    }
    return stringList;
  }

  public static string GetTrueFileName(string path, string newFilename)
  {
    if (newFilename == null && newFilename != "")
      newFilename = path + ".ice";
    else if (!newFilename.Contains(":"))
      newFilename = path.Replace(Path.GetFileName(path), newFilename);
    return newFilename;
  }

  public static void loadFilesFromDirectory(
    string path,
    bool searchSub,
    List<string> group1WhiteList,
    out byte[][] group1,
    out byte[][] group2,
    bool useFolderGroup,
    bool headerless = true)
  {
    string[] array = !searchSub ? Directory.GetFiles(path) : Directory.EnumerateFiles(path, "*.*", SearchOption.AllDirectories).ToArray<string>();
    Array.Sort<string>(array, new Comparison<string>(string.CompareOrdinal));
    List<byte[]> numArrayList1 = new List<byte[]>();
    List<byte[]> numArrayList2 = new List<byte[]>();
    foreach (string str in array)
    {
      List<byte> byteList = new List<byte>((IEnumerable<byte>) File.ReadAllBytes(str));
      string fileName = Path.GetFileName(str);
      if (byteList.Count != 0)
      {
        if (headerless)
          byteList.InsertRange(0, (IEnumerable<byte>) new IceHeaderStructures.IceFileHeader(str, (uint) byteList.Count).GetBytes());
        if (UILogic.CheckIfGroup1(group1WhiteList, useFolderGroup, str, fileName))
          numArrayList1.Add(byteList.ToArray());
        else
          numArrayList2.Add(byteList.ToArray());
      }
    }
    group1 = numArrayList1.ToArray();
    group2 = numArrayList2.ToArray();
  }

  public static void loadFilesFromMemory(
    string[] fileNames,
    byte[][] fileData,
    List<string> group1WhiteList,
    Dictionary<string, int> presetGroups,
    out byte[][] group1,
    out byte[][] group2,
    bool headerless = true)
  {
    if (presetGroups == null)
      presetGroups = new Dictionary<string, int>();
    List<byte[]> numArrayList1 = new List<byte[]>();
    List<byte[]> numArrayList2 = new List<byte[]>();
    for (int index = 0; index < fileNames.Length; ++index)
    {
      string fileName = fileNames[index];
      List<byte> byteList = new List<byte>((IEnumerable<byte>) fileData[index]);
      if (headerless)
        byteList.InsertRange(0, (IEnumerable<byte>) new IceHeaderStructures.IceFileHeader(fileName, (uint) byteList.Count).GetBytes());
      int num;
      if (!presetGroups.TryGetValue(fileNames[index], out num))
        num = 2;
      if (group1WhiteList.Any<string>((Func<string, bool>) (v => fileName.Contains(v))) || num == 1)
        numArrayList1.Add(byteList.ToArray());
      else
        numArrayList2.Add(byteList.ToArray());
    }
    group1 = numArrayList1.ToArray();
    group2 = numArrayList2.ToArray();
  }

  private static bool CheckIfGroup1(
    List<string> group1WhiteList,
    bool useFolderGroup,
    string currfile,
    string realName)
  {
    if (useFolderGroup && currfile.Contains("\\group"))
    {
      if (currfile.Contains("\\group1\\"))
        return true;
    }
    else if (group1WhiteList.Any<string>((Func<string, bool>) (v => realName.Contains(v))))
      return true;
    return false;
  }
}
