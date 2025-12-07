-- 🔧 Ganti path DLL sesuai lokasi build Anda
packerDllPath = @"C:\Users\Sandika Maulana\source\repos\IceTool\IceTool\bin\x64\Debug\IceTool.dll"
packerClassName = "UILogic"

-- ======================================================================
-- 1.  ANTARMUKA PENGGUNA (UI ROLLOUT)
-- ======================================================================

rollout IcePackerUI "❄ ICE V4 Packer Tool" width:430 height:240
(
    groupBox grpSource "Source Folder" pos:[10,10] width:410 height:65
    label lblPath "Directory:" pos:[20,30]
    editText edtPath "" pos:[80,28] width:250 toolTip:"Folder sumber berisi file yang akan dipack."
    button btnBrowse "Browse..." pos:[340,26] width:70 height:22

    groupBox grpOutput "Output" pos:[10,80] width:410 height:55
    label lblOutput "Output Filename:" pos:[20,100]
    editText edtFilename "" pos:[120,98] width:290 toolTip:"Nama file .ice output (kosongkan untuk nama otomatis)."

    groupBox grpOptions "Packing Options" pos:[10,140] width:410 height:65
    checkbox chkCompress "Enable Compression (Wajib untuk V4)" pos:[20,160] checked:true
    checkbox chkSubDirs "Include Sub-directories" pos:[20,180] checked:true
    checkbox chkFolderGroup "Use Folder Grouping (\\group1\\)" pos:[220,160] checked:true

    button btnPack "▶ START PACKING PROCESS" pos:[10,210] width:410 height:28
    label lblStatus "Status: Ready." pos:[15,245] width:400 color:(color 40 120 255)

    ----------------------------------------------------------------------
    --  Event Handler
    ----------------------------------------------------------------------
    on btnBrowse pressed do
    (
        local folderDialog = dotNetObject "System.Windows.Forms.FolderBrowserDialog"
        folderDialog.Description = "Pilih folder sumber untuk dipack:"
        if folderDialog.ShowDialog() == (dotNetClass "System.Windows.Forms.DialogResult").OK do
            edtPath.text = folderDialog.SelectedPath
    )

    on btnPack pressed do
    (
        lblStatus.color = (color 255 180 0)
        lblStatus.text = "Status: Memulai proses packing..."
        windows.processPostedMessages()
        PackIceFileFromUI()
    )
)

-- ======================================================================
-- 2.  BRIDGE FUNCTION KE C#
-- ======================================================================

fn PackIceFileFromUI =
(
    -- 1️⃣ Validasi input
    if IcePackerUI.edtPath.text == "" do
    (
        messageBox "Silakan pilih direktori sumber terlebih dahulu." title:"Error"
        return false
    )

    local path           = IcePackerUI.edtPath.text
    local rawFilename    = IcePackerUI.edtFilename.text
    local searchSub      = IcePackerUI.chkSubDirs.checked
    local compress       = IcePackerUI.chkCompress.checked
    local useFolderGroup = IcePackerUI.chkFolderGroup.checked

    -- 2️⃣ Load DLL
    local UILogicClass
    try
    (
        dotNet.LoadAssembly packerDllPath
        UILogicClass = dotNetClass packerClassName
    )
    catch
    (
        local err = getCurrentException()
        messageBox ("Gagal memuat C# DLL!\n\n" + err as string) title:"DLL Load Error"
        IcePackerUI.lblStatus.color = (color 255 0 0)
        IcePackerUI.lblStatus.text = "Status: ❌ Gagal memuat DLL"
        return false
    )

    -- 3️⃣ Siapkan parameter whitelist (kosong)
    local dotNetGroupList = dotNet.ValueToDotNetObject #() (dotNetClass "System.String[]")

    -- 4️⃣ Panggil fungsi di C#
    local success = false
    try
    (
        UILogicClass.packIceFromDirectoryToFileMaxScript path dotNetGroupList searchSub compress useFolderGroup
        success = true
    )
    catch
    (
        messageBox ("Packing Failed!\n\n" + (getCurrentException() as string)) title:"Packing Error"
        IcePackerUI.lblStatus.color = (color 255 0 0)
        IcePackerUI.lblStatus.text = "Status: ❌ Packing Gagal"
    )

    -- 5️⃣ Feedback visual
    if success do
    (
        IcePackerUI.lblStatus.color = (color 0 180 0)
        IcePackerUI.lblStatus.text = "Status: ✅ Packing Selesai!"
    )

    return success
)

-- ======================================================================
-- 3.  LAUNCH UI
-- ======================================================================

if (IcePackerUI != undefined) do destroyDialog IcePackerUI
createDialog IcePackerUI style:#(#style_titlebar, #style_sysmenu, #style_resizing)