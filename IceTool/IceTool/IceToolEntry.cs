using System;
using System.IO;
using Microsoft.WindowsAPICodePack.Dialogs;

public static class IceToolEntry
{
    public static void PackIce()
    {
        CommonOpenFileDialog dialog = new CommonOpenFileDialog
        {
            IsFolderPicker = true,
            Title = "Select base directory to pack as ICE"
        };

        if (dialog.ShowDialog() != CommonFileDialogResult.Ok)
            return;

        string exeDir = Path.GetDirectoryName(typeof(IceToolEntry).Assembly.Location);
        string whitelistPath = Path.Combine(exeDir, "group1.txt");
        var whitelist = UILogic.ReadWhiteList(whitelistPath);

        UILogic.packIceFromDirectoryToFile(
            dialog.FileName,
            whitelist,
            searchSub: true,
            compress: true,
            useFolderGroup: true
        );

        System.Windows.Forms.MessageBox.Show("Packing complete!", "ICE Tool");
    }
}